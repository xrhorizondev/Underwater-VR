using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Underwater.Editor {
// Saved-scene authoring only. Uses temporary rock/sand proxies, never runtime colliders.
public static class ReefCoralGrounding {
 const string ScenePath="Assets/Scenes/Underwater_Realistic.unity",Library="Assets/UnderwaterArt/upated Models/Corals/",Output="Renders/CoralGrounding/";
 sealed class Surface {public MeshCollider collider;public Bounds bounds;public bool sand;public string name;public Vector3[] points;public int[] triangles;}
 sealed class Colony {public Transform root;public Vector3[] body,feet;public Vector3 anchor,original;public Quaternion rotation;public Vector3 scale;public Bounds bounds;public bool sandOnly,rockOnly;public string supportName;public float supportCeiling;}
 static readonly Dictionary<Vector2Int,List<Surface>> grid=new();
 static readonly Dictionary<Mesh,Vector3[]> vertices=new();
 static readonly List<Bounds> occupied=new();
 static readonly List<Vector3> sandSites=new();
 static readonly List<Surface> allSurfaces=new();static readonly List<Mesh> proxyMeshes=new();
 static Bounds sandBounds;static bool hasSandBounds;
 static Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/4),Mathf.FloorToInt(p.z/4));
 static bool Ground(Vector3 point,float ceiling,out RaycastHit hit,out Surface support){
  hit=default;support=null;if(!grid.TryGetValue(Cell(point),out var candidates))return false;
  float top=float.NegativeInfinity;
  foreach(var s in candidates){
   if(point.x<s.bounds.min.x||point.x>s.bounds.max.x||point.z<s.bounds.min.z||point.z>s.bounds.max.z)continue;
   if(s.collider.Raycast(new Ray(new Vector3(point.x,s.bounds.max.y+.2f,point.z),Vector3.down),out var h,s.bounds.size.y+1)&&h.normal.y>=.55f&&h.point.y<=ceiling&&h.point.y>top){top=h.point.y;hit=h;support=s;}
  }
  return support!=null;
 }
 static bool Visible(MeshFilter f){
  var r=f.GetComponent<Renderer>();if(!f.sharedMesh||!r||!r.enabled||!r.gameObject.activeInHierarchy)return false;
  var lod=f.GetComponentInParent<LODGroup>();return !lod||!lod.enabled||lod.GetLODs().Length==0||lod.GetLODs()[0].renderers.Contains(r);
 }
 static Colony Read(Transform root){
  var samples=new List<Vector3>();var all=new List<(MeshFilter filter,Vector3[] points)>();Bounds bounds=default;bool first=true;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>(true).Where(Visible)){
   if(!vertices.TryGetValue(f.sharedMesh,out var points)){points=f.sharedMesh.vertices;vertices.Add(f.sharedMesh,points);}all.Add((f,points));
   int stride=Mathf.Max(1,points.Length/500);
   for(int i=0;i<points.Length;i++){
    var p=f.transform.TransformPoint(points[i]);if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
    if(i%stride==0)samples.Add(p);
   }
  }
  if(first)throw new Exception("Empty visible coral: "+root.name);
  // The brain scan has a substrate pedestal: plant at its shoulder.
  string asset=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root.gameObject);
  float baseY=bounds.min.y+(asset.EndsWith("Corals_6.fbx",StringComparison.Ordinal)?bounds.size.y*.40f:0);
  float band=Mathf.Clamp(bounds.size.y*.025f,.004f,.03f);var feet=new Dictionary<Vector2Int,Vector3>();
  foreach(var pair in all)foreach(var v in pair.points){var p=pair.filter.transform.TransformPoint(v);if(p.y>=baseY-band*.25f&&p.y<=baseY+(asset.EndsWith("Corals_1.fbx",StringComparison.Ordinal)?Mathf.Max(band,bounds.size.y*.08f):band)){
   var key=new Vector2Int(Mathf.FloorToInt((p.x-bounds.min.x)/Mathf.Max(.001f,bounds.size.x)*12),Mathf.FloorToInt((p.z-bounds.min.z)/Mathf.Max(.001f,bounds.size.z)*12));
   if(!feet.TryGetValue(key,out var previous)||p.y<previous.y)feet[key]=p;
  }}
  Vector3 anchor=Vector3.zero;foreach(var p in feet.Values)anchor+=p;anchor/=feet.Count;anchor.y=baseY;
  var footArray=feet.Values.Where((p,i)=>i%Mathf.Max(1,feet.Count/96)==0).Take(128).ToArray();
  bool Under(string name){for(var t=root;t;t=t.parent)if(t.name==name)return true;return false;}
  return new Colony{root=root,body=samples.ToArray(),feet=footArray,anchor=anchor,original=root.position,rotation=root.localRotation,scale=root.localScale,bounds=bounds,sandOnly=Under("Authored sand coral gardens"),rockOnly=Under("Authored coral gardens")};
 }
 static float Overlap(Bounds a,Bounds b){
  Vector3 size=Vector3.Min(a.max,b.max)-Vector3.Max(a.min,b.min);if(size.x<=0||size.y<=0||size.z<=0)return 0;
  float volume=size.x*size.y*size.z;return volume/Mathf.Max(.000001f,Mathf.Min(a.size.x*a.size.y*a.size.z,b.size.x*b.size.y*b.size.z));
 }
 static bool Candidate(Colony c,Vector3 horizontal,out Vector3 delta,out Surface support,out float score,float ceilingOverride=float.NaN){
  delta=default;support=null;score=float.PositiveInfinity;
  var at=c.anchor+horizontal;float rise=Mathf.Clamp(c.bounds.size.y*.7f,.6f,2.5f);
  float ceiling=float.IsNaN(ceilingOverride)?c.anchor.y+rise:ceilingOverride;
  if(!Ground(at,ceiling,out var hit,out support)||c.sandOnly&&!support.sand||c.rockOnly&&support.sand)return false;
  foreach(var step in new[]{Vector3.left*.02f,Vector3.right*.02f,Vector3.forward*.02f,Vector3.back*.02f})
   if(!Ground(at+step,hit.point.y+.15f,out var edge,out _)||Mathf.Abs(edge.point.y-hit.point.y)>.08f)return false;
  delta=horizontal+Vector3.up*(hit.point.y-c.anchor.y-.06f);
  if(horizontal.sqrMagnitude>.001f&&Mathf.Abs(c.anchor.x-Mathf.Sin(c.anchor.z*.115f)*2)>4.5f&&Mathf.Abs(at.x-Mathf.Sin(at.z*.115f)*2)<4.5f)return false;
  // Sink until the downhill rim also contacts the visible support.
  float sink=0;
  foreach(var foot in c.feet){var p=foot+delta;if(!Ground(p,hit.point.y+.3f,out var h,out _))return false;sink=Mathf.Max(sink,p.y-h.point.y-.008f);}
  if(sink>.24f)return false;
  delta.y-=sink;
  var moved=c.bounds;moved.center+=delta;
  if(occupied.Any(b=>Overlap(moved,b)>.32f))return false;
  int touching=0;
  foreach(var foot in c.feet){
   Vector3 p=foot+delta;
   if(!Ground(p,hit.point.y+.3f,out var h,out _))continue;
   float gap=p.y-h.point.y;
   if(gap>=-.36f&&gap<=.012f)touching++;
   if(gap<-.36f||gap>.025f)return false;
  }
  if(touching<c.feet.Length*.95f)return false;
  int tested=0,buried=0;float worst=0;int stride=Mathf.Max(1,c.body.Length/72);
  for(int i=0;i<c.body.Length;i+=stride){
   var p=c.body[i]+delta;if(p.y<hit.point.y+Mathf.Max(.06f,c.bounds.size.y*.15f))continue;
   if(!Ground(p,moved.max.y+.25f,out var h,out _))continue;
   tested++;float depth=h.point.y-p.y;worst=Mathf.Max(worst,depth);if(depth>Mathf.Max(.05f,c.bounds.size.y*.035f))buried++;
  }
  if(worst>Mathf.Max(.18f,c.bounds.size.y*.28f)||tested>0&&buried>tested*.10f)return false;
  score=horizontal.sqrMagnitude+delta.y*delta.y*.65f;return true;
 }
 static bool Fit(Colony c,out Vector3 selected,out Surface surface){
  selected=default;surface=null;float best=float.PositiveInfinity;
  var centre=Vector3.zero;
  // An orphan outside the reef cannot reach support with a local search.
  // Start its search just inside the existing sand, retaining its along-reef position.
  if(hasSandBounds&&(c.anchor.x<sandBounds.min.x||c.anchor.x>sandBounds.max.x||c.anchor.z<sandBounds.min.z||c.anchor.z>sandBounds.max.z)){
   float margin=Mathf.Max(1,c.bounds.extents.magnitude);
   centre=new Vector3(Mathf.Clamp(c.anchor.x,sandBounds.min.x+margin,sandBounds.max.x-margin)-c.anchor.x,0,Mathf.Clamp(c.anchor.z,sandBounds.min.z+margin,sandBounds.max.z-margin)-c.anchor.z);
  }
   for(int ring=0;ring<=48;ring++){
   float radius=ring*.25f;int count=ring==0?1:Mathf.Max(12,Mathf.CeilToInt(radius*20));
   if(centre==Vector3.zero&&radius*radius>best)break;
   for(int j=0;j<count;j++){
    float angle=j*Mathf.PI*2/count;var horizontal=centre+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
    if(Candidate(c,horizontal,out var delta,out var support,out float score)&&score<best){best=score;selected=delta;surface=support;}
   }
  }
  if(surface==null)foreach(var site in sandSites.OrderBy(p=>(p-c.anchor).sqrMagnitude).Take(1000)){
   var horizontal=new Vector3(site.x-c.anchor.x,0,site.z-c.anchor.z);
   if(Candidate(c,horizontal,out var delta,out var support,out float score,site.y+.5f)&&score<best){best=score;selected=delta;surface=support;}
  }
  return surface!=null;
 }
 public static void Run(){
  var scene=EditorSceneManager.OpenScene(ScenePath);Directory.CreateDirectory(Output);grid.Clear();vertices.Clear();occupied.Clear();sandSites.Clear();allSurfaces.Clear();proxyMeshes.Clear();hasSandBounds=false;
  var proxies=EditorSceneManager.NewPreviewScene();var supportTest=typeof(CoralAttachmentRepair).GetMethod("Support",BindingFlags.NonPublic|BindingFlags.Static);
  var roots=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(Visible)
   .Select(f=>PrefabUtility.GetNearestPrefabInstanceRoot(f.gameObject)).Where(go=>go&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go).StartsWith(Library,StringComparison.Ordinal)).Select(go=>go.transform).Distinct().ToArray();
  var colonies=roots.Select(Read).OrderByDescending(c=>c.bounds.size.sqrMagnitude).ToArray();
  if(colonies.Length<1200)throw new Exception("Unexpected coral coverage: "+colonies.Length);
  int surfaceCount=0,movedCount=0,sand=0,rock=0;float maxMove=0;var rows=new List<string>{"root_id,name,support,move_x,move_y,move_z,stem_gap_m"};var unresolved=new List<string>();
  try{
   bool SolidSupport(MeshFilter f){
    if(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(f.gameObject).StartsWith(Library,StringComparison.Ordinal))return false;
    var n=f.name.ToLowerInvariant();if(new[]{"coral","sponge","grass","kelp","plant","anemone"}.Any(n.Contains))return false;
    return (bool)supportTest.Invoke(null,new object[]{f})&&f.name!="Broken hull plank"&&f.name!="Exposed hull rib";
   }
   foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(Visible).Where(SolidSupport)){
    var go=new GameObject("Ground query | "+f.name);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,proxies);
    // Bake the full matrix, including any shear from rotated nonuniform parents.
    var mesh=new Mesh{name="Exact world support"};mesh.indexFormat=f.sharedMesh.indexFormat;mesh.vertices=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();
    var trianglesWorld=f.sharedMesh.triangles;if(f.transform.localToWorldMatrix.determinant<0)for(int i=0;i<trianglesWorld.Length;i+=3){int swap=trianglesWorld[i+1];trianglesWorld[i+1]=trianglesWorld[i+2];trianglesWorld[i+2]=swap;}mesh.triangles=trianglesWorld;mesh.RecalculateBounds();proxyMeshes.Add(mesh);
    var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mesh;
    var s=new Surface{collider=collider,bounds=mesh.bounds,name=f.name,points=mesh.vertices,triangles=trianglesWorld,sand=f.name.StartsWith("Continuous seabed")||f.name.EndsWith("stitched sand")};
    allSurfaces.Add(s);
    if(s.sand){if(hasSandBounds)sandBounds.Encapsulate(s.bounds);else{sandBounds=s.bounds;hasSandBounds=true;}}
    if(s.sand){var points=f.sharedMesh.vertices;var triangles=f.sharedMesh.triangles;int stride=Mathf.Max(1,triangles.Length/3/500);for(int i=0;i+2<triangles.Length;i+=stride*3)sandSites.Add(f.transform.TransformPoint((points[triangles[i]]+points[triangles[i+1]]+points[triangles[i+2]])/3));}
    var min=Cell(s.bounds.min);var max=Cell(s.bounds.max);
    for(int x=min.x;x<=max.x;x++)for(int z=min.y;z<=max.y;z++){var key=new Vector2Int(x,z);if(!grid.TryGetValue(key,out var list)){list=new List<Surface>();grid.Add(key,list);}list.Add(s);}
    surfaceCount++;
   }
   if(surfaceCount<8)throw new Exception("Missing rock/sand supports");
   Physics.SyncTransforms();
   int index=0;
   foreach(var c in colonies){
    if(++index%100==0)Debug.Log("CORAL_GROUNDING_PROGRESS "+index+"/"+colonies.Length);
    if(!Fit(c,out var delta,out var support)){unresolved.Add(c.root.name+" | root="+c.root.position+" anchor="+c.anchor+" size="+c.bounds.size+" feet="+c.feet.Length+" sand="+c.sandOnly+" rock="+c.rockOnly);continue;}
    c.root.position+=delta;PrefabUtility.RecordPrefabInstancePropertyModifications(c.root);
    delta=c.root.position-c.original;
    c.supportName=support.collider.name;
    var query=c.anchor+delta;if(!support.collider.Raycast(new Ray(new Vector3(query.x,support.bounds.max.y+.2f,query.z),Vector3.down),out var baseHit,support.bounds.size.y+1))throw new Exception("Chosen support disappeared");c.supportCeiling=baseHit.point.y+.3f;
    var life=c.root.GetComponentInParent<SeaLife>();if(life&&life.kind=="Fire coral"&&delta.magnitude>.1f)Debug.Log("CORAL_FIRE_SHIFT "+c.root.name+" delta="+delta);
    if(c.root.localScale!=c.scale||Quaternion.Angle(c.root.localRotation,c.rotation)>.001f)throw new Exception("Coral orientation/size changed");
    var bounds=c.bounds;bounds.center+=delta;occupied.Add(bounds);
    if(delta.magnitude>.01f)movedCount++;if(support.sand)sand++;else rock++;maxMove=Mathf.Max(maxMove,delta.magnitude);
    var anchor=c.anchor+delta;if(!Ground(anchor,anchor.y+.35f,out var contact,out _)||(anchor.y-contact.point.y>-.05f||anchor.y-contact.point.y<-.31f))throw new Exception("Base lost ground contact");
    rows.Add($"{GlobalObjectId.GetGlobalObjectIdSlow(c.root)},{c.root.name.Replace(',',' ')},{(support.sand?"sand":"rock")},{delta.x},{delta.y},{delta.z},{anchor.y-contact.point.y}");
   }
   File.WriteAllLines(Output+"Contacts.csv",rows);File.WriteAllLines(Output+"Unresolved.txt",unresolved);
   if(unresolved.Count>0)throw new Exception("Unresolved coral placements: "+unresolved.Count+"; see "+Output+"Unresolved.txt");
   if(!EditorSceneManager.SaveScene(scene))throw new Exception("Grounded scene save failed");
   var identifiers=colonies.Select(c=>GlobalObjectId.GetGlobalObjectIdSlow(c.root)).ToArray();var positions=colonies.Select(c=>c.root.position).ToArray();
   // Opening a scene unloads generated mesh collision data. Rebuild independent
   // world-space query fixtures after reopening rather than reuse stale cooks.
   EditorSceneManager.ClosePreviewScene(proxies);foreach(var mesh in proxyMeshes)if(mesh)UnityEngine.Object.DestroyImmediate(mesh);proxyMeshes.Clear();
   EditorSceneManager.OpenScene(ScenePath);
   proxies=EditorSceneManager.NewPreviewScene();
   foreach(var s in allSurfaces){
    var go=new GameObject("Ground query | "+s.name);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,proxies);
    var mesh=new Mesh{name="Reloaded exact support",indexFormat=s.points.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.vertices=s.points;mesh.triangles=s.triangles;mesh.RecalculateBounds();proxyMeshes.Add(mesh);
    s.collider=go.AddComponent<MeshCollider>();s.collider.sharedMesh=mesh;
   }
   Physics.SyncTransforms();
   for(int i=0;i<colonies.Length;i++){
    var c=colonies[i];c.root=GlobalObjectId.GlobalObjectIdentifierToObjectSlow(identifiers[i]) as Transform;
    if(!c.root||Vector3.Distance(c.root.position,positions[i])>.001f||c.root.localScale!=c.scale||Quaternion.Angle(c.root.localRotation,c.rotation)>.001f)throw new Exception("Saved coral transform changed");
    var anchor=c.anchor+c.root.position-c.original;
    if(!Ground(anchor,anchor.y+.35f,out var contact,out _)||(anchor.y-contact.point.y>-.05f||anchor.y-contact.point.y<-.31f))throw new Exception("Saved coral base lost support: "+c.root.name+" anchor="+anchor+" expected="+c.supportName+" hit="+contact.point+" gap="+(anchor.y-contact.point.y));
   }
   foreach(var c in colonies)foreach(var foot in c.feet){var p=foot+c.root.position-c.original;if(!Ground(p,c.supportCeiling,out var h,out _)||p.y-h.point.y>.025f||p.y-h.point.y<-.36f)throw new Exception("Saved coral footprint unsupported: "+c.root.name+" point="+p+" floor="+h.point+" gap="+(p.y-h.point.y));}
   Capture(colonies);
   File.WriteAllText(Output+"Summary.json",JsonUtility.ToJson(new Report{corals=colonies.Length,moved=movedCount,sand=sand,rock=rock,supports=surfaceCount,maxMove=maxMove},true));
   Debug.Log("CORAL_GROUNDING PASSED: "+colonies.Length+" seated colonies; moved="+movedCount+" sand="+sand+" rock="+rock+"; rotations/scales preserved; no unresolved bases");
  }finally{EditorSceneManager.ClosePreviewScene(proxies);foreach(var mesh in proxyMeshes)if(mesh)UnityEngine.Object.DestroyImmediate(mesh);grid.Clear();vertices.Clear();}
 }
 static void Capture(Colony[] colonies){
  var camera=Camera.main;camera.cullingMask=-1;camera.stereoTargetEye=StereoTargetEyeMask.None;camera.nearClipPlane=.02f;camera.farClipPlane=65;camera.fieldOfView=55;
  var atmosphere=UnityEngine.Object.FindFirstObjectByType<ReefAtmosphere>();var water=atmosphere.GetComponent<ReefUrpWater>();if(!water){water=atmosphere.gameObject.AddComponent<ReefUrpWater>();water.Initialize();}
  var fill=new GameObject("Temporary inspection fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.5f;fill.shadows=LightShadows.None;
  int index=0;var views=new List<string>();
  foreach(bool sand in new[]{false,true})foreach(float z in new[]{0f,32f,64f,224f}){
   var candidates=colonies.Where(c=>sand?c.sandOnly:!c.sandOnly);if(z==32)candidates=candidates.Where(c=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.root.gameObject).EndsWith("Corals_6.fbx",StringComparison.Ordinal));if(z==64)candidates=candidates.Where(c=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.root.gameObject).EndsWith("Corals_1.fbx",StringComparison.Ordinal));var c=candidates.OrderBy(c=>Mathf.Abs(c.anchor.z-z)+Mathf.Abs(c.anchor.x)*.2f).First();
   var bounds=c.bounds;bounds.center+=c.root.position-c.original;float distance=Mathf.Max(1.2f,bounds.size.magnitude*1.5f);
   var anchor=c.anchor+c.root.position-c.original;var focus=anchor+Vector3.up*bounds.size.y*.3f;Vector3 selected=focus+Vector3.up*distance;float best=float.PositiveInfinity;
   foreach(float elevation in new[]{.35f,.65f,1f})for(int angle=0;angle<32;angle++){
    float a=angle*Mathf.PI/16;var candidate=focus+new Vector3(Mathf.Cos(a),elevation,Mathf.Sin(a)).normalized*distance;
    if(Ground(candidate,float.PositiveInfinity,out var floor,out _)&&candidate.y<floor.point.y+.15f)continue;
    var ray=new Ray(candidate,focus-candidate);float length=Vector3.Distance(candidate,focus);
    if(allSurfaces.Any(s=>s.bounds.IntersectRay(ray)&&s.collider.Raycast(ray,out var hit,length-.08f)))continue;
    int obstruction=colonies.Count(other=>other!=c&&new Bounds(other.bounds.center+other.root.position-other.original,other.bounds.size).IntersectRay(ray,out float d)&&d<length-.1f);
    float score=obstruction*100+elevation;if(score<best){best=score;selected=candidate;}
   }
   camera.transform.position=selected;camera.transform.LookAt(focus);fill.transform.rotation=camera.transform.rotation;
   views.Add(index+" "+c.root.name+" base="+anchor+" viewObstructionScore="+best);
   atmosphere.Apply(camera);water.Apply(12);var target=new RenderTexture(960,540,24);RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
   var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(960,540,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();File.WriteAllBytes(Output+(index++)+(sand?"Sand":"Rock")+".png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
  }
  File.WriteAllLines(Output+"Views.txt",views);UnityEngine.Object.DestroyImmediate(fill.gameObject);
 }
 [Serializable] class Report {public int corals,moved,sand,rock,supports;public float maxMove;}
}
}


