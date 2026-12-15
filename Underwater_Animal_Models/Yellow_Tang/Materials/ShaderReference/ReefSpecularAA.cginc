// Filter only sub-pixel normal/geometry variance; retain nearby surface detail.
half ReefFilteredSmoothness(half smoothness,float3 worldNormal){
 float3 n=normalize(worldNormal),dx=ddx(n),dy=ddy(n);
 half variance=min(.18,max(dot(dx,dx),dot(dy,dy))*.5);
 half roughness=1-smoothness;return 1-sqrt(saturate(roughness*roughness+variance));
}
