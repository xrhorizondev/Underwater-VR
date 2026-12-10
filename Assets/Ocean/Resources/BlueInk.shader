Shader "Underwater/Blue Ink" {
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 struct Input {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;UNITY_TRANSFER_FOG(o,o.vertex);return o;}
 fixed4 frag(Output i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);float r=length(i.uv*2-1);fixed4 c=i.color;c.a*=pow(saturate(1-r*r),2);UNITY_APPLY_FOG(i.fogCoord,c);return c;}
 ENDCG }
 }
}
