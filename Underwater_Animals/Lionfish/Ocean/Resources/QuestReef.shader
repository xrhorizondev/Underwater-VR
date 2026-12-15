Shader "Underwater/Quest Reef" {
 Properties {_Cull("Culling",Float)=0 _BumpMap("Surface normal",2D)="bump"{} _BumpScale("Normal strength",Float)=1 _Color("Tint",Color)=(1,1,1,1) _MainTex("Color",2D)="white"{} _WorldMapping("World Mapping",Float)=0 _WorldScale("Scale",Float)=1 _CausticStrength("Caustic strength",Float)=.65 _Sway("Sway",Float)=0 _TextureSaturation("Saturation",Float)=1}
 SubShader {Tags {"RenderType"="Opaque"} Cull [_Cull]
 Pass {Tags {"LightMode"="ForwardBase"} CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.5
 #pragma multi_compile_instancing
 #pragma multi_compile_fwdbase
 #pragma multi_compile_local _ REEF_WORLD_MAPPING
 #pragma multi_compile_local _ REEF_GRASS
 #pragma multi_compile_local _ REEF_THIN_CORAL
 #pragma multi_compile_fog
 #pragma multi_compile _ LOD_FADE_CROSSFADE
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #pragma multi_compile _ REEF_MSAA_8 REEF_MSAA_2 REEF_MSAA_1
 #include "ReefLodCoverage.cginc"
 #if defined(LOD_FADE_CROSSFADE) || defined(REEF_THIN_CORAL)
 struct ReefFragment {fixed4 color:SV_Target;uint coverage:SV_Coverage;};
 #define REEF_RETURN ReefFragment
 #else
 #define REEF_RETURN fixed4
 #endif
 sampler2D _MainTex,_ReefCaustics,_BumpMap;float4 _BumpMap_TexelSize;half _BumpScale;half4 _Color;float _ReefTime,_WorldMapping,_WorldScale,_Sway,_TextureSaturation,_ReefLight,_CausticStrength,_ReefShadowDistance,_ReefFanPixelRadius;
 struct Output {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;half4 light:TEXCOORD1;half4 tangentLight:TEXCOORD3;SHADOW_COORDS(6) half4 direct:TEXCOORD7;
 #if defined(REEF_WORLD_MAPPING)
 float3 worldTex:TEXCOORD4;half3 weights:TEXCOORD5;
 #endif
 UNITY_FOG_COORDS(2) UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(appdata_full v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_TRANSFER_INSTANCE_ID(v,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 float3 originalPosition=v.vertex.xyz;float2 strand=float2(1,1);
 float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
 float swayHeight=saturate(v.vertex.y);
 #if defined(REEF_GRASS)
 swayHeight=saturate(v.texcoord.y);
 #endif
 float swayFilter=lerp(1,.3,saturate((distance(world,_WorldSpaceCameraPos)-8)/24));v.vertex.x+=sin(_ReefTime+world.x+world.z*.7)*_Sway*swayHeight*swayFilter;
 #if defined(REEF_THIN_CORAL)

 if(v.texcoord3.w>0&&_ReefFanPixelRadius>0){
  float3 localRadial=originalPosition-v.texcoord3.xyz;
  float3 radial=mul((float3x3)unity_ObjectToWorld,localRadial);
  float3 center=world-radial+mul((float3x3)unity_ObjectToWorld,v.vertex.xyz-originalPosition);
  float radius=max(.00001,length(radial));  float3 viewer=_WorldSpaceCameraPos;float projection=abs(UNITY_MATRIX_P._m11);
  #if defined(USING_STEREO_MATRICES)
  viewer=(unity_StereoWorldSpaceCameraPos[0]+unity_StereoWorldSpaceCameraPos[1])*.5;
  projection=(abs(unity_StereoMatrixP[0]._m11)+abs(unity_StereoMatrixP[1]._m11))*.5;
  #endif
  float pixelWorld=2*distance(viewer,center)/max(1,projection*_ScreenParams.y);
  float target=max(radius,min(pixelWorld*_ReefFanPixelRadius,.025));
  v.vertex.xyz+=localRadial*(target/radius-1);
  float coverage=radius/target;coverage=saturate(coverage*(1+.4*(1-coverage)));
  strand=float2(coverage,saturate((radius*2/pixelWorld-1)/3));
 }
 #endif
 o.pos=UnityObjectToClipPos(v.vertex);half3 n=UnityObjectToWorldNormal(v.normal);
 o.uv.xy=v.texcoord.xy;
 #if defined(REEF_WORLD_MAPPING)
 o.worldTex=world*_WorldScale;o.weights=n*n;o.weights*=o.weights;o.weights/=max(.001,dot(o.weights,1));
 #endif
 half3 tangent=UnityObjectToWorldDir(v.tangent.xyz);half3 sun=_WorldSpaceLightPos0.xyz;o.tangentLight=half4(dot(sun,tangent),dot(sun,cross(n,tangent))*v.tangent.w,strand.x,strand.y);
 o.uv.zw=world.xz*.23+world.y*.08+_ReefTime*float2(.048,.032);
 o.direct=half4(_LightColor0.rgb*saturate(dot(n,_WorldSpaceLightPos0.xyz))*v.color.rgb,saturate((_ReefShadowDistance-distance(world,_WorldSpaceCameraPos))*.25));
 o.light=half4(max(half3(.08,.12,.16),ShadeSH9(half4(n,1)))*v.color.rgb,1/(1+distance(world,_WorldSpaceCameraPos)*.06));
 TRANSFER_SHADOW(o);UNITY_TRANSFER_FOG(o,o.pos);return o;}
 REEF_RETURN frag(Output i)
 #if !defined(LOD_FADE_CROSSFADE) && !defined(REEF_THIN_CORAL)
 :SV_Target
 #endif
 {
 UNITY_SETUP_INSTANCE_ID(i);
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 half detailBias=0;
 #if defined(REEF_WORLD_MAPPING)
 half3 tex=tex2Dbias(_MainTex,float4(i.worldTex.yz,0,detailBias)).rgb*i.weights.x+tex2Dbias(_MainTex,float4(i.worldTex.xz,0,detailBias)).rgb*i.weights.y+tex2Dbias(_MainTex,float4(i.worldTex.xy,0,detailBias)).rgb*i.weights.z;
 #else
 half3 tex=tex2Dbias(_MainTex,float4(i.uv.xy,0,detailBias)).rgb;
 #endif
 half attenuation=1;UNITY_BRANCH if(i.direct.a>.001h)attenuation=lerp(1,SHADOW_ATTENUATION(i),i.direct.a);i.light.rgb+=i.direct.rgb*attenuation;
 float footprint=max(length(ddx(i.uv.xy)*_BumpMap_TexelSize.zw),length(ddy(i.uv.xy)*_BumpMap_TexelSize.zw));half normalFilter=rsqrt(1+max(0,footprint-1)*.75);
 // World mapped rocks do not have a matching UV tangent basis. Applying their
 // UV normal atlas creates unrelated high-frequency lighting across UV seams.
 #if !defined(REEF_WORLD_MAPPING)
 half strandNormal=1;
 #if defined(REEF_THIN_CORAL)
 strandNormal=i.tangentLight.w;
 #endif
 half3 mapped=UnpackNormal(tex2Dbias(_BumpMap,float4(i.uv.xy,0,detailBias)));i.light.rgb*=clamp(1+dot(mapped.xy,i.tangentLight.xy)*_BumpScale*normalFilter*i.light.w*strandNormal,.65,1.35);
 #endif
 tex=lerp(dot(tex,half3(.21,.72,.07)),tex,_TextureSaturation);
 half caustic=tex2D(_ReefCaustics,i.uv.zw).r;
 fixed4 col=fixed4(tex*_Color.rgb*(i.light.rgb+caustic*_ReefLight*_CausticStrength*i.light.w*half3(.20,.27,.32)),1);UNITY_APPLY_FOG(i.fogCoord,col);
 #if defined(LOD_FADE_CROSSFADE) || defined(REEF_THIN_CORAL)
 ReefFragment result;result.color=col;result.coverage=0xffffffffu;
 #if defined(LOD_FADE_CROSSFADE)
 result.coverage=ReefLodMask(unity_LODFade.x,i.pos.xy);
 #endif
 #if defined(REEF_THIN_CORAL)
 result.coverage&=ReefPositiveMask(i.tangentLight.z,i.pos.xy);
 #endif
 return result;
 #else
 return col;
 #endif
 }
 ENDCG}
 Pass {Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual
 CGPROGRAM
 #pragma vertex shadowVert
 #pragma fragment shadowFrag
 #pragma multi_compile_shadowcaster
 #pragma multi_compile _ LOD_FADE_CROSSFADE
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float _Sway,_ReefTime;
 struct ShadowOutput {V2F_SHADOW_CASTER;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
 ShadowOutput shadowVert(appdata_full v){ShadowOutput o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(ShadowOutput,o);UNITY_TRANSFER_INSTANCE_ID(v,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;float swayFilter=lerp(1,.3,saturate((distance(world,_WorldSpaceCameraPos)-8)/24));v.vertex.x+=sin(_ReefTime+world.x+world.z*.7)*_Sway*saturate(v.vertex.y)*swayFilter;TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);return o;}
 float4 shadowFrag(ShadowOutput i):SV_Target{UNITY_SETUP_INSTANCE_ID(i);
#if defined(LOD_FADE_CROSSFADE)
UnityApplyDitherCrossFade(i.pos.xy);
#endif
SHADOW_CASTER_FRAGMENT(i)}
 ENDCG}
 }
}
