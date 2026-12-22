using UnityEditor;
using UnityEngine;

namespace Underwater.Editor {
 public sealed class ReefMipPreview : EditorWindow {
  QuestReefPerformance.StreamTarget[] targets;
  Vector2 scroll;
  double next;
  bool previous,previousForce,previousDiscard;
  int quality;
  string filter="";

  [MenuItem("Underwater/Texture Streaming Preview")]
  static void Open()=>GetWindow<ReefMipPreview>("Reef Mips");

  void OnEnable(){
   EditorApplication.playModeStateChanged+=PlayChanged;
   EditorApplication.hierarchyChanged+=StopPreview;
  }
  void OnDisable(){
   EditorApplication.playModeStateChanged-=PlayChanged;
   EditorApplication.hierarchyChanged-=StopPreview;
   StopPreview();
  }
  void PlayChanged(PlayModeStateChange state)=>StopPreview();
  void StopPreview(){
   if(targets==null)return;
   foreach(var x in targets)
    if(x.texture&&x.requested>=0)x.texture.ClearRequestedMipmapLevel();
   targets=null;
   Texture.streamingTextureForceLoadAll=previousForce;
   Texture.streamingTextureDiscardUnusedMips=previousDiscard;
   if(QualitySettings.GetQualityLevel()==quality)QualitySettings.streamingMipmapsActive=previous;
   SceneView.RepaintAll();
   Repaint();
  }
  void Update(){
   if(targets==null||EditorApplication.timeSinceStartup<next)return;
   if(EditorApplication.isPlayingOrWillChangePlaymode||quality!=QualitySettings.GetQualityLevel()){
    StopPreview();return;
   }
   next=EditorApplication.timeSinceStartup+.2;
   var scene=SceneView.lastActiveSceneView;
   if(!scene||!scene.camera)return;
   QuestReefPerformance.ApplyStreaming(targets,scene.camera.transform.position);
   SceneView.RepaintAll();
   Repaint();
  }
  static string Size(Texture2D t,int mip)=>mip<0?"—":Mathf.Max(1,Mathf.Max(t.width,t.height)>>mip).ToString();
  void OnGUI(){
   if(targets==null){
    EditorGUILayout.HelpBox("In Edit mode, move the Scene camera to test Quest mip requests. Preview temporarily enables mip streaming. Close or stop to clear requests.",MessageType.Info);
    using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
     if(GUILayout.Button("Start Scene preview")){
      targets=QuestReefBuild.CollectStreamingTargets();
      previous=QualitySettings.streamingMipmapsActive;
      quality=QualitySettings.GetQualityLevel();
      previousForce=Texture.streamingTextureForceLoadAll;
      QualitySettings.streamingMipmapsActive=true;
      previousDiscard=Texture.streamingTextureDiscardUnusedMips;
      Texture.streamingTextureForceLoadAll=false;
      Texture.streamingTextureDiscardUnusedMips=true;
     }
    return;
   }
   if(GUILayout.Button("Stop preview")){StopPreview();return;}
   EditorGUILayout.HelpBox("Requested and loaded sizes are pixels on the longest edge. Shared textures follow the closest user. Editor residency can differ from Quest.",MessageType.None);
   filter=EditorGUILayout.TextField("Filter",filter);
   EditorGUILayout.BeginHorizontal();
   GUILayout.Label("Texture",EditorStyles.boldLabel);
   foreach(string title in new[]{"Range*","Request","Loaded"})GUILayout.Label(title,EditorStyles.boldLabel,GUILayout.Width(60));
   EditorGUILayout.EndHorizontal();
   scroll=EditorGUILayout.BeginScrollView(scroll);
   foreach(var x in targets){
    var t=x.texture;
    if(!t||t.name.IndexOf(filter,System.StringComparison.OrdinalIgnoreCase)<0)continue;
    EditorGUILayout.BeginHorizontal();
    if(GUILayout.Button(new GUIContent(t.name,AssetDatabase.GetAssetPath(t)),EditorStyles.linkLabel))EditorGUIUtility.PingObject(t);
    GUILayout.Label(x.distance<=14?"≤14 m":x.distance.ToString("F1")+" m",GUILayout.Width(60));
    GUILayout.Label(Size(t,x.requested),GUILayout.Width(60));
    GUILayout.Label(Size(t,t.loadedMipmapLevel),GUILayout.Width(60));
    EditorGUILayout.EndHorizontal();
   }
   EditorGUILayout.EndScrollView();
   GUILayout.Label("* Bounds distance adjusted for object size",EditorStyles.miniLabel);
  }
 }
}
