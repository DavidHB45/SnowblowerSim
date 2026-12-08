# CLAUDE.md — SnowblowerSim

SnowblowerSim (working title) is a photorealistic, third-person snowblowing career game for PC/Steam, built in Unity 6 LTS with the Universal Render Pipeline (URP) and C#. It is Dave's personal game, not for release, so real makes, models and logos are fine. **You own a snow-removal company.** You start with a small corded-electric blower and 2–3 neighbors' driveways; every storm you clear your route hands-on while snow keeps falling, get paid, and spend on upgrades and bigger machines. Routes grow with the fleet: **2–3 driveways → a cul-de-sac → an HOA → commercial lots → city contracts**, and hiring crews to run routes is where the business side comes in. The goal is to become the best snowblowing company in the city. The machines are Dave's **10-machine roster** (`src/SnowSim.Core/Data/MachineRoster.cs`), in unlock order: Westinghouse WSnow18D → Toro 38475 → Ariens 920036 → Toro 39961 → Toro 38844 → Honda HSS1332ATD → Honda HSM1336i → Ariens Mammoth with 36" head → Trackless MT7 with blower → M-B Equipment MB4 airport blower. The two things that matter most, in order: (1) **snow movement**: how snow is cut, ingested, thrown, lands, piles, and slumps, with every machine and upgrade visibly changing throw distance, arc, bog-down depth, and walking speed into snow; (2) **photorealism** of the machines and the scene. Everything else exists to serve those two.

## Where the art comes from

- **Machines are built by Claude.** Each roster machine is modeled by script in headless Blender in Claude's own workspace (nothing for Dave to install), from Dave's photos and the published specs, with real branding. Machines share as many parts as possible (one single-stage builder, one two-stage builder, shared wheels/tracks/handles) to keep the work small. Output per machine: FBX + GLB + baked PBR textures + a Unity README, with the same named pivots as the grey-box blower (see Invariants). Model source scripts go in `art/machines/` (text, in git); baked outputs are imported by Dave into `unity/Assets/Art/Models/Machines/<roster id>/` and stay out of git.
- **Scenery is downloaded or bought, never modeled.** Quixel Megascans via Fab (Fab Standard License, usable in Unity) for rock, ice, snowy plants, pavement and curbs; Poly Haven and ambientCG (CC0) for HDRIs and asphalt/concrete/brick textures; one or two paid suburban neighborhood packs (Unity Asset Store or Fab) for houses and streets. See `docs/asset-recon/scenery.md`.
- **Snow is code.** Surface shader, cut edges, tracks, throw plume, falling snow: all hand-written, per the rules below.

## Where the work runs (read this first — it shapes everything)

Claude Code runs in a **cloud Linux container** attached to the GitHub repo. That container **does not have Unity**. So there are three places verification happens, and every phase is written around them:

| Tier | Where | What it proves | When |
|---|---|---|---|
| **T1 — Core tests** | Cloud container, `dotnet test` | All physics/economy math (pure C#, no Unity dependency) | After **every** STEP, before commit |
| **T2 — Unity CI** | GitHub Actions (GameCI, Unity 6 Linux) | The Unity project compiles; EditMode + PlayMode tests pass in batchmode | After every push; Claude blocks on the result at CI-GATE steps |
| **T3 — Local gate** | Your Windows machine, Unity Editor | Anything visual, feel, or performance; Editor tools that build prefabs/scenes | At each phase's FINAL ACCEPTANCE, and at marked **LOCAL STEP**s |

Consequences that are baked into the plan:

- **Two code homes.** `src/SnowSim.Core/` is a plain .NET class library (netstandard2.1, zero UnityEngine references) holding every formula: intake sweep, power budget, ballistics, deposition, slump, zone rasterization, payout, spec resolver. It compiles and tests in the container in seconds. The Unity project at `unity/` includes the same source files by reference (a UPM local package pointing at `src/SnowSim.Core`), so Unity and Burst compile the identical code. Nothing in Core may `using UnityEngine`; it uses its own tiny `float2/float3` structs or `System.Numerics` — P0 decides and pins it.
- **No visual authoring tools.** No Shader Graph, no VFX Graph — those are binary-ish JSON assets Claude cannot write reliably without the Editor. Shaders are **hand-written HLSL/ShaderLab** (URP). Particles are **`ParticleSystem` configured entirely from C#** or **`Graphics.RenderMeshIndirect`** instanced quads fed from a GraphicsBuffer. Both are text and testable for compile.
- **Scenes and prefabs are built by code.** One hand-made scene (`Boot.unity`, created by you once in P0) holds a single `Bootstrap` component. Everything else — test scenes, grey-box blower, environment kits, terrain, cameras, UI — is constructed at runtime or by Editor scripts. When a phase needs an Editor script run (import settings, prefab save, screenshot harness), it is marked **LOCAL STEP**: Claude writes the script and opens the PR; you pull, run it in the Editor, commit the result to the same branch.
- **Big binary assets never enter git.** `Assets/ThirdParty/` is gitignored except `*.license.txt` and a `manifest.json`; Claude-built machine exports under `Assets/Art/Models/Machines/` are gitignored except their READMEs. Fetch scripts run on your machine; CI only needs what compiles.
- **Every phase is one PR.** Claude works on the phase branch, one commit per STEP, pushes after each STEP, opens a draft PR at STEP 1, and marks it ready at the last STEP. You do the LOCAL STEPs and the FINAL ACCEPTANCE on that branch, then merge. `main` is always green.

## Working rules (apply to every phase)

Repo-wide. Claude Code must follow these in every phase:

- **One STEP = one commit = one push.** Never batch commits. Commit message starts with the phase and step, e.g. `P3-S4: intake power budget`.
- **T1 before every commit.** Run `scripts/core-test.sh` (dotnet build + test on `src/SnowSim.Core`). Red means the STEP is not done.
- **T2 at CI-GATE steps.** A STEP marked **[CI-GATE]** touches Unity-side code. After pushing it, run `scripts/ci-wait.sh` (wraps `gh run watch` + `gh run view --log-failed`) and do not start the next STEP until the Unity workflow is green. Fix-forward commits are allowed and are labeled `P3-S4-fix: ...`. Unmarked STEPs push without waiting.
- **The last STEP of every phase is always a CI-GATE.**
- **~150-line file cap.** If a C# file would exceed ~150 lines, split it into partial classes or separate modules.
- **View before editing.** Always read a file's current contents before modifying it.
- **Split large edits.** Several small, surgical edits over one sweeping rewrite.
- **No new packages beyond those named in the phase prompt.** If a phase seems to need one, stop and ask.
- **Snow sim is CPU-side, Burst-compiled, on NativeArrays.** Never move sim logic into shaders or compute. The GPU only renders what the CPU computed.
- **Formulas live in `src/SnowSim.Core`, never in MonoBehaviours.** Each is a static pure method with an xUnit test in the container. Unity-side code (jobs, MonoBehaviours) only calls them. If a Burst job needs the math, the Core method must be Burst-compatible (blittable args, no allocations, no exceptions).
- **Tuning data lives in `src/SnowSim.Core/Data/` as plain C# records, not in ScriptableObjects.** Machine specs (the roster), upgrade values, route and contract definitions, weather profiles, economy rates. Reason: the Inspector is not available from the cloud, and plain records are testable in T1 (the difficulty audit is an xUnit test). ScriptableObjects are used only where Unity needs asset references (prefabs, materials, audio clips), and those are generated by a `ScriptableObjectFactory` Editor script — a LOCAL STEP — never typed in by hand.
- **Units are SI.** Meters, kilograms, seconds, watts, radians internally. Convert to inches/hp/mph only in UI.
- **Never hand-edit `.unity`, `.prefab`, `.asset`, `.mat`, or `.meta` YAML.** Write an Editor script and mark a LOCAL STEP.
- **Never touch `Assets/ThirdParty/`.** Imported assets live there untouched with their license files. Wrappers and material overrides live in `Assets/Art/`.
- **Anything you cannot verify from the container is a LOCAL STEP, said out loud.** In the PR description, keep a checklist headed "LOCAL STEPS for Dave" listing each one with the exact menu item or script to run and what to commit afterward.


---

## Invariants

- Units: SI internally. Snow sim is CPU/Burst on NativeArrays. GPU renders only. Formulas live in src/SnowSim.Core.

### P0: scaffold
- **Core package:** `src/SnowSim.Core` is the UPM package `com.harris.snowsim.core`
  (`unity/Packages/manifest.json` → `file:../../src/SnowSim.Core`). Assembly `SnowSim.Core`:
  netstandard2.1, C# 9, nullable (`csc.rsp` for Unity), unsafe allowed, `noEngineReferences: true`.
  `Editor/CoreImportGuard.cs` (menu *SnowSim/Validate Core Package*) errors on any Unity reference.
  dotnet output goes to `src/.build/` (`src/Directory.Build.props`); never `bin/`/`obj/` inside the package.
- **Core math types:** `SnowSim.Core.Maths.Float2` / `Float3`: blittable sequential structs
  (`x,y[,z]`, `+ - *`, `Dot`, `Length`, `LengthSq`, `Lerp`). No `System.Numerics`. Convert to/from
  `Unity.Mathematics.float3` at the Unity boundary.
- **Core data:** `SnowSim.Core.Data.BlowerGeometry` (blittable readonly struct, meters);
  `BlowerGeometry.WSnow18D` is the starter and the grey-box default = housing 0.457 W × 0.254 H ×
  0.30 D (18 in × 10 in), wheels 0.152 dia (6 in), handlebar 0.95 high / 0.60 behind housing, chute
  0.12 dia × 0.30 long. `SingleStage22` (September plan) is kept only for compatibility.
- **Machine roster:** `SnowSim.Core.Data.MachineRoster.All` = 10 `MachineRosterEntry` records in
  unlock order (Tier 1–10), each with a kebab-case `Id` (also the model folder name), make, model,
  `MachineClass`, `MachineDrive`, clearing width, intake height and throw distance in SI (null where
  the maker doesn't publish it), and engine text. `MachineRoster.Starter` = Westinghouse WSnow18D.
  Change the ladder here, nowhere else.
- **Assemblies (asmdef names):** `SnowSim.Snow`, `SnowSim.Machine`, `SnowSim.Throw`, `SnowSim.Zones`,
  `SnowSim.Weather`, `SnowSim.Economy`, `SnowSim.Levels`, `SnowSim.UI`, `SnowSim.CoreRuntime`
  (folder `Scripts/Core`; *not* `SnowSim.Core`, which is the package), `SnowSim.Editor` (Editor-only),
  `SnowSim.Tests.EditMode`, `SnowSim.Tests.PlayMode`. Every one references `SnowSim.Core`.
  `SnowSim.CoreRuntime` also references `Unity.InputSystem`.
- **Unity packages (only these added):** burst, collections, mathematics, inputsystem,
  cinemachine, test-framework, render-pipelines.universal, plus the Core local package. Editor
  is 6000.6.12f1, which bundles several of these (cinemachine/collections show as 6.6.0, builtin).
  URP is added unpinned by `BatchSteps.AddUrpPackage` so it takes the Editor's version. ugui and
  the two IDE packages stay from the template; every other template package was removed.
  Editor-only tooling: `com.coplaydev.unity-mcp` (MCP for Unity, git URL `#main`), so Claude can
  drive the open Editor (menus, tests, console) through MCP instead of Dave's screen.
- **URP:** `Assets/_Project/Settings/SnowSim_URP.asset` (+ `SnowSim_URP_Renderer.asset`) is the
  default pipeline and is set on every quality level by *SnowSim/Apply URP Settings*
  (`Scripts/Editor/Urp`, asmdef `SnowSim.Editor.Urp`, compiled only when URP is installed via the
  `SNOWSIM_URP` version define).
- **AppMode:** `SnowSim.Core.App.AppMode { Game = 0, SnowTest = 1, ControllerTest = 2 }`.
  `AppModeParser.Parse(args)` reads the last `-mode=X` (case-insensitive name). `Bootstrap.Mode` is
  resolved once per process; F9 (dev builds/Editor, Input System) cycles modes and reloads Boot.
- **Boot:** `Assets/_Project/Scenes/Boot.unity` is build scene 0 and has one GameObject `Bootstrap`
  with the `SnowSim.CoreRuntime.Bootstrap` component. Bootstrap builds everything under a
  `SceneContent` root: `Sun` (directional light) and `Ground` (40 × 40 m plane).
- **Layers:** `Environment` = layer 8 (`SceneLayers.Environment`; named in TagManager by
  *SnowSim/Apply Project Settings*).
- **Grey-box blower:** `SnowSim.Machine.GreyBoxBlowerFactory.Create()`. Root `GreyBoxBlower` on the ground
  at the housing rear-center, +Z forward, +Y up. Child transforms: `AugerPivot` (spins about X),
  `ChutePivot` (yaw about Y, top of housing), `DeflectorPivot` (pitch about X, top of chute),
  `ChuteExit` (snow leaves along its +Z), `WheelL` (−X), `WheelR` (+X), plus `Handlebar`. Visual
  primitives have no colliders.
- **Perf scale:** CI sets `SNOWSIM_PERF_SCALE=4` (env) and passes `-snowsimPerfScale 4` (Unity arg,
  since GameCI may not forward env into its container). Perf tests multiply their ceilings by it:
  read the env var, fall back to the arg, default 1.
- **Editor LOCAL STEP menus:** *SnowSim/Apply Project Settings* (Input System (New), Linear,
  Environment layer), *SnowSim/Apply Build Settings* (creates/wires Boot.unity, scene 0),
  *SnowSim/Apply URP Settings*. Command-line versions: `SnowSim.Editor.BatchSteps`
  (`AddUrpPackage`, `P0Setup`) and `SnowSim.Editor.Urp.UrpSettingsApplier.Apply`.

### C1: core simulation (pure C#, `src/SnowSim.Core`; design notes in `docs/design/core-sim.md`)
- **Snow grid** (`Snow/SnowGrid`): cells 0.10 m, index `y*Width+x`, x→+X, y→+Z. Conserved quantity
  is `Swe` (kg/m²); `Depth` (m) carries density. Per-cell `Ground`, `Solid`, `Surface`
  (`World.SurfaceType`), `Feature` (`World.FeatureKind`), `Lot`. Cleared = depth ≤ 1.5 cm
  (`ClearDepth`), bare ≤ 4 mm, packed ≥ 400 kg/m³.
- **Kernels are two-pass gathers** (`SlumpKernel`, `DriftKernel`): pass 1 per-cell outflow/scale,
  pass 2 per-cell net change. Each cell writes only itself → maps 1:1 to two `IJobParallelFor`s; the
  `SnowGrid.Step*` loops are the reference. Kernels take `ReadOnlySpan`/`Span` + index (wrap
  NativeArrays with `AsReadOnlySpan()`/`AsSpan()`). Mass is conserved except open grid edges and
  melt.
- **Formulas** (`SnowFormulas`): new-snow density Hedstrom–Pomeroy + CROCUS wind term; Anderson
  settlement; degree-day melt; pressure compaction; repose 30–65°; drift threshold/flux (cubic).
- **Machines** (`Data/MachineCatalog`): one `MachineSpec` per `MachineRoster` entry, same ids and
  order (a test enforces it). Class/drive enums are the roster's (`Data.MachineClass`,
  `Data.MachineDrive`). `ExitSpeed` is calibrated so `ThrowModel.NominalRange` (150 kg/m³, −6 °C,
  45°) = 72–88% of the published max throw. `SpecResolver.Resolve(spec, upgrades, hoursSinceService)`
  → blittable `MachineStats` for Burst. Starter = `MachineCatalog.Starter` (WSnow18D, electric).
- **Machine tick order** (`Sim/MachineTick.Run`): chute/deflector slew → drive (traction, slip,
  deep-bank block) → intake sweep (housing footprint, collapse height 1.6× intake) → engine step
  (governed rpm from fresh intake; housing backlog drains at power-limited rate; choked housing +
  pushing → stall) → throw (drag ballistics + wind) → Gaussian landing splat → wheel/boot packing.
  Unity must keep this order.
- **Throw aim** (`Sim/ThrowPlanner`): `Predict` = landing preview; `BestAim` = aim assist (scores
  the spray footprint by job zone). Bot operator (`Sim/BotOperator`) is the reference AI.
- **World** (`World/*`): `CityGenerator.Generate(seed)` is deterministic (PCG32 `Maths.Rng`).
  District-local meters, streets run along X at y = 0. Job zones come from
  `ZoneMap.Classify(feature, ownLot, package)`; public sidewalk/apron segments carry the adjacent
  lot's id. `PlowPass.Apply` leaves the windrow across aprons.
- **Career** (`Career/*`, `Gameplay/*`): `NewGame.Create(seed)`; settle player jobs with
  `Settlement.SettleJob` from a `JobMeasure.From(grid, zones, lotId, tally)`; crew jobs from
  `CrewSim.Resolve`; `Settlement.CloseStorm` advances the calendar and tiers. Tuning lives in the
  catalog/table classes; the five-season `EconomyAuditTests` is the difficulty gate — rerun it
  after any economy change.

### U1: snow on screen (`Scripts/Snow`, `Scripts/Levels`, `Shaders/`)
- **Kernels:** every per-cell step is a public static Burst-compatible Core kernel —
  `SnowfallKernel` (`Prepare` once, `Apply` per cell), `SettleKernel`, `CommitKernel`,
  `SlumpKernel` (pass 0 `TanRepose` into a scratch array, then `OutflowScale`/`Apply` read it),
  `DriftKernel`. `SnowCell.Add/Remove/Density` is the one copy of AddSnow/RemoveSnow's math.
  `KernelBitIdentityTests` pins Core to a frozen copy of the C1 loops (bit-identical); jobs vs
  Core is ≤ 1e-5 × max(1, |v|) per cell (Burst's double math), never tightened.
- **Clocks:** `Data/TimeScale.GameSecondsPerRealSecond = 10`; `Sim/GameClock` (real dt → game dt,
  pause, fast-forward, hitch clamp 0.1 s, debug ladder). `Sim/StormSchedule.Advance(gameDt)` →
  `StormFrame` (what runs this frame) on a `Data/StormCadence`: `Realtime` = snowfall every 5
  game-s, drift every 10 (≤ 300 s sub-steps), settle/melt every 60, slump 1 pass every frame;
  `EveryStep` = StormRunner's coarse steps. `StormRunner.Run(grid, frame)` is the reference order.
- **Grid in Unity: pinned, no fallback.** `PinnedGrid` pins Swe/Depth/Ground/Solid/Surface with
  `GCHandle` and wraps them as `Allocator.None` NativeArrays with one AtomicSafetyHandle each
  (collections checks on); Dispose releases handles, frees scratch, never disposes a view, unpins
  last. Jobs (`SnowJobs.*.cs`) call only Core kernels; `SnowSteps.Schedule*` chains them.
- **Frame order (`SnowWorld`, one per scene):** Update = complete jobs → `OnMainThreadTick`
  (realDt, gameDt) → plow passes due → schedule the frame's jobs. LateUpdate
  (`SnowSurfaceTexture`) completes them and packs the texture. Main-thread Core on the grid goes
  through `AssertNoJobsRunning()` / `MainThreadGrid` (throws in Editor/dev builds).
- **Height texture:** RGBAHalf W × H, texel (x, y) = cell (x, y): R ground m, G depth m,
  B density/1000, A reserved (zones, U4); bilinear, clamp. Globals `_SnowSim_Height`,
  `_SnowSim_GridOrigin` (x, 0, z, 0), `_SnowSim_CellSize`, `_SnowSim_GridSize` (W, H, 1/W, 1/H).
- **Surface:** `SnowSurfaceMesh` 64 × 64-cell chunks, 16-bit, layer Environment, one vertex per
  cell **on the cell centre** (outer ring at the grid edge; uv0 = cell, colour = bare
  SurfaceType). `SnowSim/SnowSurface` passes: ForwardLit, ShadowCaster, DepthOnly,
  DepthNormals; cut edges (> 5 cm step) are never smoothed. `SnowSim/SnowFlake` = falling snow.
  Every shader in `Assets/_Project/Shaders` must be in Always Included Shaders
  (*SnowSim/Apply Project Settings*; a test enforces it).
- **Modes:** `Bootstrap.Register(AppMode, Action<Transform>)`; Levels registers at
  BeforeSceneLoad; no builder → Sun + Ground. SnowTest = `SnowTestScene` (20 × 20 m yard, car,
  curb, slope, looping windy storm, pole light). Keys: P pile, [ ] clock speed, O overlay,
  N night, F9 mode. `PerfScale` (Tests/PlayMode) reads env → arg → 1.

---

## Repo layout

```
CLAUDE.md                     this file — read first every session
.github/workflows/unity-ci.yml  CI: core (dotnet) → unity-tests (GameCI) → unity-build-smoke (PRs)
scripts/
  core-test.sh                T1: dotnet build + test of src/
  ci-wait.sh                  T2: wait on the latest Actions run for this branch
  unity-version.sh            CI helper: reads m_EditorVersion from ProjectVersion.txt
  fetch-thirdparty.sh         downloads unity/Assets/ThirdParty/manifest.json entries (owner's machine only)
src/
  SnowSim.Core/               netstandard2.1 class library, zero UnityEngine refs; also a local UPM
                              package (com.harris.snowsim.core) consumed by unity/
    Math/Float3.cs            blittable float2/float3 (no System.Numerics)
    Data/                     tuning data as plain C# records (BlowerGeometry, MachineRoster, ...)
  SnowSim.Core.Tests/         net8.0 xUnit tests for Core (T1)
unity/                        Unity 6 LTS URP project (ProjectSettings/ and Boot.unity are Editor-authored)
  Packages/manifest.json
  Assets/
    _Project/
      Scripts/{Snow,Machine,Throw,Zones,Weather,Economy,Levels,UI}/   one asmdef each: SnowSim.<Folder>
      Scripts/Core/           SnowSim.CoreRuntime (Unity-side; "SnowSim.Core" is the pure package)
      Scripts/Editor/         SnowSim.Editor (Editor-only tools, appliers, guards)
      Tests/EditMode/         SnowSim.Tests.EditMode
      Tests/PlayMode/         SnowSim.Tests.PlayMode
      Shaders/                hand-written HLSL/ShaderLab (URP)
      Scenes/Boot.unity       the only hand-made scene; holds the Bootstrap component
    Art/{Materials,Models}/   wrappers, material overrides; Models/Machines/<roster id>/ = Claude-built machines
    ThirdParty/               gitignored except manifest.json and *.license.txt — never edit
art/machines/                 Blender build scripts for the roster machines (added as each machine is built)
docs/asset-recon/             machine roster status, scenery shopping list, license/attribution register
```

---

## How to verify

- **T1 — Core tests (every STEP, before commit):** `scripts/core-test.sh`
  Runs `dotnet build` then `dotnet test --logger "console;verbosity=minimal"` over `src/`. Non-zero exit = STEP not done.
- **T2 — Unity CI wait (every [CI-GATE] STEP, after push):** `scripts/ci-wait.sh`
  Finds the latest workflow run for the current branch (`gh run list`), blocks on `gh run watch --exit-status`, and on failure prints `gh run view --log-failed`. If `gh` is not installed in the cloud container, check the same run through the GitHub MCP Actions tools (list runs for the branch → get run → failed job logs). Do not start the next STEP until the run is green.
- **T3 — LOCAL STEP:** anything that needs the Unity Editor or a human eye (running an Editor menu item, saving a scene/prefab/settings asset, visual/feel/perf checks, downloading third-party assets). Claude writes the script, lists it in the PR under **"LOCAL STEPS for Dave"** with the exact menu item or command and what to commit afterward, and continues with what can be done without it. Dave runs it in the Editor on the phase branch and commits the result there.
- **T3 through MCP for Unity:** with the Editor open on Dave's machine, Claude (Claude Code CLI or the Claude app via the desktop bridge) can run menu items, run EditMode/PlayMode tests and read the Console through the `unityMCP` server. Prefer this for LOCAL STEPs with no visual check.
- **T3 from the command line (Claude Code on Dave's machine):** Dave's local Claude Code can run Unity, so a LOCAL STEP that has no visual check should also get a batch entry point (a static method in `SnowSim.Editor.BatchSteps`, or the menu method itself) that local Claude Code runs with the Editor closed:
  `"<Unity 6000.6.12f1>/Editor/Unity.exe" -batchmode -quit -projectPath unity -executeMethod <Class.Method> -logFile -`
  Tests: same without `-quit` and `-executeMethod`, plus `-runTests -testPlatform EditMode|PlayMode -testResults <file>.xml`. A package change needs a separate launch before code that uses it compiles. Visual, feel and performance checks stay with Dave.
