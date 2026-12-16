#ifndef REEF_SURFACE_MOTION_INCLUDED
#define REEF_SURFACE_MOTION_INCLUDED
TEXTURE2D(_ReefSurfaceRipples);
float _ReefTime;
void ReefRippleCoordinates(float2 worldXZ,out float2 first,out float2 second) {
 float2 uv=worldXZ*.25;
 float2 warp=.065*float2(sin(uv.y*2.1+_ReefTime*.33),sin(uv.x*1.9-_ReefTime*.28));
 first=uv+warp+float2(.018,-.013)*_ReefTime;
 second=uv*1.07-warp*.65+float2(-.011,.016)*_ReefTime+float2(.31,.67);
}
float ReefMovingRipples(float2 worldXZ) {
 float2 first,second;ReefRippleCoordinates(worldXZ,first,second);
 float a=SAMPLE_TEXTURE2D(_ReefSurfaceRipples,sampler_LinearRepeat,first).r;
 float b=SAMPLE_TEXTURE2D(_ReefSurfaceRipples,sampler_LinearRepeat,second).r;
 return lerp(a,b,.2);
}
float ReefMovingCaustics(float2 worldXZ,float distanceToPoint) {
 float2 first,second;ReefRippleCoordinates(worldXZ,first,second);
 // World-distance filtering avoids a sharp mip/brightness change with head angle.
 float mip=max(1.5,log2(max(1,distanceToPoint*.5)));
 float a=SAMPLE_TEXTURE2D_LOD(_ReefSurfaceRipples,sampler_LinearRepeat,first,mip).r;
 float b=SAMPLE_TEXTURE2D_LOD(_ReefSurfaceRipples,sampler_LinearRepeat,second,mip).r;
 return lerp(a,b,.2);
}
#endif
