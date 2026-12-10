// One world-space water colour for both the finite surface and the sky behind it.
// Matching them prevents bright blue edges sweeping across the eyes on head turns.
float4 _ReefVisibility;
float3 ReefWaterBackground(float3 direction) {
 float3 d=normalize(direction);
 float h=smoothstep(-.55,.55,d.y);
 float3 column=lerp(_ReefWaterColor.rgb*float3(.45,.5,.76),_ReefWaterColor.rgb*float3(.8,1.8,1.5),h);
 float3 eye=_WorldSpaceCameraPos;
 #if defined(USING_STEREO_MATRICES)
 eye=(unity_StereoWorldSpaceCameraPos[0]+unity_StereoWorldSpaceCameraPos[1])*.5;
 #endif
 float2 surface=eye.xz+d.xz*max(0,8-eye.y)/max(.12,d.y);
 float ripple=tex2D(_ReefCaustics,surface*.035+_ReefTime*float2(.008,-.005)).r-.5;
 float3 color=column+float3(.008,.018,.02)*ripple*smoothstep(.15,.65,d.y)*_ReefLight;
 // The surface remains textured nearby; infinite water matches fully fogged geometry.
 float depth=d.y>0?max(0,8-eye.y)/max(.0001,d.y):1e6;
 float visibility=saturate((_ReefVisibility.y-depth)/max(.001,_ReefVisibility.y-_ReefVisibility.x));
 return lerp(_ReefWaterColor.rgb,color,lerp(1,visibility,_ReefVisibility.z));
}
