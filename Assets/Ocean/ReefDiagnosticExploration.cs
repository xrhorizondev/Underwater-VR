using System;
using System.Reflection;
namespace Underwater {
// Used only by explicit diagnostics: measure active exploration, then restore UI.
public sealed class ReefDiagnosticExploration:IDisposable {
 readonly Diver diver;readonly FieldInfo field;readonly bool previous;
 public ReefDiagnosticExploration(){diver=Diver.Instance;field=typeof(Diver).GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic);if(diver&&field!=null){previous=(bool)field.GetValue(diver);field.SetValue(diver,false);}}
 static readonly System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem> displays=new();
 public static bool RenderingReady(){
#if UNITY_ANDROID && !UNITY_EDITOR
  if(!UnityEngine.Application.isFocused)return false;UnityEngine.SubsystemManager.GetSubsystems(displays);foreach(var display in displays)if(display.running&&display.GetRenderPassCount()>0){display.GetRenderPass(0,out var pass);if(pass.GetRenderParameterCount()>0)return true;}return false;
#else
  return true;
#endif
 } public void Dispose(){if(diver&&field!=null)field.SetValue(diver,previous);}
}
}
