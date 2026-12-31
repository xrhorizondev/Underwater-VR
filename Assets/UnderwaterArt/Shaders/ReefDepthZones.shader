Shader "Underwater/Depth Zones" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass {
   ZWrite Off ZTest Always Cull Off
   ColorMask RGBA
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   TEXTURE2D(_ReefCaustics);
   float4 _ReefVisibility;
   float4 _ReefWaterColor, _ReefShallowWater, _ReefMiddleWater, _ReefDeepWater, _ReefAbyssWater;
   float3 _ReefSunRay;
   float _ReefDepthShading;
   float4 _ReefDepthOptics;
   float _ReefRayLoss;
   #include "ReefSurfaceMotion.hlsl"
   float3 WaterColor(float depth) {
    // Interpolate in sRGB like Color.Lerp on the CPU, then return to working space.
    float3 a=_ReefShallowWater.rgb,b=_ReefMiddleWater.rgb,c=_ReefDeepWater.rgb,d=_ReefAbyssWater.rgb;
    float3 color=depth<=30?lerp(a,b,smoothstep(0,30,depth)):depth<=55?lerp(b,c,smoothstep(30,55,depth)):lerp(c,d,smoothstep(55,85,depth));
    #ifndef UNITY_COLORSPACE_GAMMA
     color=SRGBToLinear(color);
    #endif
    return color;
   }
   void ReefFogWeights(float eyeDepth,float distanceToPoint,float distant,out float oldFog,out float radialFog,out float travel,out float clarity) {
    float range=max(.001,_ReefVisibility.y-_ReefVisibility.x);
    oldFog=saturate((eyeDepth-_ReefVisibility.x)/range);
    radialFog=saturate((distanceToPoint-_ReefVisibility.x)/range);
    // Start with a thin veil, then soften the last stretch before geometry culls.
    travel=saturate(distanceToPoint/_ReefVisibility.y);
    clarity=_ReefVisibility.w*(1-smoothstep(.60,.88,travel));
    float veil=lerp(.055*smoothstep(.08,.72,travel),.008*smoothstep(.36,.80,travel),clarity);
    radialFog=lerp(radialFog,1,veil);
    radialFog+=.20*radialFog*radialFog*(1-radialFog);
    // Leave a fully obscured outer band before any distance culling.
    radialFog=lerp(radialFog,1,distant);
   }
   half4 Frag(Varyings input):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    // ReefDepthFeature blits matching XR slices with unit scale and no offset.
    #if defined(SHADER_API_VULKAN) && defined(SHADER_API_MOBILE) && defined(UNITY_STEREO_MULTIVIEW_ENABLED)
     half4 source=LOAD_TEXTURE2D_X(_BlitTexture,uint2(input.positionCS.xy));
    #else
     half4 source=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,input.texcoord);
    #endif
    if(_ReefVisibility.y<=.001)return source;
    float raw=SampleSceneDepth(input.texcoord);
    float eyeDepth=LinearEyeDepth(raw,_ZBufferParams);
    // Reconstruct the same far ray and surface ripples on both sides of a cull.
    if(eyeDepth>=_ReefVisibility.y)raw=UNITY_RAW_FAR_CLIP_VALUE;
    float deviceDepth=raw;
    #if !UNITY_REVERSED_Z
     deviceDepth=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
    #endif
    float3 world=ComputeWorldSpacePosition(input.texcoord,deviceDepth,UNITY_MATRIX_I_VP);
    // All lanes must participate before background pixels leave the quad.
    float3 dx=ddx(world),dy=ddy(world);
    float3 origin=GetCameraPositionWS();
    float distanceToPoint=max(.001,length(world-origin));
    // A world-space sphere stays fixed when the head turns. A view-depth plane does not.
    // Converge on the open-water sample before the mesh disappears.
    float distant=smoothstep(.77,.96,distanceToPoint/_ReefVisibility.y);
    float sampleY=origin.y+(world.y-origin.y)*lerp(1,_ReefVisibility.y/distanceToPoint,distant);
    float3 direction=(world-origin)/distanceToPoint;
    float waterDepth=max(0,8-sampleY);
    float3 target=WaterColor(waterDepth);
    // Scatter into open water as well as the near field. Keep blue dominant.
    target.g+=max(0,target.b-target.g)*(_ReefDepthOptics.y*55);
    // Use the same radiance for distant geometry and open water in both eyes.
    float daylight=1-smoothstep(12,65,max(0,8-origin.y));
    float overhead=smoothstep(-.42,.92,direction.y);
    float towardSun=saturate(dot(direction,-_ReefSunRay));
    float sunSquared=towardSun*towardSun;
    float glow=sunSquared*sunSquared*sunSquared;
    float3 attenuation=lerp(float3(.42,.56,.83),float3(.94,1.04,1.02),overhead);
    target*=lerp(1,attenuation,daylight);
    target+=daylight*glow*float3(.065,.15,.14);
    #if !defined(SHADER_API_MOBILE)
    float oldFog,radialFog,travel,clarity;
    ReefFogWeights(eyeDepth,distanceToPoint,distant,oldFog,radialFog,travel,clarity);
    #endif
    // Sample broad bands of refracted light along the sun's world-space direction.
    #if !defined(SHADER_API_MOBILE)
    if(daylight>.001 && radialFog>.001){
     float2 slope=_ReefSunRay.xz/min(-.15,_ReefSunRay.y);
     float2 shaft=origin.xz+(world.xz-origin.xz)*lerp(1,_ReefVisibility.y/distanceToPoint,distant)+slope*waterDepth;
     float bands=ReefMovingCaustics(shaft*.18,12);
     float shaftLight=smoothstep(.38,.8,bands);
     float scatter=(shaftLight-.42)*daylight*(.13+.48*glow)*overhead;
     target*=1+scatter*(1-_ReefRayLoss);
    }
    #endif
    bool background=raw<=.000001;
    #if !UNITY_REVERSED_Z
     background=raw>=.999999;
    #endif
    // Continue the Y=8 surface through the fog and past the far clip.
    // Only fully exposed water gets the full highlight over nearby geometry.
    float3 glint=0;
    if(direction.y>.08 && origin.y<8 && daylight>0){
     float pathToSea=(8-origin.y)/direction.y;
     float exposed=background?1:max(distant,smoothstep(-.03,0,distanceToPoint-pathToSea));
     if(exposed>0){
      float2 hit=origin.xz+direction.xz*pathToSea;
      float2 uv,other;
      ReefRippleCoordinates(hit*1.2,uv,other);
      float lod=clamp(log2(max(1,pathToSea*.38)),.5,4);
      half crest=SAMPLE_TEXTURE2D_LOD(_ReefCaustics,sampler_LinearRepeat,uv,lod).r;
      float fade=exposed*daylight*smoothstep(.08,.55,direction.y)*exp(-pathToSea*.026);
      glint=float3(.38,.43,.36)*smoothstep(.055,.48,crest)*fade*(.65+.65*towardSun);
     }
    }
    if(background||distant>=1)return half4(max(0,target+glint),source.a);
    #if defined(SHADER_API_MOBILE)
    float oldFog,radialFog,travel,clarity;
    ReefFogWeights(eyeDepth,distanceToPoint,distant,oldFog,radialFog,travel,clarity);
    #endif
    // Remove native view-depth fog and reapply radial fog. Because radialFog >=
    // oldFog, fully hidden geometry is never reconstructed or revealed.
    float remaining=(1-radialFog)/max(.0001,1-oldFog);
    float depth=max(0,8-world.y);
    float light=depth<=30?lerp(1,.6,smoothstep(12,30,depth)):depth<=55?lerp(.6,.12,smoothstep(30,55,depth)):lerp(.12,.025,smoothstep(55,85,depth));
    light=lerp(1,light,saturate(_ReefDepthShading));
    // Absorption depends on the submerged light path. Preserve hand and mask detail.
    float path=max(0,distanceToPoint-.65);
    float3 absorption=lerp(float3(.19,.028,.015),float3(.045,.008,.005),clarity);
    absorption.r+=_ReefDepthOptics.x;
    float3 transmission=exp2(-path*absorption);
    float3 detail=max(0,source.rgb-_ReefWaterColor.rgb*oldFog)*remaining*light*transmission+glint;
    // Short paths scatter green-blue light before the distant blue dominates.
    float scatterPath=(1-radialFog)*smoothstep(.65,5.5,distanceToPoint);
    float shallows=daylight*scatterPath;
    detail+=shallows*lerp(float3(.001,.084,.075),float3(.0005,.007,.009),clarity);
    detail+=float3(_ReefDepthOptics.z*.16,_ReefDepthOptics.yz)*scatterPath;
    // Project onto all depth-writing surfaces, including moving bodies. Only
    // modulate existing light, so deep water cannot acquire a bright local pool.
    float causticRange=(1-smoothstep(3,45,depth))*(1-smoothstep(.55,.91,travel));
    if(causticRange<=.001)return half4(max(0,detail+target*radialFog),source.a);
    float3 normal=normalize(cross(dy,dx));
    if(dot(normal,origin-world)<0)normal=-normal;
    float incidence=saturate(dot(normal,-_ReefSunRay)*.86+.14);
    float causticFade=causticRange*incidence;
    if(causticFade>.001){
     float3 ray=abs(_ReefSunRay.y)>.1?_ReefSunRay:float3(.25,-1,.15);
     float2 surfacePoint=world.xz-ray.xz*((world.y-8)/ray.y);
     // The surface texture has a bright pedestal. Use the linear black-backed
     // light field here so the troughs keep their original colour.
     float2 uvA,uvB;
     ReefRippleCoordinates(surfacePoint*1.2,uvA,uvB);
     float mip=clamp(log2(max(1,distanceToPoint*.55)),.5,4);
     half a=SAMPLE_TEXTURE2D_LOD(_ReefCaustics,sampler_LinearRepeat,uvA,mip).r;
     #if defined(SHADER_API_MOBILE)
     half focus=saturate(a*1.42h);
     #else
     half b=SAMPLE_TEXTURE2D_LOD(_ReefCaustics,sampler_LinearRepeat,uvB,mip).r;
     half focus=saturate(a*.94h+b*.48h);
     #endif
     half strength=focus*causticFade*(1-_ReefDepthOptics.w);
     detail+=strength*half3(1,.97,.82)*(detail*1.45+.055*(1-radialFog));
    }
    return half4(max(0,detail+target*radialFog),source.a);
   }
   ENDHLSL
  }
 }
}
