using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
public static class ReefDepthZonesSetup {
 public static void Install(){
  const string rendererPath="Assets/URPDefaultResources/Default_Forward_Renderer.asset",materialPath="Assets/UnderwaterArt/UrpWater/DepthZones.mat";
  var shader=Shader.Find("Underwater/Depth Zones");if(!shader)throw new Exception("Missing depth-zone shader");
  var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
  if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}
  var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
  var feature=renderer.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(f=>f.name=="Reef depth zones");
  if(!feature){feature=ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();feature.name="Reef depth zones";AssetDatabase.AddObjectToAsset(feature,renderer);renderer.rendererFeatures.Add(feature);}
  feature.passMaterial=material;feature.fetchColorBuffer=true;feature.requirements=ScriptableRenderPassInput.Depth;
  feature.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;feature.SetActive(true);feature.Create();
  EditorUtility.SetDirty(feature);EditorUtility.SetDirty(renderer);renderer.SetDirty();AssetDatabase.SaveAssets();
  if(ShaderUtil.ShaderHasError(shader))throw new Exception("Depth-zone shader compilation failed");
 }
}
}
