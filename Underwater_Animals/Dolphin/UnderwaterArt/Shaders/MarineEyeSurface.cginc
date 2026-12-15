// Eye-only dielectric shading; retain the original iris/pupil texture and tint.
#include "ReefSpecularAA.cginc"
sampler2D _MainTex,_BumpMap,_OcclusionMap;
fixed4 _Color;
half _Glossiness,_SmoothnessScale,_BumpScale,_OcclusionStrength;
struct Input {float2 uv_MainTex;float2 uv_BumpMap;float3 viewDir;float3 worldNormal;INTERNAL_DATA};
void surf(Input i,inout SurfaceOutputStandardSpecular o){
 fixed4 c=tex2D(_MainTex,i.uv_MainTex)*_Color;
 o.Albedo=c.rgb;o.Alpha=c.a;
 o.Normal=normalize(lerp(float3(0,0,1),UnpackNormal(tex2D(_BumpMap,i.uv_BumpMap)),_BumpScale));
 o.Normal.z*=i.viewDir.z>=0?1:-1;
 o.Specular=_SpecColor.rgb;
 o.Smoothness=ReefFilteredSmoothness(_Glossiness*_SmoothnessScale,WorldNormalVector(i,o.Normal));
 o.Occlusion=lerp(1,tex2D(_OcclusionMap,i.uv_MainTex).r,_OcclusionStrength);
 o.Emission=0;
}
