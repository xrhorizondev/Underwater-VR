Shader "Underwater/Depth Zones" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass {
   ZWrite Off ZTest Always Cull Off
   ColorMask RGB
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   float4 _ReefVisibility;
   float4 _ReefWaterColor, _ReefShallowWater, _ReefMiddleWater, _ReefDeepWater, _ReefAbyssWater;
   float3 _ReefSunRay;
   float _ReefDepthShading;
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
   half4 Frag(Varyings input):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    half4 source=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,input.texcoord);
    if(_ReefVisibility.y<=.001)return source;
    float raw=SampleSceneDepth(input.texcoord);
    float eyeDepth=LinearEyeDepth(raw,_ZBufferParams);
    float deviceDepth=raw;
    #if !UNITY_REVERSED_Z
     deviceDepth=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
    #endif
    float3 world=ComputeWorldSpacePosition(input.texcoord,deviceDepth,UNITY_MATRIX_I_VP);
    float3 origin=GetCameraPositionWS();
    float distanceToPoint=max(.001,length(world-origin));
    // A world-space sphere stays fixed when the head turns. A view-depth plane does not.
    float3 samplePosition=origin+(world-origin)*min(1,_ReefVisibility.y/distanceToPoint);
    float range=max(.001,_ReefVisibility.y-_ReefVisibility.x);
    float oldFog=saturate((eyeDepth-_ReefVisibility.x)/range);
    float radialFog=saturate((distanceToPoint-_ReefVisibility.x)/range);
    float3 target=WaterColor(max(0,8-samplePosition.y));
    bool background=raw<=.000001;
    #if !UNITY_REVERSED_Z
     background=raw>=.999999;
    #endif
    if(background){
     float3 ray=(world-origin)/distanceToPoint;
     // Continue the fixed Y=8 plane in the background beyond the camera far plane.
     // Its UVs use the world-space surface intersection, never screen coordinates.
     if(ray.y>.05&&origin.y<8){
      float3 hit=origin+ray*((8-origin.y)/ray.y);
      float ripple=ReefMovingRipples(hit.xz);
      float fade=smoothstep(.05,.5,ray.y)*exp(-max(0,8-origin.y)*.035);
      target+=float3(.012,.04,.05)*(ripple-.72)*fade;
     }
     return half4(max(0,target),source.a);
    }
    // Remove native view-depth fog and reapply radial fog. Because radialFog >=
    // oldFog, fully hidden geometry is never reconstructed or revealed.
    float remaining=(1-radialFog)/max(.0001,1-oldFog);
    float depth=max(0,8-world.y);
    float light=depth<=30?lerp(1,.6,smoothstep(12,30,depth)):depth<=55?lerp(.6,.12,smoothstep(30,55,depth)):lerp(.12,.025,smoothstep(55,85,depth));
    light=lerp(1,light,saturate(_ReefDepthShading));
    float3 detail=(source.rgb-_ReefWaterColor.rgb*oldFog)*remaining*light;
    // Refracted sunlight on upward-facing shallow sand/rock surfaces. Only
    // modulate existing light, so deep water cannot acquire a bright local pool.
    float3 normal=normalize(cross(ddy(world),ddx(world)));
    if(dot(normal,origin-world)<0)normal=-normal;
    float causticFade=(1-smoothstep(12,45,depth))*saturate(normal.y);
    if(causticFade>.001){
     float3 ray=abs(_ReefSunRay.y)>.1?_ReefSunRay:float3(.25,-1,.15);
     float2 surfacePoint=world.xz-ray.xz*((world.y-8)/ray.y);
     float caustic=smoothstep(.5,.72,ReefMovingCaustics(surfacePoint,distanceToPoint));
     detail*=1+.9*caustic*causticFade;
    }
    return half4(max(0,detail+target*radialFog),source.a);
   }
   ENDHLSL
  }
 }
}
