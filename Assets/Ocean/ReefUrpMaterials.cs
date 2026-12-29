using UnityEngine;
using UnityEngine.Rendering;

namespace Underwater {
// Only stock URP shaders. Legacy properties are read before changing the shader.
public static class ReefUrpMaterials {
 public static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
 public static Material Particle() {
  var template=Resources.Load<Material>("UrpRuntimeParticles");
  var material=template?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
  Surface(material,true,false);return material;
 }
 public static void Surface(Material material,bool transparent,bool cutout) {
  material.SetFloat("_Surface",transparent?1:0);material.SetFloat("_Blend",0);
  material.SetFloat("_SrcBlend",(float)(transparent?BlendMode.SrcAlpha:BlendMode.One));
  material.SetFloat("_DstBlend",(float)(transparent?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));
  material.SetFloat("_ZWrite",transparent?0:1);material.SetFloat("_AlphaClip",cutout?1:0);
  if(transparent)material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
  if(cutout)material.EnableKeyword("_ALPHATEST_ON");else material.DisableKeyword("_ALPHATEST_ON");
  material.SetOverrideTag("RenderType",transparent?"Transparent":cutout?"TransparentCutout":"Opaque");
  material.renderQueue=transparent?3000:cutout?2450:2000;
  material.SetShaderPassEnabled("ShadowCaster",!transparent);
 }
 public static bool Convert(Material material) {
  if(!material||!material.shader)return false;
  string shader=material.shader.name;
  if(shader=="Underwater/Fogged Transparent Lit"||shader=="Underwater/Realistic Seagrass URP"||
     shader=="Underwater/Quest Tissue"||shader=="Underwater/Quest Opaque Reef")return false;
  if(shader.StartsWith("Universal Render Pipeline/")||shader.StartsWith("UI/")||shader.StartsWith("TextMeshPro/")||shader.StartsWith("Skybox/"))return false;
  if(shader=="Underwater/Blue Water Column") {
   material.shader=Shader.Find("Skybox/Procedural");material.shaderKeywords=System.Array.Empty<string>();
   material.SetFloat("_SunDisk",0);material.SetFloat("_AtmosphereThickness",0);
   material.SetColor("_SkyTint",new Color(.018f,.2f,.32f));material.SetColor("_GroundColor",new Color(.018f,.2f,.32f));
   return true;
  }
  var texture=material.HasProperty("_MainTex")?material.GetTexture("_MainTex"):null;
  var scale=material.HasProperty("_MainTex")?material.GetTextureScale("_MainTex"):Vector2.one;
  var offset=material.HasProperty("_MainTex")?material.GetTextureOffset("_MainTex"):Vector2.zero;
  var color=material.HasProperty("_Color")?material.GetColor("_Color"):material.HasProperty("_BackColor")?material.GetColor("_BackColor"):Color.white;
  float smoothness=material.HasProperty("_Glossiness")?material.GetFloat("_Glossiness"):.3f;
  float cull=material.HasProperty("_Cull")?material.GetFloat("_Cull"):shader.StartsWith("Underwater/")?0:2;
  string tag=material.GetTag("RenderType",false);
  bool transparent=tag=="Transparent"||material.renderQueue>=3000;
  bool cutout=tag=="TransparentCutout"||material.IsKeywordEnabled("_ALPHATEST_ON")||shader.Contains("Seagrass");
  bool particle=shader.Contains("Particle")||shader.Contains("Suspended")||shader.Contains("Bubbles")||shader.Contains("Ink");
  bool normal=material.HasProperty("_BumpMap")&&material.GetTexture("_BumpMap");
  bool emission=material.HasProperty("_EmissionColor")&&material.GetColor("_EmissionColor").maxColorComponent>0;
  material.shader=Shader.Find(particle?"Universal Render Pipeline/Particles/Unlit":"Universal Render Pipeline/Lit");
  material.shaderKeywords=System.Array.Empty<string>();
  material.SetTexture("_BaseMap",texture);material.SetTextureScale("_BaseMap",scale);material.SetTextureOffset("_BaseMap",offset);
  material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",smoothness);
  material.SetFloat("_Cull",cull);
  Surface(material,transparent||particle,cutout);
  if(normal)material.EnableKeyword("_NORMALMAP");if(emission)material.EnableKeyword("_EMISSION");
  if(material.HasProperty("_MetallicGlossMap")&&material.GetTexture("_MetallicGlossMap"))material.EnableKeyword("_METALLICSPECGLOSSMAP");
  material.enableInstancing=true;return true;
 }
}
}
