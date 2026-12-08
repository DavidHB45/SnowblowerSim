# U0 recon, part 5: CI runner, camera and input, art handoff, asmdefs (items 8–11)

## Item 8 — CI's Unity runner

- **`-nographics`: not passed, as far as can be verified.** `unity-ci.yml` passes only
  `customParameters: -snowsimPerfScale 4`. `game-ci/unity-test-runner@v4` ships only `dist/index.js` (no
  shell script in its v4 tree). It shells out to the game-ci CLI (`game-ci test --docker …
  --testPlatforms=playmode;editmode;COMBINE_RESULTS --customParameters=…`, per `src/test-args.ts` on its
  main branch). GameCI's editor image defines the `unity-editor` wrapper as
  `xvfb-run -ae /dev/stdout "$UNITY_PATH/Editor/Unity" -batchmode "$@"` (game-ci/docker
  `images/ubuntu/editor/Dockerfile`, "Alias to unity-editor" section; line not counted). So Unity runs in
  **batchmode under a virtual X display, with a graphics device** (software GL under xvfb). The CLI's
  exact final command line and whether EditMode/PlayMode are separate launches were **not verified**
  (that's in game-ci/cli, not fetched). U1-S2's first CI log should be checked for `-nographics` and the
  `GfxDevice` line.
- **What tests can touch there**, given batchmode + xvfb with a graphics device:
  - `new Texture2D(...)`, `GetPixelData`, `Apply(false)`: CPU-side; work even under `-nographics`.
  - `Shader.Find("SnowSim/...")`: works in the Editor for shaders in the project (they're imported
    assets). In a player build, a shader is only included if something references it. U1 builds
    materials in code, so the shader needs a reference (a `Resources/` material or "Always Included
    Shaders", which is a ProjectSettings change → LOCAL STEP).
  - `ShaderUtil.ShaderHasError(shader)` (UnityEditor; EditMode only): reports import/compile errors.
    Under xvfb the shader compiler runs for the editor's graphics API. If CI ever runs with
    `-nographics` (null device), variants may not compile, so a "no error" result there proves less.
  - `ParticleSystem.Simulate`/`Emit` in PlayMode: CPU simulation; works in batchmode.
  - **Burst**: in batchmode Editor, jobs run Burst-compiled if Burst compiles synchronously; otherwise
    the first frames run managed. Tests that need Burst should mark jobs
    `[BurstCompile(CompileSynchronously = true)]`. Burst failures show up as console errors, which
    fail Unity tests via `LogAssert` unless ignored. *(Burst manual / Test Framework behaviour, not
    verified offline; the Shader.Find and ShaderHasError points above are the same.)*
- **Perf-scale helper: none yet.** `grep -ri perfscale` over `unity/Assets` and `src` finds nothing.
  The env var `SNOWSIM_PERF_SCALE` and the arg `-snowsimPerfScale` are set only in `unity-ci.yml:14, 50, 57`.
  The first perf test (U1-S6) needs to add it (e.g. `Tests/PlayMode/PerfScale.cs`: env var → arg →
  1, as CLAUDE.md's P0 invariant says).
- **No local `gh`** on this machine (`scripts/ci-wait.sh` can't run here). No `dotnet` SDK on PATH
  either: T1 ran with the Editor's bundled SDK, `…/6000.6.12f1/Editor/Data/DotNetSdk/dotnet.exe` (8.0.318).

## Item 9 — Cinemachine 6.6 and Input System 1.20, in code

Cinemachine 6.6 (asmdef **`Unity.Cinemachine`**, namespace `Unity.Cinemachine`), paths under
`unity/Library/PackageCache/com.unity.cinemachine@39083c3c55f9/Runtime/`:
`CinemachineBrain` (on the Camera, `Behaviours/CinemachineBrain.cs:31`); `CinemachineCamera`
(`Behaviours/CinemachineCamera.cs:54`; set `Follow`/`LookAt`); body **`CinemachineOrbitalFollow`**
(`Components/CinemachineOrbitalFollow.cs:20`: `OrbitStyle`, `Radius`, `Orbits`, `TargetOffset`,
`HorizontalAxis`/`VerticalAxis`/`RadialAxis` `:89-101`; defaults: H −180…180 wrap, V −10…45 `:144-146`;
recentering per axis) or `CinemachineThirdPersonFollow` (`Components/CinemachineThirdPersonFollow.cs:16`);
aim **`CinemachineRotationComposer`** (`Components/CinemachineRotationComposer.cs:22`); input
`CinemachineInputAxisController` (`Helpers/CinemachineInputAxisController.cs:23`; base
`Core/InputAxisControllerBase.cs:252`). Collision: `CinemachineDeoccluder` (`Behaviours/…:25`) or
`CinemachineDecollider` (`Behaviours/…:19`). The input controller's Input System branch compiles only
under `CINEMACHINE_UNITY_INPUTSYSTEM` (versionDefine on `com.unity.inputsystem`), and its reader wants an
`InputActionReference` (`CinemachineInputAxisController.cs:107`). One can be made in code with
`InputActionReference.Create(InputAction)` (`InputSystem/Runtime/Actions/InputActionReference.cs:198`).
Simpler and testable: skip the controller and write `orbital.HorizontalAxis.Value` / `VerticalAxis.Value`
from `ControlMap` each frame. The camera then never needs the Input System.

Input System 1.20.1 (asmdef **`Unity.InputSystem`**), paths under `…/com.unity.inputsystem@2436e68c60c4/InputSystem/Runtime/Actions/`:
`new InputActionMap(string)` (`InputActionMap.cs:334`); `map.AddAction(name, InputActionType, binding, …)`
(`InputActionSetupExtensions.cs:170`); `action.AddBinding(path, …)` (`:305`);
`action.AddCompositeBinding("2DVector"/"1DAxis", …)` (`:540`) `.With(part, path)` (`:1775`);
`map.Enable()`. Binding groups ("Keyboard&Mouse", "Gamepad") go in the `groups` argument.

**Bootstrap changes for per-mode scenes**: `Bootstrap.Build` (`Bootstrap.cs:52-59`) ignores its `mode`
argument and always builds Sun + Ground, so it needs a branch. **Asmdef direction problem**: Bootstrap lives
in `SnowSim.CoreRuntime`, which references only `SnowSim.Core` and `Unity.InputSystem`. The target layout
puts scene builders in `SnowSim.Levels` (`SnowTestScene`, `GameFlow`) and `ControlMap`/`CameraRig` in
`Scripts/Core` (= CoreRuntime). If Bootstrap calls Levels **and** Levels uses CameraRig/ControlMap,
that's a cyclic asmdef reference, which Unity refuses. See Risks, R4. Also: `BootstrapTests` (PlayMode)
assert the Ground plane exists; U1-S5 drops Ground in SnowWorld modes, so those tests must be scoped to
modes that still build it.

## Item 10 — Art handoff

- **.gitignore** (`.gitignore:80-83`): `/unity/Assets/Art/Models/Machines/**`, re-include folders
  `!/unity/Assets/Art/Models/Machines/**/`, re-include `!…/**/README*.md`. `git check-ignore -v`:
  `Art/Models/Machines/Resources/MachineArtRegistry.asset` → **ignored** (`:81`) ✅; `…/<id>/README.md` →
  tracked (`:83`); `…/<id>/README.md.meta` → **ignored** (Unity regenerates it; GUIDs aren't stable across
  machines, so nothing may reference a README by GUID); `Art/Models/Machines.meta` → tracked (committed in
  `6e9cbd0`).
- **Exports already on this branch, but not where the plan expects them.** `6e9cbd0` committed
  **`unity/Assets/Art/Machines/`** (not `Art/Models/Machines/`), which is **not ignored**: 10 folders,
  `00_T1_SingleStage` (generic), `01_Westinghouse_WSnow18D` … `09_Trackless_MT7`. Each has one FBX
  (1.0–1.4 MB) + `T_*_{AO,BaseColor,MetallicSmoothness,Normal}.png` (1.3–3.0 MB) + `.meta`, 116 files,
  ~110 MB of binaries in plain git (no LFS, no `.gitattributes`). Compared with the plan's export facts:
  **no GLB, no ORM, no README**; folder names aren't roster ids (`01_Westinghouse_WSnow18D` vs
  `westinghouse-wsnow18d`; `08_Ariens_Mammoth850` vs `ariens-mammoth-36`); **MB4 is missing**.
  `Art/Models/Machines/` itself is empty (only `Art/Models/.gitkeep`).
- **Stale old-plan references**: `GreyBoxBlowerFactory.cs:9` "until P11 swaps in real meshes";
  `GreyBoxPrimitives.cs:52` "defined by the controller (P2)"; `BlowerGeometry.cs:47` "September plan"
  (deliberate, documented in CLAUDE.md); CLAUDE.md's examples `P3-S4` (`CLAUDE.md:33, 35`) are
  illustrative only. `docs/asset-recon/machines.md:30-31` still says exports go to the gitignored
  `Art/Models/Machines/<id>/`, which no longer matches the committed path.

## Item 11 — Asmdefs today and what U1–U4 add

Today (`unity/Assets/_Project/**/*.asmdef`): **every runtime asmdef** (`Snow, Machine, Throw, Zones,
Weather, Economy, Levels, UI`) references only `SnowSim.Core`, `allowUnsafeCode: false`.
`SnowSim.CoreRuntime` = `SnowSim.Core` + `Unity.InputSystem`. `SnowSim.Editor` (Editor) = Core + all
nine runtime asmdefs. `SnowSim.Editor.Urp` = `Unity.RenderPipelines.Core.Runtime` +
`…Universal.Runtime`, gated by `SNOWSIM_URP`. Test asmdefs = TestRunner + Core + all runtime (EditMode
also `SnowSim.Editor`), `overrideReferences` with `nunit.framework.dll`. The Core package asmdef:
`allowUnsafeCode: true`, `noEngineReferences: true` (`src/SnowSim.Core/SnowSim.Core.asmdef`).

Needed (names verified in the package caches: `Unity.Burst`, `Unity.Collections`, `Unity.Mathematics`,
`Unity.Cinemachine`, `UnityEngine.UI`, `Unity.InputSystem`):

| Asmdef | Adds | Phase |
|---|---|---|
| SnowSim.Snow | Unity.Burst, Unity.Collections, Unity.Mathematics; **allowUnsafeCode: true** | U1 |
| SnowSim.Levels | SnowSim.Snow, Machine, Throw, Zones, UI, (CoreRuntime: see R4) | U1–U4 |
| SnowSim.Machine | SnowSim.Snow (SnowWorld tick hook), Unity.Mathematics | U2 |
| SnowSim.CoreRuntime | Unity.Cinemachine (CameraRig); Levels **or** an inversion (R4) | U1–U2 |
| SnowSim.UI | UnityEngine.UI; SnowSim.Machine (HUD reads the driver) | U2 |
| SnowSim.Throw | SnowSim.Snow, SnowSim.Machine (ThrowPlume at ChuteExit) | U3 |
| SnowSim.Zones | SnowSim.Snow (overlay globals) | U4 |
| Tests.EditMode / PlayMode | Unity.Burst, Unity.Collections, Unity.Mathematics (job tests) | U1 |
