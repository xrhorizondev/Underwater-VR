using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Underwater {
 // Keep the stock feature for editor views and non-XR cameras.
 public sealed class ReefDepthFeature : FullScreenPassRendererFeature {
  WaterPass water;
  public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data) {
   if(Application.platform!=RuntimePlatform.Android || !data.cameraData.camera.stereoEnabled ||
      !passMaterial || !fetchColorBuffer || bindDepthStencilAttachment || passIndex!=0 ||
      requirements!=ScriptableRenderPassInput.Depth || data.cameraData.cameraType!=CameraType.Game){
    base.AddRenderPasses(renderer,ref data);
    return;
   }
   water??=new WaterPass();
   water.material=passMaterial;
   water.renderPassEvent=(RenderPassEvent)injectionPoint;
   water.requiresIntermediateTexture=true;
   water.ConfigureInput(ScriptableRenderPassInput.Depth);
   renderer.EnqueuePass(water);
  }
  sealed class WaterPass : ScriptableRenderPass {
   public Material material;
   sealed class Draw { public TextureHandle source; public Material material; }
   public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame) {
    var resources=frame.Get<UniversalResourceData>();
    var source=resources.activeColorTexture;
    // Preserve stereo slices, format and MSAA for subsequent transparent draws.
    // Read the resolved opaque color directly instead of copying it and reading it back.
    var desc=graph.GetTextureDesc(source);
    desc.name="Reef water color";
    desc.clearBuffer=false;
    var output=graph.CreateTexture(desc);
    using(var builder=graph.AddRasterRenderPass<Draw>("Reef depth zones",out var draw)){
     draw.source=source;
     draw.material=material;
     builder.UseTexture(source);
     builder.UseTexture(resources.cameraDepthTexture);
     builder.SetRenderAttachment(output,0,AccessFlags.WriteAll);
     builder.SetRenderFunc(static (Draw d,RasterGraphContext ctx)=>
      Blitter.BlitTexture(ctx.cmd,d.source,new Vector4(1,1,0,0),d.material,0));
    }
    resources.cameraColor=output;
   }
  }
 }
}
