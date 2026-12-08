Shader "Underwater/Translucent Jelly Tissue" {
 Properties{_Color("Transmitted tissue",Color)=(.5,.72,.8,.26) _RimColor("Scattered light",Color)=(.18,.48,.6,1) _TissueOffset("Part origin",Vector)=(0,0,0,0) _JellyPhase("Pulse phase",Float)=0 _JellyRate("Pulse rate",Float)=1}
 SubShader {Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off
 CGPROGRAM
 #pragma surface surf Standard alpha:fade vertex:vert
 #pragma target 3.0
 float4 _Color,_RimColor,_TissueOffset;float _ReefTime,_JellyPhase,_JellyRate;
 struct Input {float3 viewDir;float3 worldPos;float2 uv_MainTex;};
 void vert(inout appdata_full v){float t=frac(_ReefTime*_JellyRate/3.4+_JellyPhase*.15915);float pulse=t<.23?smoothstep(0,.23,t):1-smoothstep(.23,1,t);float3 p=v.vertex.xyz+_TissueOffset.xyz;float bell=smoothstep(-.18,0,p.y);p.xz*=1-pulse*.16*bell;p.y=.24+(p.y-.24)*(1+pulse*.14*bell);float trailing=1-bell;p.x+=sin(_ReefTime*_JellyRate*1.85+p.y*3+_JellyPhase)*trailing*.025;p.z+=sin(_ReefTime*_JellyRate*1.85+p.y*3+_JellyPhase+1.3)*trailing*.018;v.vertex.xyz=p-_TissueOffset.xyz;}
 void surf(Input IN,inout SurfaceOutputStandard o){float rim=pow(1-saturate(abs(dot(normalize(IN.viewDir),float3(0,0,1)))),2);float stripePhase=IN.uv_MainTex.x*6.283*32;float stripeWeight=1-smoothstep(.5,2,fwidth(stripePhase));float stripes=lerp(.1128,pow(saturate(sin(stripePhase)),12),stripeWeight);o.Albedo=_Color.rgb*.4;o.Smoothness=.86;o.Metallic=0;o.Emission=_RimColor.rgb*(.2+rim*.55+stripes*.055);o.Alpha=_Color.a+rim*.38;}
 ENDCG
 }
 FallBack "Transparent/Diffuse"
}
