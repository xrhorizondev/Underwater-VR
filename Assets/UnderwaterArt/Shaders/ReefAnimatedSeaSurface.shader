Shader "Underwater/Animated Sea Surface" {
 Properties {
  [MainTexture] _BaseMap("Ripples",2D)="white"{}
  [MainColor] _BaseColor("Water colour",Color)=(.28,.86,.96,1)
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=0
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Forward"
   Tags {"LightMode"="UniversalForward"}
   Cull [_Cull] ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
   #include "ReefSurfaceMotion.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    float _Cull;
   CBUFFER_END
   struct Attributes {float4 positionOS:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   Varyings Vert(Attributes input){
    Varyings output;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionWS=TransformObjectToWorld(input.positionOS.xyz);output.positionCS=TransformWorldToHClip(output.positionWS);return output;
   }
   half4 Frag(Varyings input):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    half3 color=_BaseColor.rgb*ReefMovingRipples(input.positionWS.xz);
    float viewDepth=-TransformWorldToView(input.positionWS).z;
    float fog=ComputeFogFactorZ0ToFar(max(0,viewDepth-_ProjectionParams.y));
    return half4(MixFog(color,fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Unlit/DepthOnly"
 }
}
