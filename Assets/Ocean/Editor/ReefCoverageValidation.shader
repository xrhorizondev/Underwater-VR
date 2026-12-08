Shader "Hidden/Reef Coverage Validation" {
 Properties {_Fade("Fade",Float)=1 _Native("Native LOD weights",Float)=0}
 SubShader {Cull Off Pass {CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ LOD_FADE_CROSSFADE
 #include "UnityCG.cginc"
 #pragma multi_compile _ REEF_MSAA_8 REEF_MSAA_2 REEF_MSAA_1
 #include "../Resources/ReefLodCoverage.cginc"
 float _Fade,_Native;
 struct Fragment {float4 color:SV_Target;uint coverage:SV_Coverage;};
 float4 vert(float4 vertex:POSITION):SV_POSITION{return UnityObjectToClipPos(vertex);}
 Fragment frag(float4 pixel:SV_POSITION){Fragment o;o.color=1;o.coverage=ReefLodMask(_Native>.5?unity_LODFade.x:_Fade,pixel.xy);return o;}
 ENDCG}}
}
