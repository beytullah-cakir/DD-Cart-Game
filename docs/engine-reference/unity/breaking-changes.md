# Unity 6.3 LTS → 6.6 — Breaking Changes (6.3 LTS sections below, 6.3 → 6.6 section at the end)

**Last verified:** 2026-02-13

This document tracks breaking API changes and behavioral differences between Unity 2022 LTS
(likely in model training) and Unity 6.3 LTS (current version). Organized by risk level.

## HIGH RISK — Will Break Existing Code

### Entities/DOTS API Complete Overhaul
**Versions:** Entities 1.0+ (Unity 6.0+)

```csharp
// ❌ OLD (pre-Unity 6, GameObjectEntity pattern)
public class HealthComponent : ComponentData {
    public float Value;
}

// ✅ NEW (Unity 6+, IComponentData)
public struct HealthComponent : IComponentData {
    public float Value;
}

// ❌ OLD: ComponentSystem
public class DamageSystem : ComponentSystem { }

// ✅ NEW: ISystem (unmanaged, Burst-compatible)
public partial struct DamageSystem : ISystem {
    public void OnCreate(ref SystemState state) { }
    public void OnUpdate(ref SystemState state) { }
}
```

**Migration:** Follow Unity's ECS migration guide. Major architectural changes required.

---

### Input System — Legacy Input Deprecated
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: Input class (deprecated)
if (Input.GetKeyDown(KeyCode.Space)) { }

// ✅ NEW: Input System package
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) { }
```

**Migration:** Install Input System package, replace all `Input.*` calls with new API.

---

### URP/HDRP Renderer Feature API Changes
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: ScriptableRenderPass.Execute signature
public override void Execute(ScriptableRenderContext context, ref RenderingData data)

// ✅ NEW: Uses RenderGraph API
public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
```

**Migration:** Update custom render passes to use RenderGraph API.

---

## MEDIUM RISK — Behavioral Changes

### Addressables — Asset Loading Returns
**Versions:** Unity 6.2+

Asset loading failures now throw exceptions by default instead of returning null.
Add proper exception handling or use `TryLoad` variants.

```csharp
// ❌ OLD: Silent null on failure
var handle = Addressables.LoadAssetAsync<Sprite>("key");
var sprite = handle.Result; // null if failed

// ✅ NEW: Throws on failure, use try/catch or TryLoad
try {
    var handle = Addressables.LoadAssetAsync<Sprite>("key");
    var sprite = await handle.Task;
} catch (Exception e) {
    Debug.LogError($"Failed to load: {e}");
}
```

---

### Physics — Default Solver Iterations Changed
**Versions:** Unity 6.0+

Default solver iterations increased for better stability.
Check `Physics.defaultSolverIterations` if you rely on old behavior.

---

## LOW RISK — Deprecations (Still Functional)

### UGUI (Legacy UI)
**Status:** Deprecated but supported
**Replacement:** UI Toolkit

UGUI still works but UI Toolkit is recommended for new projects.

---

### Legacy Particle System
**Status:** Deprecated
**Replacement:** Visual Effect Graph (VFX Graph)

---

### Old Animation System
**Status:** Deprecated
**Replacement:** Animator Controller (Mecanim)

---

## Platform-Specific Breaking Changes

### WebGL
- **Unity 6.0+**: WebGPU is now the default (WebGL 2.0 fallback available)
- Update shaders for WebGPU compatibility

### Android
- **Unity 6.0+**: Minimum API level raised to 24 (Android 7.0)

### iOS
- **Unity 6.0+**: Minimum deployment target raised to iOS 13

---

## Migration Checklist

When upgrading from 2022 LTS to Unity 6.3 LTS:

- [ ] Audit all DOTS/ECS code (complete rewrite likely needed)
- [ ] Replace `Input` class with Input System package
- [ ] Update custom render passes to RenderGraph API
- [ ] Add exception handling to Addressables calls
- [ ] Test physics behavior (solver iterations changed)
- [ ] Consider migrating UGUI to UI Toolkit for new UI
- [ ] Update WebGL shaders for WebGPU
- [ ] Verify minimum platform versions (Android/iOS)

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- https://docs.unity3d.com/Packages/com.unity.entities@1.3/manual/upgrade-guide.html

---

## 6.3 → 6.6

**Last verified:** 2026-12-28. Sources: the 6.3→6.4, 6.4→6.5 and 6.5→6.6 upgrade guides and What's New pages under https://docs.unity.com/en-us/engine/6000.6/manual/ , `.../6000.5/manual/` (URLs in `VERSION.md`). Items marked *(summary)* come from a model-summarised half of a long page, not verbatim text. Platform-only changes (Android, iOS) are kept short; this project targets PC.

### 6.3 → 6.4
- `Object.Destroy` now invokes `OnDisable` on components of **all descendants**, not only the object and its direct children. Manual workarounds that propagate `OnDisable` now run twice: remove them.
- Asset import: dependents reimport only when the dependency's *artifact* changes. A `ScriptedImporter` or `AssetPostprocessor` may stop running; declare `AssetImportContext.DependsOnSourceAsset` or `DependsOnArtifact`.
- **URP Compatibility Mode removed.** Custom render passes need Render Graph; the `URP_COMPATIBILITY_MODE` define is gone.
- `LightShadowCasterMode.NonLightmappedOnly` → `ShadowMask`, `Everything` → `DistanceShadowMask` (scripts auto-updated).
- SRP Core's dependency on `com.unity.modules.physics` is now soft: disabling the physics module breaks local volumes. `IVolume` removed, use `VolumeGizmoDrawer`.
- Project Auditor is built into the Editor; custom analyzers using `CodeModuleInstructionAnalyzer` / `InstructionAnalysisContext` stop working (now internal).
- PVRTC texture format removed.

### 6.4 → 6.5
- **`InstanceID` integer APIs are compile errors.** `EntityId` is 8 bytes: code that stores it as `int` loses data. Do not use `EntityId.GetHashCode()` as a dictionary key.
- **`Entities.ForEach`, `Job.WithCode` and `IAspect` removed.**
- Obsolete `GameObject`/`Component` accessors (`GameObject.rigidbody`, `Component.renderer`, ...) and `GameObject.AddComponent(string)` removed.
- `LowLevelPhysics2D` renamed `PhysicsCore2D`, namespace `Unity.U2D.Physics` (6.3/6.4 projects migrated automatically). `#if UNITY_6000_5_OR_NEWER` keeps source compatible with the old namespace.
- Editor log is project-local (`ProjectName/Logs/Editor.log`) by default. Scripts or CI reading the global log break; use `Application.consoleLogPath`.
- Previously obsolete `ModelImporter` APIs are compile errors.
- Rendering Debugger moved to UI Toolkit; uGUI/IMGUI custom control classes removed. Render Pipeline Core no longer depends on `com.unity.ugui`: add it manually if needed. Legacy Render Graph API obsolete (custom SRPs only).
- VR Module removed. ReplayKit (iOS) removed. Android: min API 26, x86-64 target removed, Gradle 8.13 → 9.1.0 and AGP 8.10.0 → 9.0.0.
- Built-In Render Pipeline deprecated, supported through 6.7 LTS.

### 6.5 → 6.6
- **Cinemachine 2 projects are auto-updated to Cinemachine 3**, a different API and data format; Cinemachine is now a core package.
- YAML: word wrapping disabled and "Reduce Version Control Noise" removed. Expect unrelated YAML diffs.
- Render Pipeline Core no longer depends on Terrain: add `com.unity.modules.terrain` if needed. Legacy Rendering Debugger APIs (`DebugState`, `DebugState<T>`, legacy `DebugUIDrawer`) no longer compile.
- UI Toolkit: `DefaultEventSystem.LegacyInputProcessor` removed; `UIToolkitInputConfiguration.SetRuntimeInputBackend` is a compile error. Legacy UXML Factory/Traits removed.
- `UNITY_64` and `DEVELOPMENT_BUILD` deprecated (warnings become errors under warnings-as-errors; removed in 6.8 per the guide). A Development Build with the default Managed Code Variant (Release) no longer includes those diagnostics.
- Dynamic batching is obsolete.
- Meshes used by Particle System Shape, Terrain Detail Mesh or Mesh Collider must have Read/Write enabled, or the build fails.
- Enter Play Mode defaults to "Reload Scene only" for **new** projects. NOT SOURCEABLE — behaviour for existing projects, not stated at the 6.6 What's New page or forum post.
- Burst and Performance Testing become built-in/core *(summary)*. NOT SOURCEABLE — what breaks, not stated.
- Android: Legacy and Round icons removed (Adaptive only); minimum OpenGL ES 3.0 → 3.1.
