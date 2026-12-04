// Complementary four-sample masks retain opaque depth writes during a LOD blend.
// The small spatial offset gives sixteen coverage levels without animated noise.
uint ReefPositiveMask(float coverage,float2 pixel){
 uint2 p=(uint2)pixel;
 float threshold=(((p.x&1u)*2u+(p.y&1u))+.5f)*.25f;
 float samples=saturate(coverage)*4;
 uint count=(uint)floor(samples)+(frac(samples)>threshold?1u:0u);
 uint mask=(1u<<count)-1u;
 uint shift=(p.x^p.y)&3u;return ((mask<<shift)|(mask>>(4u-shift)))&15u;
}
uint ReefLodMask(float fade,float2 pixel){uint mask=ReefPositiveMask(abs(fade),pixel);return fade>0?mask:(15u^mask);}
