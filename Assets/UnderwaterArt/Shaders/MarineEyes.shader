Shader "Underwater/Marine Eyes" {
 Properties {
  _MainTex("Original eye coloration",2D)="white"{} _Color("Original tint",Color)=(1,1,1,1)
  [Normal] _BumpMap("Surface detail",2D)="bump"{} _BumpScale("Surface depth",Range(0,1))=1
  _Glossiness("Eye smoothness",Range(0,1))=.35 _SmoothnessScale("Smoothness multiplier",Range(0,1))=1
  _SpecColor("Subtle underwater reflection",Color)=(.012,.012,.012,1)
  _OcclusionMap("Cavity occlusion",2D)="white"{} _OcclusionStrength("Cavity depth",Range(0,1))=.45
  [Enum(Front,2,Back,1,Both,0)] _Cull("Face orientation",Float)=2
 }
 SubShader {Tags {"RenderType"="Opaque"} Cull [_Cull]
  CGPROGRAM
  #pragma surface surf StandardSpecular fullforwardshadows dithercrossfade
  #pragma multi_compile _ LOD_FADE_CROSSFADE
  #pragma target 3.0
  #include "MarineEyeSurface.cginc"
  ENDCG
 } FallBack "Diffuse"
}
