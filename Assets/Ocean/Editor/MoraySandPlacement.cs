using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Underwater.Editor {
public static class MoraySandPlacement {
 [MenuItem("Underwater/Place moray on sand (keep rotation)")]
 public static void Place(){
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Place the moray outside Play mode.");
  var eel=UnityEngine.Object.FindObjectsByType<CurledMorayEncounter>(FindObjectsSortMode.None).Single();
  var transforms=eel.GetComponentsInChildren<Transform>(true);var rotations=transforms.Select(t=>t.localRotation).ToArray();
  Physics.SyncTransforms();var points=OctopusRepairValidation.Points(eel.skin);var local=points.Select(p=>eel.transform.InverseTransformPoint(p)).ToArray();
  var bounds=new Bounds(local[0],Vector3.zero);foreach(var p in local)bounds.Encapsulate(p);
  int axis=bounds.size.x>bounds.size.z?0:2;var support=Enumerable.Range(0,local.Length).GroupBy(i=>Mathf.Clamp(Mathf.FloorToInt((local[i][axis]-bounds.min[axis])/Mathf.Max(.001f,bounds.size[axis])*12),0,11)).Select(g=>g.OrderBy(i=>local[i].y).First()).ToArray();
  float shift=float.NegativeInfinity;
  foreach(int i in support){var p=points[i];if(!Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,6,ReefSphereBody.SolidMask,QueryTriggerInteraction.Ignore)||hit.normal.y<.55f)throw new InvalidOperationException("No suitable sand support under the current eel position.");shift=Mathf.Max(shift,hit.point.y+.008f-p.y);}
  var before=eel.transform.position;Undo.RecordObject(eel.transform,"Place moray on sand");eel.transform.position=before+Vector3.up*shift;Physics.SyncTransforms();
  for(int i=0;i<transforms.Length;i++)if(transforms[i].localRotation!=rotations[i])throw new InvalidOperationException("Moray rotation changed.");
  EditorSceneManager.MarkSceneDirty(eel.gameObject.scene);EditorSceneManager.SaveScene(eel.gameObject.scene);Selection.activeGameObject=eel.gameObject;SceneView.lastActiveSceneView?.FrameSelected();
  Debug.Log($"MORAY_SAND_PLACEMENT_PASS before={before:F5} after={eel.transform.position:F5}; all {rotations.Length} rotations preserved; X/Z unchanged.");
 }
}
}
