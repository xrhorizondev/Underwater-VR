Shader "Underwater/Quest Tissue" {
 Properties {
  [MainTexture] _BaseMap("Texture",2D)="white"{}
  [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
  [HDR] _EmissionColor("Emission",Color)=(0,0,0,1)
  _Cull("Cull",Float)=0
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Tags { "LightMode"="UniversalForwardOnly" }
   Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   ZWrite Off ZTest LEqual Cull [_Cull]
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);
   SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor, _EmissionColor;
   CBUFFER_END
   float4 _ReefVisibility;
   struct Attributes {
    float3 positionOS:POSITION;
    float3 normalOS:NORMAL;
    float2 uv:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Varyings {
    float4 positionCS:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 positionWS:TEXCOORD1;
    half3 light:TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Varyings Vert(Attributes v){
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionWS=TransformObjectToWorld(v.positionOS);
    o.positionCS=TransformWorldToHClip(o.positionWS);
    o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
    half3 n=TransformObjectToWorldNormal(v.normalOS);
    Light sun=GetMainLight();
    o.light=max(half3(.10,.14,.18),SampleSH(n))+sun.color*(.12+.32*abs(dot(n,sun.direction)));
    return o;
   }
   half4 Frag(Varyings i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;
    // Transparent tissue is drawn over the water pass. Fade to the water already in this eye.
    if(_ReefVisibility.y>.001){
     float travel=distance(i.positionWS,GetCameraPositionWS())/_ReefVisibility.y;
     c.a*=1-smoothstep(.70,.96,travel);
    }
    return half4(c.rgb*i.light+_EmissionColor.rgb,c.a);
   }
   ENDHLSL
  }
 }
}
