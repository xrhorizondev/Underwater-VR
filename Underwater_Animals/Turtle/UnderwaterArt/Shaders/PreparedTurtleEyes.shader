Shader "Underwater/Prepared Turtle Eyes" {
 Properties { _MainTex("Color",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _Blink("Blink",Range(0,1))=0 _EyeY("Eye centre height",Float)=0 _Glossiness("Eye smoothness",Range(0,1))=.35 _SpecColor("Subtle underwater reflection",Color)=(.012,.012,.012,1) }
 SubShader {Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf StandardSpecular vertex:vert
 #include "ReefSpecularAA.cginc"
 sampler2D _MainTex;float4 _Color;float _Blink,_EyeY,_Glossiness;
 struct Input {float2 uv_MainTex;float3 worldNormal;INTERNAL_DATA};
 void vert(inout appdata_full v){v.vertex.y=lerp(v.vertex.y,_EyeY,saturate(_Blink)*.97);}
 void surf(Input i,inout SurfaceOutputStandardSpecular o){o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb;o.Specular=_SpecColor.rgb;o.Smoothness=ReefFilteredSmoothness(_Glossiness,WorldNormalVector(i,float3(0,0,1)));o.Emission=0;o.Alpha=1;}
 ENDCG
 } FallBack "Standard"
}
