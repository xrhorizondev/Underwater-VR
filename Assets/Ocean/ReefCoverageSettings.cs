using UnityEngine;
namespace Underwater {
// Fixed coverage variants avoid Vulkan's dynamic sample-mask translation issue.
public static class ReefCoverageSettings {
 public static void SetSamples(int samples){int count=samples>=8?8:samples>=4?4:samples>=2?2:1;Shader.SetGlobalFloat("_ReefMsaaSamples",count);Set("REEF_MSAA_8",count==8);Set("REEF_MSAA_2",count==2);Set("REEF_MSAA_1",count==1);}
 static void Set(string keyword,bool enabled){if(enabled)Shader.EnableKeyword(keyword);else Shader.DisableKeyword(keyword);}
}
}
