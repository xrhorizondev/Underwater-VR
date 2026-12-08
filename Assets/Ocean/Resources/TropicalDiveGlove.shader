Shader "Underwater/Tropical Dive Glove" {
 Properties {
  _BackColor ("Cyan glove back", Color) = (.025,.57,.72,1)
  _PalmColor ("Dark neoprene palm", Color) = (.055,.065,.072,1)
  _AccentColor ("Wrist seam accent",Color) = (.7,.33,.055,1)
  _PrintStrength ("Fabric print strength",Range(0,1))=0
  _TrimColor ("Dark wrist trim", Color) = (.025,.03,.035,1)
  _PrintTex ("Filtered fabric print",2D)="white"{}
 }
 SubShader { Tags {"RenderType"="Opaque"} Cull Back Pass { Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 half4 _BackColor,_PalmColor,_TrimColor,_AccentColor;half _PrintStrength;
 sampler2D _PrintTex;
 struct Output {float4 pos:SV_POSITION;float2 fabric:TEXCOORD0;half3 normal:TEXCOORD1;float3 world:TEXCOORD2;half3 masks:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(appdata_full v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.fabric=v.texcoord1.xy;o.masks=v.color.rgb;return o;}
 half4 frag(Output i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float2 p=i.fabric;half palm=saturate(i.masks.r),cuff=saturate(i.masks.g),tip=saturate(i.masks.b);
  // Object-space triangular fabric print continues across the articulated hand.
  half3 printColor=tex2D(_PrintTex,p*(125.0/8.0)).rgb;
  half panel=1-smoothstep(.022,.036,abs(p.x));half3 back=lerp(_TrimColor.rgb,_BackColor.rgb,panel);half3 color=lerp(lerp(back,printColor,_PrintStrength),_PalmColor.rgb,max(palm,tip));color=lerp(color,_TrimColor.rgb,cuff);half seam=4*cuff*(1-cuff)*(1-palm);color=lerp(color,_AccentColor.rgb,seam*.65);
  float2 weave=p*1400;float fade=saturate(1-max(fwidth(weave.x),fwidth(weave.y)));
  float grain=1+.07*fade*sin(weave.x*6.283)*sin(weave.y*6.283);
  float2 grid=p*320;float2 cell=abs(frac(grid)-.5);float grip=smoothstep(.15,.25,length(cell));
  float gripFade=saturate(1-max(fwidth(grid.x),fwidth(grid.y)));
  color*=grain*(1-.22*palm*gripFade*(1-grip));
  // Rough cloth and rubber retain their shape through broad, restrained highlights.
  half3 n=normalize(i.normal),light=normalize(_WorldSpaceLightPos0.xyz),view=normalize(UnityWorldSpaceViewDir(i.world));
  half3 ambient=max(half3(.13,.16,.19),ShadeSH9(half4(n,1)));
  half diffuse=saturate(dot(n,light));half spec=pow(saturate(dot(n,normalize(light+view))),lerp(12,18,palm))*.03;
  half rim=pow(1-saturate(dot(n,view)),3)*.035;
  return half4(color*(ambient+_LightColor0.rgb*diffuse*.75)+_LightColor0.rgb*spec+rim,1);
 }
 ENDCG
 }}
}
