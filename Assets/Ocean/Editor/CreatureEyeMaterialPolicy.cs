using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Underwater.Editor {
public static class CreatureEyeMaterialPolicy {
 public static bool EyeOnly(Material material){
  if(!material)return false;var name=material.name.ToLowerInvariant();
  return name.Contains("eye")&&!name.Contains("skin")&&!name.Contains("mouth")&&!(material.HasProperty("_SurfaceEyes")&&material.GetFloat("_SurfaceEyes")>.5f);
 }
 public static void Apply(Material material,bool save){
  if(!EyeOnly(material))return;string shader=material.shader.name;
  if(new[]{"Standard","Underwater/Imported Marine Skin","Underwater/Reef Surface","Underwater/Wreck Creature Skin"}.Contains(shader))material.shader=Shader.Find("Underwater/Marine Eyes");
  else if(shader=="Underwater/Imported Box Jelly")material.shader=Shader.Find("Underwater/Marine Eyes Transparent");
  foreach(var key in new[]{"_Glossiness","_EyeGloss"})if(material.HasProperty(key))material.SetFloat(key,.35f);
  if(material.HasProperty("_SmoothnessScale"))material.SetFloat("_SmoothnessScale",1);
  if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",0);
  if(material.HasProperty("_EyeSurface"))material.SetFloat("_EyeSurface",1);
  if(material.HasProperty("_SpecColor"))material.SetColor("_SpecColor",new Color(.012f,.012f,.012f,1));
  if(material.HasProperty("_EmissionColor"))material.SetColor("_EmissionColor",Color.black);
  material.DisableKeyword("_EMISSION");material.DisableKeyword("_METALLICGLOSSMAP");
  material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");material.DisableKeyword("_GLOSSYREFLECTIONS_OFF");
  if(save)EditorUtility.SetDirty(material);
 }
}
}
