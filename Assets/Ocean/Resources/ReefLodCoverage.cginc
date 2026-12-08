// Complementary coverage for the actual eye-target MSAA sample count.
// No animated noise; the small fixed pattern supplies sub-sample fade steps.
float _ReefMsaaSamples;
uint ReefSampleCount(){
#if defined(REEF_MSAA_8)
 return 8u;
#elif defined(REEF_MSAA_2)
 return 2u;
#elif defined(REEF_MSAA_1)
 return 1u;
#else
 return 4u;
#endif
}
uint ReefFullMask(){return (1u<<ReefSampleCount())-1u;}
uint ReefPositiveMask(float coverage,float2 pixel){
 uint samples=ReefSampleCount();uint2 p=(uint2)pixel;
 float threshold=(((p.x&1u)*2u+(p.y&1u))+.5f)*.25f;
 float amount=saturate(coverage)*samples;
 uint count=(uint)floor(amount)+(frac(amount)>threshold?1u:0u);
 uint mask=(1u<<count)-1u,shift=(p.x^p.y)&(samples-1u);
 return ((mask<<shift)|(mask>>(samples-shift)))&ReefFullMask();
}
uint ReefLodMask(float fade,float2 pixel){uint mask=ReefPositiveMask(abs(fade),pixel);return fade>0?mask:(ReefFullMask()^mask);}
