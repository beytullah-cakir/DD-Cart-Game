# Unity 6.3 LTS — Deprecated APIs

**Last verified:** 2026-02-13

Quick lookup table for deprecated APIs and their replacements.
Format: **Don't use X** → **Use Y instead**

---

## Input

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Input.GetKey()` | `Keyboard.current[Key.X].isPressed` | New Input System |
| `Input.GetKeyDown()` | `Keyboard.current[Key.X].wasPressedThisFrame` | New Input System |
| `Input.GetMouseButton()` | `Mouse.current.leftButton.isPressed` | New Input System |
| `Input.GetAxis()` | `InputAction` callbacks | New Input System |
| `Input.mousePosition` | `Mouse.current.position.ReadValue()` | New Input System |

**Migration:** Install `com.unity.inputsystem` package.

---

## UI

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Canvas` (UGUI) | `UIDocument` (UI Toolkit) | UI Toolkit is now production-ready |
| `Text` component | `TextMeshPro` or UI Toolkit `Label` | Better rendering, fewer draw calls |
| `Image` component | UI Toolkit `VisualElement` with background | More flexible styling |

**Migration:** UGUI still works, but UI Toolkit is recommended for new projects.

---

## DOTS/Entities

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `ComponentSystem` | `ISystem` (unmanaged) | Entities 1.0+ complete rewrite |
| `JobComponentSystem` | `ISystem` with `IJobEntity` | Burst-compatible |
| `GameObjectEntity` | Pure ECS workflow | No GameObject conversion |
| `EntityManager.CreateEntity()` (old signature) | `EntityManager.CreateEntity(EntityArchetype)` | Explicit archetype |
| `ComponentDataFromEntity<T>` | `ComponentLookup<T>` | Entities 1.0+ rename |

**Migration:** See Entities package migration guide. Major refactor required.

---

## Rendering

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `CommandBuffer.DrawMesh()` | RenderGraph API | URP/HDRP render passes |
| `OnPreRender()` / `OnPostRender()` | `RenderPipelineManager` callbacks | SRP compatibility |
| `Camera.SetReplacementShader()` | Custom render pass | Not supported in SRP |

---

## Physics

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Physics.RaycastAll()` | `Physics.RaycastNonAlloc()` | Avoid GC allocations |
| `Rigidbody.velocity` (direct write) | `Rigidbody.AddForce()` | Better physics stability |

---

## Asset Loading

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `Resources.Load()` | Addressables | Better memory control, async loading |
| Synchronous asset loading | `Addressables.LoadAssetAsync()` | Non-blocking |

---

## Animation

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| Legacy Animation component | Animator Controller | Mecanim system |
| `Animation.Play()` | `Animator.Play()` | State machine control |

---

## Particles

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| Legacy Particle System | Visual Effect Graph | GPU-accelerated, more performant |

---

## Scripting

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `WWW` class | `UnityWebRequest` | Modern async networking |
| `Application.LoadLevel()` | `SceneManager.LoadScene()` | Scene management |

---

## Platform-Specific

### WebGL
| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| WebGL 1.0 | WebGL 2.0 or WebGPU | Unity 6+ defaults to WebGPU |

---

## Quick Migration Patterns

### Input Example
```csharp
// ❌ Deprecated
if (Input.GetKeyDown(KeyCode.Space)) {
    Jump();
}

// ✅ New Input System
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) {
    Jump();
}
```

### Asset Loading Example
```csharp
// ❌ Deprecated
var prefab = Resources.Load<GameObject>("Enemies/Goblin");

// ✅ Addressables
var handle = Addressables.LoadAssetAsync<GameObject>("Enemies/Goblin");
await handle.Task;
var prefab = handle.Result;
```

### UI Example
```csharp
// ❌ Deprecated (UGUI)
GetComponent<Text>().text = "Score: 100";

// ✅ TextMeshPro
GetComponent<TextMeshProUGUI>().text = "Score: 100";

// ✅ UI Toolkit
rootVisualElement.Q<Label>("score-label").text = "Score: 100";
```

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/deprecated-features.html
- https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Migration.html

---

## 6.3 → 6.6

**Last verified:** 2026-12-28. Sources: the upgrade guides and What's New pages listed in `VERSION.md`. *(summary)* = from a model-summarised half of a long page. NOT SOURCEABLE = not stated by the fetched pages.

| Don't use | Use instead | Since |
|-----------|-------------|-------|
| `InstanceID` property / `Object.GetInstanceID`, `Resources.InstanceIDToObject`, `Selection.instanceIDs` | `EntityId` equivalents | 6.4 deprecated, 6.5 compile error. NOT SOURCEABLE — the full list of 6.4-deprecated methods |
| `LightShadowCasterMode.NonLightmappedOnly` / `Everything` | `ShadowMask` / `DistanceShadowMask` | 6.4 |
| URP Compatibility Mode, `URP_COMPATIBILITY_MODE` define | Render Graph | 6.4 removed |
| `IVolume` | `VolumeGizmoDrawer` | 6.4 |
| PVRTC textures | ASTC or ETC | 6.4 |
| `GameObject.rigidbody`, `.camera`, `Component.renderer` etc. | `GetComponent<T>()` | 6.5 removed |
| `GameObject.AddComponent(string)` | `AddComponent<T>()` | 6.5 removed |
| `Entities.ForEach` / `Job.WithCode` | `IJobEntity` + `SystemAPI.Query` / `IJob` | 6.5 removed |
| `IAspect` | `Component` + `EntityQuery` | 6.5 removed |
| `ModelImporter.isFileScaleUsed` | `useFileScale` | 6.5 compile error |
| `ModelImporter.normalImportMode` | `importNormals` | 6.5 compile error |
| `ModelImporter.optimizeMesh` | `optimizeMeshPolygons` and/or `optimizeMeshVertices` | 6.5 compile error |
| `ModelImporter.resampleRotations` | `resampleCurves` | 6.5 compile error |
| `ModelImporter.splitTangentsAcrossSeams`, `tangentImportMode` | `importTangents` | 6.5 compile error |
| Reflection Probe Node | Custom Function node calling `SHADERGRAPH_REFLECTION_PROBE` | 6.5 |
| Built-In Render Pipeline | URP (BiRP supported through 6.7 LTS) | 6.5 deprecated |
| Dynamic batching | "Choose a method for optimizing calls" (Unity optimization guide) | 6.5 deprecated, 6.6 obsolete |
| Entities Journaling window and API | NOT SOURCEABLE — replacement not stated | 6.5 |
| `EditorApplication.playModeStateChanged`, `InitializeOnLoad` / `RuntimeInitializeOnLoad` (pre-allocation) | `OnEnteringPlayModeAttribute`, `OnCodeInitializingAttribute` | 6.5 *(summary)*, unconfirmed on the upgrade guide |
| `UNITY_64` | runtime `IntPtr.Size` check | 6.6 deprecated, removed 6.8 |
| `DEVELOPMENT_BUILD` | `UNITY_ENABLE_CHECKS`, `UNITY_INCLUDE_INSTRUMENTATION`, or `Debug.isDebugBuild` (runtime) | 6.6 deprecated, removed 6.8 |
| `BuildOptions.ForceEnableAssertions` | `PlayerSettings.SetManagedCodeVariant(namedBuildTarget, ManagedCodeVariant.Checked)` | 6.6 |
| `CoreBuildData.developmentBuild` | `CoreBuildData.useDiagnosticChecks` | 6.6 |
| Managed components (class `IComponentData`, managed `ISharedComponentData`, `GetComponentObject`/`SetComponentObject`) | unmanaged structs with `UnityObjectRef<T>`; `GetCompanion<T>` | 6.6 *(summary)* |
| Entities Hierarchy window | standard Hierarchy window | 6.6 |
| Burst package, Performance Testing package | built-in `Unity.Burst`, core `Unity.PerformanceTesting` | 6.6 |
| Progressive CPU Lightmapper | Unity Compute Light Baker or Progressive GPU Lightmapper | 6.6 |
| Legacy UXML Factory/Traits, `DefaultEventSystem.LegacyInputProcessor` | NOT SOURCEABLE — replacement not stated | 6.6 removed |
