Shader "Underwater/Water Surface From Below" {
 Properties { _Color("Deep blue reflection",Color)=(.018,.36,.56,1) }
 SubShader { Tags {"Queue"="Background" "RenderType"="Opaque"} Cull Off ZWrite On
 Pass { CGPROGRAM
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f{UNITY_VERTEX_OUTPUT_STEREO float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
 float4 _Color,_ReefWaterColor;float _ReefTime,_ReefLight;sampler2D _ReefCaustics;
 #include "ReefWaterBackground.cginc"
 v2f vert(appdata_base v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(v2f,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);float3 p=v.vertex.xyz;p.y+=sin(p.x*.15+_ReefTime*.9)*.23+sin(p.z*.23-_ReefTime*.65)*.16;o.pos=UnityObjectToClipPos(float4(p,1));o.world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
 // This is the background seen through the water column, not a nearby solid.
 // Keep the surface inside the clip volume even from deep habitats. Scene
 // geometry still uses the normal short Quest far plane and draws over it.
 #if defined(UNITY_REVERSED_Z)
 o.pos.z=o.pos.w*.00001;
 #else
 o.pos.z=o.pos.w*.99999;
 #endif
 return o;}
 fixed4 frag(v2f i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return float4(ReefWaterBackground(i.world-_WorldSpaceCameraPos),1);}
 ENDCG }
 }
}
