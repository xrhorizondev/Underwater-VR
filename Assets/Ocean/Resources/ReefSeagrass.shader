Shader "Underwater/Seagrass" {
 Properties {_Color("Blade tint",Color)=(.21,.36,.19,1) _Sway("Gentle current",Range(0,.1))=.035}
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off ZWrite On ZTest LEqual
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   half4 _Color;float _Sway,_ReefTime;
   struct Output {float4 pos:SV_POSITION;half3 color:COLOR0;UNITY_FOG_COORDS(0) UNITY_VERTEX_OUTPUT_STEREO};
   Output vert(appdata_full v){
    Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
    // UV height anchors every root, including patches combined in world space.
    float height=saturate(v.texcoord.y);float sway=sin(_ReefTime*.6+dot(world.xz,float2(.4,.3)))*_Sway*height*height;
    world.xz+=float2(sway,sway*.35);o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
    half3 n=UnityObjectToWorldNormal(v.normal);
    // Both sides use the same diffuse lighting. No view-dependent highlights,
    // self-shadow texels, texture noise, alpha masks or screen-door coverage.
    half3 ambient=max(half3(.16,.19,.14),ShadeSH9(half4(n,1)));
    half sun=.3+.7*abs(dot(n,_WorldSpaceLightPos0.xyz));
    o.color=_Color.rgb*v.color.rgb*(ambient+_LightColor0.rgb*sun*.3);
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   fixed4 frag(Output i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    fixed4 color=fixed4(i.color,1);UNITY_APPLY_FOG(i.fogCoord,color);return color;
   }
   ENDCG
  }
 }
 Fallback Off
}
