# Dolphin comparison scene

Open `Assets/Scenes/Dolphin_New_vs_Old.unity` and press Play.

- Left, NEW: the dolphin from `model-61a-bottlenose-dolphin.zip`, using its full 40,208-triangle mesh, 19-bone rig and original 1.25125-second swim. The gentler-tail adaptation is not used here.
- Right, OLD: the previous project dolphin from `Assets/UnderwaterArt/SuppliedSharkDolphin/Dolphin/Dolphin.fbx`, using its 30,652-triangle mesh and original 2.24-second swim.

Both models face the same direction, have the same displayed body length, and loop automatically at their original playback speeds. The comparison camera, lighting and labels are saved in the scene. There are no navigation or movement scripts on the dolphins in this inspection scene.

Unity 6000.4.5f1 creation and actual Play-mode checks exited with code 0. Both clips played and looped, with tail-bone motion confirmed. `ScenePreview.png` is captured from actual Play mode. The underwater gameplay scene and build scene list were not changed for this request.
