Shader "Underwater/Quest Opaque Reef" {
 Properties {
  [MainTexture] _BaseMap("Albedo",2D)="white"{}
  [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
  [Normal] _BumpMap("Normal",2D)="bump"{}
  _BumpScale("Normal scale",Float)=1
  _Smoothness("Smoothness",Range(0,1))=.2
  _Metallic("Metallic",Range(0,1))=0
  _Cull("Cull",Float)=2
  _ZWrite("Depth write",Float)=1
  _Cutoff("Cutoff",Range(0,1))=.5
  _Surface("Surface",Float)=0
  _AlphaToMask("Coverage",Float)=0
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "ForwardLit"
   Tags {"LightMode"="UniversalForward"}
   Cull [_Cull] ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex ReefVert
   #pragma fragment ReefFrag
   #pragma multi_compile_instancing
   #pragma multi_compile _ FOG_LINEAR
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma shader_feature_local _NORMALMAP
   #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct Vertex {
    float4 p:POSITION; float2 uv:TEXCOORD0; half3 n:NORMAL;
    #if defined(_NORMALMAP)
    half4 t:TANGENT;
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Surface {
    float4 p:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1;
    float3 world:TEXCOORD2;
    #if defined(_NORMALMAP)
    half4 t:TEXCOORD3;
    #endif
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Surface ReefVert(Vertex v){
    Surface o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.world=TransformObjectToWorld(v.p.xyz);
    o.p=TransformWorldToHClip(o.world);
    o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
    o.n=TransformObjectToWorldNormal(v.n);
    #if defined(_NORMALMAP)
    o.t=half4(TransformObjectToWorldDir(v.t.xyz),v.t.w*GetOddNegativeScale());
    #endif
    return o;
   }
   half4 ReefFrag(Surface i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 albedo=SampleAlbedoAlpha(i.uv,TEXTURE2D_ARGS(_BaseMap,sampler_BaseMap)).rgb*_BaseColor.rgb;
    half3 n=i.n;
    #if defined(_NORMALMAP)
    half3 m=SampleNormal(i.uv,TEXTURE2D_ARGS(_BumpMap,sampler_BumpMap),_BumpScale);
    n=m.x*i.t.xyz+m.y*i.t.w*cross(n,i.t.xyz)+m.z*n;
    #endif
    n=NormalizeNormalPerPixel(n);
    Light sun=GetMainLight();
    half3 view=GetWorldSpaceNormalizeViewDir(i.world);
    half alpha=1;
    BRDFData brdf;
    InitializeBRDFData(albedo,_Metallic,half3(0,0,0),_Smoothness,alpha,brdf);
    half3 color=SampleSH(n)*brdf.diffuse;
    // URP direct radiance is zero at nonpositive N.L. Keep ambient intact.
    UNITY_BRANCH if(dot(n,sun.direction)>0){
     sun.shadowAttenuation=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
     color+=LightingPhysicallyBased(brdf,sun,n,view);
    }
    float depth=-TransformWorldToView(i.world).z;
    return half4(MixFog(color,ComputeFogFactorZ0ToFar(max(0,depth-_ProjectionParams.y))),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
