Shader "Underwater/Tropical Dive Glove" {
 Properties {
  _BackColor ("Cyan glove back", Color) = (.025,.57,.72,1)
  _PalmColor ("Dark neoprene palm", Color) = (.035,.04,.045,1)
  _TrimColor ("Dark wrist trim", Color) = (.025,.03,.035,1)
 }
 SubShader { Tags {"RenderType"="Opaque"} Cull Off Pass { Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 half4 _BackColor,_PalmColor,_TrimColor;
 struct Output {float4 pos:SV_POSITION;half3 shade:TEXCOORD0;float3 local:TEXCOORD1;half palm:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(appdata_full v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);half3 n=UnityObjectToWorldNormal(v.normal);o.shade=clamp(max(half3(.55,.58,.62),ShadeSH9(half4(n,1)))+_LightColor0.rgb*saturate(dot(n,_WorldSpaceLightPos0.xyz))*.55,.45,1.4);o.local=v.vertex.xyz;o.palm=smoothstep(-.15,.65,-v.normal.y);return o;}
 half4 frag(Output i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 p=i.local;float band=1-smoothstep(.001,.0025,abs(p.z+.072)-.003);
  // Object-space triangular fabric print continues across the articulated hand.
  float2 tiles=p.xz*125;float2 cellId=floor(tiles);float2 tile=frac(tiles);
  float triangleHalf=step(tile.x+tile.y,1);
  float choice=frac(sin(dot(cellId,float2(127.1,311.7))+triangleHalf*74.7)*43758.5453);
  half3 printColor=choice<.25?half3(.025,.12,.24):choice<.5?half3(.02,.30,.48):choice<.78?_BackColor.rgb:half3(.32,.78,.84);
  float printFade=saturate(1-max(fwidth(tiles.x),fwidth(tiles.y)));
  printColor=lerp(_BackColor.rgb,printColor,printFade);
  half3 color=lerp(printColor,_PalmColor.rgb,i.palm);color=lerp(color,_TrimColor.rgb,band);
  float2 weave=p.xz*1600;float fade=saturate(1-max(fwidth(weave.x),fwidth(weave.y)));
  float grain=1+.045*fade*sin(weave.x*6.283)*sin(weave.y*6.283);
  float2 grid=p.xz*360;float2 cell=abs(frac(grid)-.5);float grip=smoothstep(.15,.25,length(cell));
  float gripFade=saturate(1-max(fwidth(grid.x),fwidth(grid.y)));
  color*=grain*(1-.12*i.palm*gripFade*(1-grip));return half4(color*i.shade,1);
 }
 ENDCG
 }}
}
