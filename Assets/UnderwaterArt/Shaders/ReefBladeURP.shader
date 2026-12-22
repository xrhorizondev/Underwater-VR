Shader "Underwater/Realistic Seagrass URP" {
 Properties { _Color("Blade tint",Color)=(.21,.36,.19,1) _Sway("Gentle current",Range(0,.1))=.035 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _Color;
    float _Sway;
   CBUFFER_END
   float _ReefTime;
   struct Input {
    float3 positionOS:POSITION;
    float3 normalOS:NORMAL;
    float2 uv:TEXCOORD0;
    half4 color:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Output {
    float4 positionCS:SV_POSITION;
    half3 color:COLOR;
    half fog:TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Output Vert(Input v){
    Output o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    // Match ReefSeagrass root anchoring and two-sided vertex lighting across all LODs.
    float3 world=TransformObjectToWorld(v.positionOS);
    float h=saturate(v.uv.y);
    world.xz+=float2(1,.35)*sin(_ReefTime*.6+dot(world.xz,float2(.4,.3)))*_Sway*h*h;
    o.positionCS=TransformWorldToHClip(world);
    half3 n=TransformObjectToWorldNormal(v.normalOS);
    Light sun=GetMainLight();
    half3 ambient=max(half3(.16,.19,.14),SampleSH(n));
    o.color=_Color.rgb*v.color.rgb*(ambient+sun.color*(.3+.7*abs(dot(n,sun.direction)))*.3);
    o.fog=ComputeFogFactor(o.positionCS.z);
    return o;
   }
   half4 Frag(Output i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    return half4(MixFog(i.color,i.fog),1);
   }
   ENDHLSL
  }
 }
}
