# XR Horizon Automatic LOD Generator • 1.0.0

This is an editor extension for Unity 6. It uses UnityMeshSimplifier 3.1.1 and Unity's built-in LODGroup. Tested with Unity 6000.3.24f1.

## Install from the ZIP

1. Extract the archive outside your project. If the project already contains UnityMeshSimplifier 3.1.1, keep that copy and skip step 2.
2. For offline installation, copy the bundled com.whinarn.unitymeshsimplifier folder from OfflineDependency into the project's Packages folder. Alternatively install the dependency with Package Manager using the Git URL below.
3. Copy XRHorizon.AutomaticLOD into Assets. Alternatively use Package Manager → Install package from disk and choose XRHorizon.AutomaticLOD/package.json. Use only one installation method.
4. After compilation open Tools → XR Horizon → Automatic LOD Generator. No setup component, renderer feature or XR changes are needed.

UnityMeshSimplifier source revision used for testing

    https://github.com/Whinarn/UnityMeshSimplifier.git#53fdb3122645bcd3ad2c258235200dff3dfbaa9b

The offline dependency includes upstream runtime and editor code, package metadata, the MIT license and third-party notices. Retain these notices when redistributing the dependency. The generator's source is separate from that dependency.

If the menu is absent, resolve compilation errors in the Console and verify that exactly one copy of Whinarn.UnityMeshSimplifier.Runtime is available. Do not install the ZIP itself as a Unity package.

## Removing the editor tool

Remove just the generator folder or uninstall the local package. Generated scenes use Unity components and meshes. Keep all generated assets referenced by scenes or prefabs.
