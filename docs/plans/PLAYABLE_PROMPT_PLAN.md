# PLAYABLE_PROMPT_PLAN.md — From a tested core to a playable first storm

**Project:** SnowblowerSim (repo `DavidHB45/SnowblowerSim`: pure C# core in `src/SnowSim.Core`, Unity 6 URP project in `unity/`)
**Goal:** the first playable version. A storm hits, you walk the corded Westinghouse to your three neighbors' driveways, clear them while snow keeps falling and the plow leaves its ridge, then get graded and paid. Snow is cut, thrown, lands, piles and slumps on screen. The real machine models replace the grey box along the way.

**Phases:** U0, U1, U2, M1, U3, U4
**Version 1.2 (Dec 7, 2026):** U0's risks folded in (R1–R11). The machine exports now follow the grey-box contract (the other chat renamed the parts), so M1 validates and wires the models instead of mapping names. Dave: the old numbered model set comes out of git; every machine has stock work lights and the $60 LED accessory becomes upgraded lights.
**Version 1.1 (Dec 7, 2026):** Dave's answers to the open questions are locked in. 10× game clock confirmed; chute on Q/E confirmed; cord cuts happen only on the Hard setting; the starter route is one street with all three neighbors (built to grow into bigger routes); night lighting (streetlights, porch lights, the blower's own lights) is in U4.
**Version 1.0 (Dec 7, 2026).** Written from the C1 core (113 tests green), the P0 Unity scaffold and the machine models being built in a separate chat (Project doc `machine-assets.md`).

> Contract: feed these phases in order, and don't start the next one until the current one passes FINAL ACCEPTANCE. Every prompt references `CLAUDE.md` (it loads on its own), this file, `docs/design/core-sim.md` and `docs/plans/U0_RECON.md` (made in U0). Phase labels are **U** (Unity) and **M** (machine models), so they never collide with P0 or C1.
>
> Each phase prompt is one long block to paste into Claude Code. It has numbered STEPs, a commit after each STEP and a FINAL ACCEPTANCE gate at the end. Never batch commits, and never write monolithic files. CLAUDE.md's working rules (T1 before every commit, T2 at every [CI-GATE], ~150-line files, LOCAL STEPs said out loud, no hand-edited `.unity/.prefab/.asset/.mat/.meta`) apply to every STEP here.
>
> **After this plan:** S1 (scenery dressing), U5 (career loop) and U6 (scale-up) get their own plan once U4 is played. See Deferred.

---

## Locked decisions

Proposed by Claude on Dec 7, 2026 from the code as it stands; the clock, controls, cord, route and lighting points confirmed by Dave the same evening. Change any of them in this file before the phase that uses it.

- **One copy of the snow.** Unity keeps the Core `SnowGrid` (managed arrays) as the only truth. Its arrays are pinned once (`GCHandle`) and wrapped as `NativeArray`s with no copy (`NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray`, with an `AtomicSafetyHandle` in Editor and dev builds). Burst jobs run the per-cell kernels on those views. Main-thread Core calls (`MachineTick`, `PlowPass`, `ThrowPlanner`, `JobMeasure`) only run while no job is scheduled. The safety system can't see those managed-array writes (R2), so a missed `CompleteJobs()` would be a silent data race: `SnowWorld` asserts its last `JobHandle` is completed before raising `OnMainThreadTick` and before any other Core call on the grid. The views are `Allocator.None`: release the safety handle, never `Dispose()` a view, and unpin last. Scratch buffers are Unity's own `NativeArray`s. If U1-S2 shows the pinned views can't pass CI, the fallback is a span-based `SnowGridView` in Core (U1-S2 says which was used).
- **Every per-cell step is a Core kernel.** Slump and drift are kernels already. Snowfall, settle/melt and the commit pass move out of `SnowGrid.Step*` into public static Burst-compatible kernels (U1-S1) that both `SnowGrid` and the jobs call. `AddSnow` / `RemoveSnow`'s math becomes static helpers that the instance methods call too: one copy, never a duplicate (R1). "Bit-identical" holds within Core (old vs new T1 results). Burst jobs vs Core meet ≤ 1e-5 per cell, because `M` uses double `System.Math`; no phase tightens that.
- **Slump is cheap enough to run every frame (R3).** Slump calls `Tan` in double five times per cell. Once per slump step, `TanRepose` is computed per cell into a scratch array and the kernel reads it: the same values, so Core stays bit-identical. The starter route grid is ~0.25–0.29 M cells (≈ 660 × 450), 7× U1's perf grid, so U4 adds a perf test at route size.
- **Bootstrap never references Levels (R4).** `SnowSim.Levels` references `SnowSim.CoreRuntime`, not the other way round. Each mode's builder registers itself from Levels with `[RuntimeInitializeOnLoadMethod]` → `Bootstrap.Register(AppMode, Action<Transform>)`, and Bootstrap calls whichever is registered (light and ground when none is).
- **Frame order (one place, `SnowWorld`).** Each Update: complete last frame's snow jobs → machine sub-steps on the main thread (fixed 20 ms `dt`, accumulator) running Core's tick → plow passes due → landing queue applied (U3) → schedule this frame's snow jobs (slump every frame; snowfall, settle/melt and drift on the storm cadence) → height texture packed by a job and uploaded in LateUpdate after completion. `MachineTick`'s internal order is never changed in Unity.
- **Two clocks.** Machine physics runs in real seconds. The storm and the job clock run on a **game clock** compressed by `TimeScale.GameSecondsPerRealSecond` (Core data, **10**, confirmed by Dave: 6 real minutes = 1 storm hour). Deadlines, plow times, snowfall and `finishedH` all read the game clock. `GameClock` is pure Core with tests.
- **Motion is kinematic, from Core.** No Rigidbody. Core decides ground speed, slip and blocking; U2-S1 adds blocking by `Solid` cells and the grid edge inside the Core tick (tests and the economy audit rerun). Unity places the machine from `MachinePose` with height and tilt from the grid's `Ground`.
- **One surface mesh shows ground and snow.** Chunked grid meshes (64 × 64 cells each, one vertex per cell corner, 16-bit indices) displaced in a hand-written URP shader by an RGBAHalf texture: R ground height, G snow depth, B density / 1000, A zone class (U4). Bare cells show a flat colour per `SurfaceType` until S1 brings real materials. Shader passes: ForwardLit, ShadowCaster, DepthOnly, DepthNormals.
- **Snow you see in the air is decoration that lands on time.** The plume is a `ParticleSystem` built in C#. Each throw's mass goes into a Core landing queue and reaches the grid at its ballistic flight time, so piles appear as the plume lands. Particle drag is fitted per throw so the visual range matches Core's `Ballistics` within 10%.
- **Landing preview and zone overlay are drawn by the snow shader** (shader globals), not decals: no renderer-asset change.
- **UI is uGUI built in code** with the built-in `LegacyRuntime.ttf` font: no TextMeshPro import, no UXML/PanelSettings assets. It gets restyled later.
- **Input is built in code.** An `InputActionMap` is constructed in C#. The mapping from axes to `OperatorInput` is pure Core (`OperatorControls`), so it's tested in T1.
- **Default controls (confirmed by Dave: chute on Q/E, camera on the mouse):**

  | Action | Keyboard + mouse | Gamepad |
  |---|---|---|
  | Push / pull (drive speed) | W / S | Left stick Y |
  | Turn | A / D | Left stick X |
  | Auger bail (held, like the real bail) | Space (hold) | Right trigger |
  | Chute left / right | Q / E | LB / RB |
  | Deflector up / down | R / F | D-pad up / down |
  | Start / stop engine, plug in cord | X | A |
  | Camera orbit | Right mouse drag | Right stick |
  | Zone overlay | Tab (hold) | View |
  | Finish job | Enter | Menu |

- **Machine models follow the grey-box contract (the other chat's Dec 7 conform pass).** Each machine sits in `unity/Assets/Art/Models/Machines/<roster id>/`: `<id>.fbx` (import with **Bake Axis Conversion on**), `T_<id>_BaseColor/Normal/MetallicSmoothness/AO.png`, `M_<id>.mat` (URP Lit) and `M_<id>_Lens.mat` (emissive, on machines whose model has light lenses). The root is on the ground at the housing's rear-center, +Z forward, +Y up, 1 unit = 1 m, and every pivot imports with identity rotation. Pivots use the grey-box names: `AugerPivot`, `ChutePivot` > `DeflectorPivot` > `ChuteExit`, `Handlebar`, `WheelL`/`WheelR`, plus `ImpellerPivot` (Z), `BailL`/`BailR`, `Body`, `TrackL`/`TrackR` (Hondas), `WheelFL/FR/RL/RR` (Mammoth) and `RearPivot` > `WheelRL/RR` (MT7). The MB4 isn't built. M1 validates, registers and wires the models; it doesn't rename anything. That folder is gitignored, so CI always gets the grey box. The old numbered set in `unity/Assets/Art/Machines/` (tracked in git, R5) comes out in U1-S0 and is gitignored (Dave, Dec 7).
- **The starter route is one street (Dave).** The three starter clients' lots and the street between them are rasterized into one window (`Rasterizer.RouteWindow`), and you walk between driveways. Each job keeps its own zones and landing tally. The active job is the lot the machine is on, or the nearest lot. Today `MachineRig.Tally` is one readonly instance and `Jobs.For` creates every job at storm start with no arrival time (R8). So U3's `LandingQueue.ApplyDue(grid, now, tally)` owns the splat with whichever tally it's given, and U4's `JobSession` computes arrival from the pre-run and fills what `SettleJob` needs: `MinutesLate`, `DamageHits` (from StoneLandings), and broken shear pins copied back to the `OwnedMachine`. This is the shape later routes grow from: `RouteWindow` and `JobSession` take any number of lots, so a cul-de-sac or an HOA (U6) is more lots in the same window, not a new system.
- **Difficulty setting.** `Data/Difficulty` (Normal, Hard), chosen at New game and stored on the Company. It's the home for "harder" rules; the first one is cord cuts.
- **The corded starter has a real cord (100 ft / 30.5 m, Core data).** You plug into the client's outlet at the garage front (derived from the lot's Garage feature; there's no lot field, R10). The cord is a straight line from the outlet to the handle, drawn with sag, and a taut cord stops the machine (every difficulty). Core has no "electric" yet: `MachineSpec` gains a power source (Gas, Corded), with the WSnow18D Corded. A corded motor keeps the engine model (it bogs and can stall), but needs no fuel and restarts instantly. The taut-cord stop is a tether constraint in Core's motion blocking (U2 builds the hook, U4 fills it), never Unity code. **On Hard only** (Dave): driving the housing across the cord with the auger engaged cuts it, the motor stops, and the repair costs money and time. On Normal the cord is never cut. Electric machines only.
- **Storms can be at night (Dave: lights now, in U4).** The sun and sky follow the storm's clock (night, dawn, overcast day, dusk), with snowfall dimming the light. Streetlights stand along the street at even spacing, porch lights come on at client houses, and **every machine has stock work lights** (Dave, Dec 7; R6). Core's `Accessory.LedLight` ($60) becomes **Upgraded lights**: brighter and reaching further. `MachineStats.HasLight` becomes a light level (Stock, Upgraded) that `SpecResolver` turns into range and intensity, and the economy audit is rerun. The lights sit on a `LightsPivot` node when an export has one, else at an offset in Core art data (default: top-front of the housing, aimed 10° down; the grey box uses the default). The Toro 38475's model has no lens yet. They're URP additional lights, so the snow shader and falling snow pick them up with no new shader work. The light budget is capped (nearest N streetlights cast shadows, the rest don't). **Night is the normal case (R7):** about 93% of storms run mostly in the dark, so the snow shader's additional-light path is the main look. U1's and U2's test yards get a night toggle with one point light from the start.
- **No new packages in this plan.** Burst, Collections, Mathematics, Input System, Cinemachine, URP, uGUI and the test framework are already in `manifest.json`.

## Code facts (gathered Dec 7, 2026, from `main` after C1 and P0; U0 confirms or corrects each in `docs/plans/U0_RECON.md`)

- **Snow grid:** `SnowSim.Core.Snow.SnowGrid` has managed `float[] Swe, Depth, Ground`, `byte[] Solid, Surface, Feature` and `ushort[] Lot`, plus internal `ScratchA–D`. Methods: `AddSnow`, `RemoveSnow`, `Compact`, `WorldToCell`, `CellCenter`. Steps: `StepSnowfall(precipRate, airTempC, windSpeed, dt)`, `StepSettleAndMelt(airTempC, dt)`, `StepSlump(snowTempC, passes)` (via `SlumpKernel.OutflowScale` / `Apply`), `StepDrift(wind, snowTempC, dt)` (via `DriftKernel.Outflow` / `Apply`), then a private `Commit`. Snowfall, settle/melt and commit are inline loops today.
- **Storm:** `Sim/StormRunner.Advance(dtHours)` = snowfall → settle/melt → drift in ≤ 300 s sub-steps → slump ×2 → plow passes due (`PlowPass.Apply`). It runs on storm hours (`Storm.TempAt`, `WindAt`, `PrecipRate`, `PlowTimes`).
- **Machine:** `Sim/MachineTick.Run(SnowGrid, MachineRig, in OperatorInput, in Conditions, dt)` = chute/deflector slew → drive → intake sweep → hazards → engine step → `ThrowSnow` (private: `Ballistics.Simulate` then `Deposition.Splat` at once) → pack underfoot. `MachineRig` holds Spec, Stats, State, Pose, Rng, `LandingTally`, Hazards, StoneLandings and counters. `OperatorInput { DriveSpeed, TurnRate, IntakeEngaged, ChuteYawTarget, DeflectorTarget }`. `Conditions { AirTempC, Wind }`. `MachinePose { Position, Heading, ChuteYaw, Deflector }` with `Forward`, `Right`, `ToWorld`, `ThrowDirection`, `Advance`.
- **Aim and AI:** `ThrowPlanner.Predict`, `CellScore`, `Score`, `BestAim(g, zones, rig, density, wx, …)`; `BotOperator.ClearRect(g, zones, rig, area, dt, …)`.
- **Job and career:** `JobMeasure.From(g, zones, lotId, tally)`, `Settlement.SettleJob(co, job, m, finishedH, machine, …)`, `MissJob`, `CloseStorm(co, storm, crewHours, report, ref rng)`, `NewGame.Create(seed)` (cash $400). `Rasterizer.Rasterize(district, window)`, `Rasterizer.JobWindow(district, lot, sideMargin)`. `ZoneMap.Build(g, lotId, ServicePackage)` → `byte[]` zones.
- **Unity:** `Boot.unity` → `SnowSim.CoreRuntime.Bootstrap` (`Mode` from `-mode=`, F9 cycles) builds `SceneContent` with `Sun` and a 40 m `Ground` plane for every mode. `GreyBoxBlowerFactory.Create(BlowerGeometry)` gives pivots `AugerPivot`, `ChutePivot`, `DeflectorPivot`, `ChuteExit`, `WheelL`, `WheelR`, `Handlebar`; its comment still says "until P11", which is the old plan. Tests: EditMode `GreyBoxBlowerFactoryTests`, PlayMode `BootstrapTests`. Asmdefs per folder under `Scripts/`.
- **CI:** `.github/workflows/unity-ci.yml`: `core` (dotnet) → `unity-tests` (GameCI test runner, `testMode: all`, `-snowsimPerfScale 4`) → `unity-build-smoke` (PRs, StandaloneLinux64). Packages: burst 2.0.0, collections 6.6.0, mathematics 1.4.0, inputsystem 1.20.1, cinemachine 6.6.0, URP 17.6.0, test-framework 1.8.0, ugui 2.6.0, MCP for Unity.
- **From U0 (R1–R11):** `M` wraps double `System.Math`; `SlumpKernel` calls `Tan` five times per cell (lines 65, 73). `MachineRig.Tally` is a single readonly instance (MachineRig.cs:48). `Jobs.For` creates all of a storm's jobs at its start from the forecast total. `MachineDynamics.ClearClog` exists (6 s, 3 s with the clean-out tool); shear-pin replacement is `ShearPinMinutes = 6` (game minutes), with no pin inventory, and the starter can't break pins. `Accessory.LedLight` ($60, Upgrades.cs:19, 87) → `MachineStats.HasLight` (MachineStats.cs:47, 100). Nothing marks a machine electric; the WSnow18D runs the gas engine model. No lot field for the outlet (derive from the Garage feature). CI's runner uses xvfb (no `-nographics` found), unconfirmed until U1-S2's first log; `Shader.Find` in a player build needs the shader in Always Included Shaders (ProjectSettings, so a LOCAL STEP), which the build-smoke job won't catch. The old numbered model set at `unity/Assets/Art/Machines/` is tracked in git (~110 MB, no LFS).
- **Unity MCP:** the Claude desktop app reaches the open Editor as `unityMCP` (run tests, menu items, console, scene queries, screenshots). LOCAL STEPs with no visual judgment go through it, or through local Claude Code in batchmode via a `BatchSteps` entry.

## Verification map

| Phase | T1 (container) | T2 (Unity CI) | T3 (Dave / unityMCP) |
|---|---|---|---|
| U0 | unchanged | unchanged | — |
| U1 | new kernels bit-identical; clock; storm schedule | jobs = Core reference; mass conserved; shader compiles; perf ceiling | snow falls, settles, slumps, drifts; frame rate |
| U2 | blocking; controls mapping; economy audit | scripted drive clears a lane; stops at a solid | feel: lane cutting, lugging, stalls |
| M1 | art catalog complete and sane | grey-box fallback; validator and builder skip missing models | machine-check report; real machines drive and animate; materials by day and night |
| U3 | throw split identical; landing queue; plume fit | landing within one cell of Predict; mass ≤ 0.1% drift | plume look; piles; wind; wet vs powder |
| U4 | route window; job session; difficulty; cord; light schedule | Game-mode smoke to the storm report; light budget | the first storm, played, at night and by day |

## Prerequisites

- P0 and C1 merged (done Dec 7). The Unity Editor 6000.6.12f1 installed on Dave's machine, with MCP for Unity's session startable.
- **Before M1:** the conformed machine folders are in `unity/Assets/Art/Models/Machines/<roster id>/` on Dave's machine. Nine are there as of Dec 7; the MB4 isn't built. Each new or re-polished machine from the other chat replaces its folder.

## Target layout (additions)

```
src/SnowSim.Core/
  Snow/            SnowfallKernel.cs, SettleKernel.cs, CommitKernel.cs
  Sim/             GameClock.cs, StormSchedule.cs, MachineMotion.cs, OperatorControls.cs, ThrowEvent.cs,
                   LandingQueue.cs, PlumeFit.cs, JobSession.cs (+ partials)
  Gameplay/        CordModel.cs
  Data/            TimeScale.cs, Difficulty.cs, CordSpec.cs, LightingSpec.cs, MachineArtCatalog.cs
  World/           SkyModel.cs (sun, sky and exposure from storm hour, cloud and snowfall), StreetLights.cs
unity/Assets/_Project/
  Scripts/Snow/    PinnedGrid.cs, SnowJobs*.cs, SnowWorld.cs, SnowSurfaceTexture.cs, SnowSurfaceMesh.cs, Snowfall.cs
  Scripts/Machine/ MachineDriver.cs, MachineVisual*.cs, MachineVisualFactory.cs, OperatorFigure.cs, CordView.cs
  Scripts/Throw/   ThrowPlume.cs, LandingPreview.cs
  Scripts/Zones/   ZoneOverlay.cs
  Scripts/Levels/  SnowTestScene.cs, ControllerTestScene.cs, GameFlow*.cs, RouteScene.cs, SolidsBuilder.cs,
                   SkyLighting.cs, StreetLighting.cs
  Scripts/Machine/ MachineLights.cs
  Scripts/UI/      UiFactory.cs, DebugHud.cs, JobHud.cs, GradeScreen.cs, StormReportScreen.cs
  Scripts/Core/    ControlMap.cs, CameraRig.cs (Bootstrap branches by mode)
  Scripts/Editor/  MachineModelValidator.cs, MachinePrefabBuilder.cs
  Shaders/         SnowSurface.shader (+ .hlsl includes), SnowParticle.shader
  Tests/EditMode/  SnowJobsTests, SnowTextureTests, ShaderCompileTests, MachineVisualTests
  Tests/PlayMode/  SnowPerfTests, DriveTests, ThrowLandingTests, GameFlowSmokeTests
unity/Assets/Art/Models/Machines/   (gitignored) <roster id>/ exports + prefab; Resources/MachineArtRegistry.asset
docs/plans/U0_RECON.md, docs/plans/handoff/, docs/art/machine-check.md
```

## Context discipline (every phase)

> From Dave's plan template (Nov 2026), adapted to this repo.

- **Read only what the phase needs.** Each prompt names the files and sections to read. CLAUDE.md loads on its own; don't re-read it. Don't open other plans or docs unless the phase names them.
- **Search, don't sweep.** Find code with Grep / Glob on the names the step gives, then read the matching range. Don't list or read whole directories to "get oriented". Hand broad exploration to one Explore subagent and keep only its conclusion.
- **T1 is cheap, CI is the full check.** Run `scripts/core-test.sh` before each commit (seconds); while iterating use `dotnet test src --filter <Name>`. Unity tests run in CI only. Wait on them with `scripts/ci-wait.sh` at [CI-GATE] steps.
- **Keep command output short.** Trim test and CI output to failures (`| tail -40`, `--logger "console;verbosity=minimal"`). Paste a full log only when a failure needs it.
- **One phase per session.** Start each phase with `/clear` or a new session. When a phase ends, or a session runs long mid-phase, write `docs/plans/handoff/PLAYABLE-<phase>.md` (≤ 40 lines: goal, steps done with commit hashes, decisions made, open failures, next step) and commit it. The next session reads that file instead of re-exploring. Use `/compact` with a focus only when one step outgrows the context.
- **Model per phase, stated in the Phase map.** Opus for recon, architecture, Burst/shader work and debugging; Sonnet for mechanical steps. Subagents run on Haiku (`CLAUDE_CODE_SUBAGENT_MODEL=haiku`) unless a step says otherwise. A Sonnet phase stuck twice on the same problem switches to Opus.
- **No parallel fan-out.** No `/batch`, and no more than one subagent at a time.
- **A `/goal` per phase.** Each "Before you paste" ends with one, built from FINAL ACCEPTANCE. Template:

  ```
  /goal Phase <ID> FINAL ACCEPTANCE holds: git log shows "<ID>-S1" through "<ID>-SN"; `scripts/core-test.sh` exits 0; `scripts/ci-wait.sh` reports the branch's latest unity-ci run green; `git status` is clean; the phase's PR is open and marked ready with its "LOCAL STEPS for Dave" checklist. Don't edit files outside this phase's STEPs. Stop after 40 turns and report what is left.
  ```

  LOCAL STEPs and visual checks stay out of the goal: the session stops at the last thing it can prove and lists Dave's checks in its report.

## Phase map

| Phase | What | Builds on | Model | Status |
|---|---|---|---|---|
| U0 | Recon: Burst-readiness of Core, CI limits, time, starter route, art handoff | `main` | Opus | Done (R1–R11 folded into v1.2) |
| U1 | Snow on screen: old model set out of git, kernels as Burst jobs on the pinned grid, game clock, height texture, surface mesh + shader, SnowTest mode | U0 | Opus | |
| U2 | Drive the blower: blocking and the tether hook, controls, MachineDriver, camera, ControllerTest mode | U1 | Opus | |
| M1 | Machine models: art catalog, model validator, prefab and registry builder, visual factory with grey-box fallback | U2, models in place | Sonnet | |
| U3 | Throw and land: landing queue, plume, preview ring, clogs and shear pins | M1 | Opus | |
| U4 | One full storm: route grid, job session, difficulty and cord, night lighting, zones, HUD, grade and storm report | U3 | Opus | |

---

## U0 — Recon

> Read-only. Confirms the Code facts and finds what stops Core from running inside Burst jobs, what CI's Unity runner can and can't do, how time flows through storms and jobs, what the starter route looks like, and how the models will arrive. No code changes.
>
> **Builds on:** `main`.

### Before you paste the prompt

- Branch `chore/u0-recon` off `origin/main`.
- Goal line:

  ```
  /goal Phase U0 FINAL ACCEPTANCE holds: git log shows "U0-S1" through "U0-S2"; `scripts/core-test.sh` exits 0; `git diff origin/main --stat` shows only docs/; `git status` is clean; the PR is open and marked ready. Stop after 30 turns and report what is left.
  ```

### Prompt to paste

````
Read docs/plans/PLAYABLE_PROMPT_PLAN.md (Locked decisions, Code facts, Verification map) and docs/design/core-sim.md before doing anything. This is U0: recon for the playable plan. You write docs/plans/U0_RECON.md and nothing else: no code, test or project changes.

CRITICAL WORK STYLE: one commit per STEP ("U0-S<n>: <label>"), view-before-edit, no batching. Answer every item with file paths and line numbers. "Not found" is an answer; a guess is not. If RECON passes ~150 lines, split it into docs/plans/recon/*.md parts linked from U0_RECON.md.

────────────────────────────────────────────────────────────
STEP 1 — Recon
────────────────────────────────────────────────────────────

Write docs/plans/U0_RECON.md. Confirm or correct every Code facts line, then answer:
1. Burst-readiness: for SlumpKernel, DriftKernel, SnowFormulas, and the inline loops in SnowGrid.StepSnowfall / StepSettleAndMelt / Commit, list anything Burst rejects (managed allocations, exceptions, strings, managed static fields or arrays, virtual calls, System.Math methods Burst doesn't support, `in`/`ref` patterns that need care). Say whether the kernels' ReadOnlySpan/Span parameters work when a job builds the spans from NativeArrays (NativeArray.AsReadOnlySpan / AsSpan in Collections 6.6) and name the exact APIs.
2. Pinned arrays: whether NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray plus a pinned GCHandle compiles in this Unity/Collections version, and what the Editor safety system needs (AtomicSafetyHandle create/release, SetAtomicSafetyHandle). Note the fallback (a span view in Core) and what it would touch.
3. Main-thread Core per tick: IntakeSweep.Sweep, Deposition.Splat, PackUnderfoot, ThrowPlanner.Predict — do they touch only a bounded window of cells, or loop the whole grid? Any per-tick allocations (List growth, closures, LINQ)?
4. Time: how hours flow through Storm (TempAt, WindAt, PrecipRate, PlowTimes), Job (trigger, due/deadline fields), Settlement.SettleJob(finishedH) and CloseStorm, so a compressed game clock maps cleanly. Where a job's "arrival" and "deadline" live.
5. Starter route: NewGame.Create's three clients — which District and lots, whether they are adjacent, the union window's size in cells at 0.10 m, the service package, and where each lot's house/garage front is (for the cord outlet and the porch light). Is there a lot field for it, or must one be derived? Where streetlights could stand (poles already in CityGenerator, curb line, spacing), and what hours storms start and jobs come due (how many play at night).
6. Electric machines: how a MachineSpec says it's corded/electric (field name), and whether the engine model treats it differently.
7. Clogs and shear pins: MachineState fields for chute clog and broken pins; any existing "clear the chute" or "replace pins" method; the clean-out tool accessory.
8. CI's Unity runner: does GameCI run tests with -nographics? What PlayMode tests can touch there (Texture2D create/Apply, Shader.Find, ShaderUtil.ShaderHasError in EditMode, ParticleSystem simulation, Burst compilation). Is there a perf-scale helper in the test assemblies yet?
9. Cinemachine 6.6 and Input System 1.20: exact class names to build a third-person orbit camera in code (CinemachineCamera, CinemachineOrbitalFollow / ThirdPersonFollow, RotationComposer, CinemachineInputAxisController) and an InputActionMap in code; anything in Bootstrap that must change so modes build different scenes.
10. Art handoff: .gitignore lines covering unity/Assets/Art/Models/Machines/ (and a Resources/ subfolder under it); whether any machine exports are already present on this branch; the stale "P11" comment in GreyBoxBlowerFactory and any other old-plan references.
11. Asmdefs: what each runtime asmdef references today, and what U1–U4 must add (Unity.Burst, Unity.Collections, Unity.Mathematics, Unity.Cinemachine, UnityEngine.UI, cross-references between SnowSim.Snow / Machine / Throw / Zones / Levels / UI), with allowUnsafeCode where pinned arrays live.

Commit: "U0-S1: recon"

────────────────────────────────────────────────────────────
STEP 2 — Risks and questions
────────────────────────────────────────────────────────────

End U0_RECON.md with "Risks for the playable plan" (anything above that conflicts with a Locked decision, items 1 and 2 first) and "Questions for Dave" (only decisions this plan doesn't lock).

Commit: "U0-S2: risks"

────────────────────────────────────────────────────────────
FINAL ACCEPTANCE
────────────────────────────────────────────────────────────

A1. git log shows U0-S1 and U0-S2.
A2. scripts/core-test.sh passes on unchanged code; `git diff origin/main --stat` shows only docs/.
A3. U0_RECON.md answers all 11 items and has the Risks and Questions sections.

Report: items 1, 2, 5 and 8 in one line each, the Risks and Questions sections verbatim, and git log. Open the PR.
````

### What you do after this prompt

Answer the Questions section (edit Locked decisions here if an answer changes one) and merge.

---

## U1 — Snow on screen

> The storm runs in Unity: Core's per-cell kernels as Burst jobs on the pinned grid, a game clock driving snowfall, settling, drift and plow passes, a height texture, and a chunked surface mesh with a hand-written URP snow shader. SnowTest mode shows a small yard where snow falls, settles, drifts behind a car and slumps from a dropped pile.
>
> **Builds on:** U0.

### Before you paste the prompt

- U0 merged and its questions answered. Branch `feature/u1-snow` off `origin/main`.
- Goal line: the template with `<ID>` = U1, "U1-S0" through "U1-S6".
- After S0 merges into your local copy (`git pull`), Unity deletes the old `Art/Machines` folder. The conformed set in `Art/Models/Machines` stays.

### Prompt to paste

````
Read docs/plans/PLAYABLE_PROMPT_PLAN.md (Locked decisions: one copy of the snow, kernels, slump, Bootstrap never references Levels, frame order, two clocks, surface mesh, storms at night; Code facts "From U0"; Context discipline), docs/plans/U0_RECON.md (items 1, 2, 4, 8, 11 and Risks R1–R4, R7, R11) and docs/design/core-sim.md ("Snow", "What Unity has to do") before doing anything. U0 is complete. This is U1: snow on screen.

CRITICAL WORK STYLE: one commit per STEP ("U1-S<n>: <label>"), push after each, draft PR at S0, view-before-edit, ~150-line files, no batching. T1 (scripts/core-test.sh) before every commit; [CI-GATE] steps wait on scripts/ci-wait.sh. Never hand-edit .unity/.prefab/.asset/.mat/.meta. No new packages.

────────────────────────────────────────────────────────────
STEP 0 — Superseded model exports out of git
────────────────────────────────────────────────────────────

`git rm -r` unity/Assets/Art/Machines/ and unity/Assets/Art/Machines.meta (the old numbered set, superseded by the conformed set in Art/Models/Machines/, which is already gitignored). Add `/unity/Assets/Art/Machines/` and its .meta to .gitignore under the machine-exports block. Touch nothing else. History is not rewritten.

Commit: "U1-S0: remove superseded machine exports"

────────────────────────────────────────────────────────────
STEP 1 — Per-cell kernels and the clock (Core)
────────────────────────────────────────────────────────────

- Snow/SnowfallKernel.Apply, Snow/SettleKernel.Apply (settlement + melt) and Snow/CommitKernel.Apply: public static, Burst-compatible (blittable args, no allocations, no exceptions), lifted out of SnowGrid.StepSnowfall / StepSettleAndMelt / Commit. SnowGrid's steps call them. AddSnow / RemoveSnow's math becomes static helpers that both the instance methods and the kernels call (one copy, R1). Fix whatever U0 item 1 found in SlumpKernel, DriftKernel and SnowFormulas.
- SlumpKernel reads TanRepose from a per-cell scratch array computed once per slump step (R3), instead of calling Tan five times per cell.
- Results must be bit-identical within Core: add a test that runs a seeded storm before and after on two grids and compares every cell exactly.
- Data/TimeScale.cs (GameSecondsPerRealSecond = 10) and Sim/GameClock.cs (pure: real dt → game dt, storm hours, pause, fast-forward), with tests.
- Sim/StormSchedule.cs: given storm hours and a game dt, says what runs this frame (precip rate, temp, wind; whether settle/melt and drift are due on their cadence, with drift's ≤ 300 s sub-steps; plow passes due). StormRunner is refactored to use it, and all existing tests stay green.

Commit: "U1-S1: kernels and game clock"

────────────────────────────────────────────────────────────
STEP 2 — Pinned grid and snow jobs [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Snow (asmdef SnowSim.Snow gains Unity.Burst, Unity.Collections, Unity.Mathematics, allowUnsafeCode): PinnedGrid (IDisposable: pins the SnowGrid's arrays, exposes NativeArray views with an AtomicSafetyHandle in Editor/dev, allocates scratch NativeArrays), and [BurstCompile] IJobParallelFor jobs that call only Core kernels: SlumpTanJob (the TanRepose scratch), SlumpOutflowJob, SlumpApplyJob, DriftOutflowJob, DriftApplyJob, CommitJob, SnowfallJob, SettleMeltJob. SnowSteps.Schedule* chains them in StormRunner's order. PinnedGrid's views are Allocator.None: Dispose releases the safety handles, never calls Dispose() on a view, and unpins last (R2). If pinned views fail on CI, switch to the U0 fallback and say so in the PR.
EditMode tests (Tests/EditMode/SnowJobsTests): on a seeded 128 × 96 grid with solids and slopes, each chain's output equals SnowGrid's reference step (≤ 1e-5 per cell, the ceiling for jobs vs Core; don't tighten it); mass conserved by slump and drift; Dispose leaks nothing.
Read this step's first unity-ci log and record in the PR whether the runner has graphics (xvfb vs -nographics, R11): S4 and S5's texture and shader tests depend on it.

Commit: "U1-S2: snow jobs"

────────────────────────────────────────────────────────────
STEP 3 — SnowWorld [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Snow/SnowWorld.cs (MonoBehaviour, one per scene): owns the SnowGrid, PinnedGrid, GameClock and a Storm; implements the Locked frame order (complete → a main-thread hook other systems register for machine ticks and the landing queue → plow passes via PlowPass.Apply → schedule slump every frame and storm steps per StormSchedule). Public API: Grid, Clock, CompleteJobs(), OnMainThreadTick event, Conditions, AssertNoJobsRunning() — called before OnMainThreadTick and by every main-thread Core call on the grid (R2; a cheap check that throws in Editor and dev builds). PlayMode tests: a hook that runs while a job is scheduled fails loudly; a 20 × 20 m world fed a test storm for 60 real seconds keeps total mass equal to snowfall in minus melt out (≤ 0.1%).

Commit: "U1-S3: SnowWorld"

────────────────────────────────────────────────────────────
STEP 4 — Height texture [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Snow/SnowSurfaceTexture.cs: an RGBAHalf texture W × H (R ground, G depth, B density / 1000, A reserved for zones), filled by a Burst pack job straight into GetPixelData and uploaded with Apply(false) in LateUpdate after the jobs complete; FilterMode.Bilinear, clamp. Shader globals: _SnowSim_Height, _SnowSim_GridOrigin, _SnowSim_CellSize, _SnowSim_GridSize. EditMode test: packed texels equal the grid's values (half precision).

Commit: "U1-S4: height texture"

────────────────────────────────────────────────────────────
STEP 5 — Surface mesh and snow shader [CI-GATE]
────────────────────────────────────────────────────────────

- Scripts/Snow/SnowSurfaceMesh.cs: 64 × 64-cell chunk meshes built in code (one vertex per cell corner, 16-bit indices, bounds padded for the deepest snow), layer Environment. Bootstrap's 40 m Ground plane is not built in modes that have a SnowWorld.
- Shaders/SnowSurface.shader (+ SnowSurfaceCommon.hlsl), hand-written URP: vertex displacement from _SnowSim_Height (SampleLevel), normals from central differences, passes ForwardLit (main light + additional lights + shadows), ShadowCaster, DepthOnly, DepthNormals. Look: snow coverage = smoothstep(BareDepth, 0.03 m, depth); bright, slightly blue-shadowed snow with soft wrap lighting; packed snow (density ≥ 400) greyer and smoother; bare cells a flat colour per SurfaceType (asphalt, concrete, pavers, gravel, lawn); fresh cut edges show their depth (no smoothing across a >5 cm step). Material created in code from Shader.Find.
- EditMode ShaderCompileTests: the shader is found and ShaderUtil.ShaderHasError is false (if S2 showed CI has no graphics, the test skips there with a clear message and becomes a LOCAL STEP via unityMCP run_tests).
- Player builds need the shader included (R11): ProjectSettingsApplier adds every SnowSim shader to Always Included Shaders (LOCAL STEP: run *SnowSim/Apply Project Settings* and commit ProjectSettings/GraphicsSettings.asset). An EditMode test reads GraphicsSettings and fails if a SnowSim shader is missing.

Commit: "U1-S5: surface mesh and shader"

────────────────────────────────────────────────────────────
STEP 6 — SnowTest mode, falling snow, perf, docs [CI-GATE]
────────────────────────────────────────────────────────────

- Bootstrap.Register(AppMode, Action<Transform>) (R4): Levels registers each mode's builder with [RuntimeInitializeOnLoadMethod]; Bootstrap never references Levels and builds light + ground when no builder is registered. Update BootstrapTests: the Ground plane is expected only in modes without a SnowWorld.
- Scripts/Levels/SnowTestScene.cs builds a 20 × 20 m yard in code: a driveway strip (asphalt), a lawn, a 15 cm curb, a car (solid cells + a grey box), a gentle slope, 10 cm of starting snow and a looping test storm with wind. A simple orbit camera (mouse) for now.
- Scripts/Snow/Snowfall.cs: falling snow as a ParticleSystem built in C#, rate from the storm's precip, drift with the wind, following the camera.
- Debug keys in SnowTest: P drops a 1 m snow pile at the cursor's ground point (to watch slump), [ / ] change TimeScale, O toggles the overlay, N toggles night (sun down, one 4000 K point light on a pole over the driveway: most storms are at night, R7). Keys documented in the PR.
- PlayMode SnowPerfTests: one full frame of jobs on a 200 × 200 grid completes under 4 ms × perf scale.
- CLAUDE.md gains "### U1: snow on screen" under Invariants (pinned grid or fallback, frame order, texture channels, shader passes, modes). core-sim.md "What Unity has to do": mark what's done.

Commit: "U1-S6: SnowTest mode"

────────────────────────────────────────────────────────────
FINAL ACCEPTANCE
────────────────────────────────────────────────────────────

A1. git log shows U1-S0 through U1-S6.
A2. scripts/core-test.sh passes (bit-identical test included); unity-ci green on the head.
A3. (LOCAL, Dave in the Editor, or the Claude app via unityMCP for the tests) In SnowTest: snow falls and visibly settles; a dropped pile slumps into a cone; snow drifts on the car's lee side; the curb shows through as the snow thins; at night (N) the pole light lights the snow and its cut edges read clearly; 60 fps or better at 1080p in the Editor.

Report: which grid approach shipped (pinned or fallback), whether CI has graphics, job timings from the perf test, the LOCAL STEPS list, and git log. Mark the PR ready.
````

### What you do after this prompt

Play SnowTest (`-mode=SnowTest` or F9). Watch a pile slump and the drift behind the car. Note anything that looks wrong as snow, then merge.

---

## U2 — Drive the blower

> You walk the grey-box WSnow18D: controls built in code, Core's tick driving it in fixed steps, solids that block, a Cinemachine third-person camera, and a test yard with deep snow. The intake cuts the grid; the engine lugs and stalls.
>
> **Builds on:** U1.

### Before you paste the prompt

- U1 merged. Branch `feature/u2-drive` off `origin/main`.
- If you want controls different from the Locked table, edit it first.
- Goal line: the template with `<ID>` = U2, N = 6.

### Prompt to paste

````
Read docs/plans/PLAYABLE_PROMPT_PLAN.md (Locked decisions: frame order, motion is kinematic, input, default controls; Context discipline), docs/plans/U0_RECON.md (items 3, 9, 11) and the U1 section of CLAUDE.md's Invariants before doing anything. U1 is complete. This is U2: drive the blower.

CRITICAL WORK STYLE: one commit per STEP ("U2-S<n>: <label>"), push after each, draft PR at S1, view-before-edit, ~150-line files, no batching. T1 before every commit; [CI-GATE] steps wait on scripts/ci-wait.sh. No new packages.

────────────────────────────────────────────────────────────
STEP 1 — Blocking, controls, tilt (Core)
────────────────────────────────────────────────────────────

- Sim/MachineMotion.cs: Blocked(g, pose, stats) and the drive step's use of it inside MachineTick — the housing footprint and wheels can't enter Solid cells or leave the grid; the machine stops (no sliding along walls yet). The same blocking path takes an optional tether (anchor point and length, null by default): a move that would put the handle beyond the length from the anchor is blocked. Nothing sets it until U4's cord (R10). Rerun EconomyAuditTests and the bot tests; any change in results is explained in the PR.
- Sim/OperatorControls.cs: pure mapping from axes and buttons (push −1..1, turn −1..1, bail held, chute step, deflector step) to OperatorInput, using the machine's walk-speed and turn limits from MachineStats; chute and deflector targets step at a fixed rate while held.
- MachinePose ground helpers: GroundTilt(g, pose, stats) → pitch and roll from the wheel and housing cells.
Tests for each.

Commit: "U2-S1: blocking and controls"

────────────────────────────────────────────────────────────
STEP 2 — Control map [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Core/ControlMap.cs: an InputActionMap built in code with the Locked table's keyboard + mouse and gamepad bindings; reads into OperatorControls each frame; enabled per mode. No .inputactions asset. EditMode test: the map builds with every action bound for both schemes.

Commit: "U2-S2: control map"

────────────────────────────────────────────────────────────
STEP 3 — MachineDriver [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Machine/MachineDriver.cs (+ MachineVisualSync.cs): owns a MachineRig for a roster machine; registers on SnowWorld.OnMainThreadTick and runs MachineTick.Run in fixed 20 ms sub-steps from an accumulator with the current OperatorInput and SnowWorld.Conditions; places the root from MachinePose (height from Ground + tilt), spins AugerPivot from rpm, yaws ChutePivot, pitches DeflectorPivot, rolls the wheels from ground speed. OperatorFigure.cs: a capsule operator behind the handlebar for walk-behinds, walking at ground speed. Exposes rpm, housing fill, clog, stalls and slipping for the HUD.

Commit: "U2-S3: MachineDriver"

────────────────────────────────────────────────────────────
STEP 4 — Camera [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Core/CameraRig.cs: a Cinemachine third-person rig built in code (the U0 item 9 classes): follows the operator, slight lag, orbits on right-mouse drag / right stick, recenters behind the machine after 2 s idle, clamps pitch so it never goes under the snow surface (sample the grid). Replaces U1's simple orbit camera in modes with a machine.

Commit: "U2-S4: camera"

────────────────────────────────────────────────────────────
STEP 5 — ControllerTest mode [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Levels/ControllerTestScene.cs: a 30 × 30 m yard: a two-car driveway, a front walk, a lawn, a curb, a parked car, a fence line; 25 cm of settled snow plus a 45 cm windrow across the driveway mouth (to make the engine lug); no snowfall by default (K toggles a storm); N toggles night with one pole light, as in SnowTest. Scripts/UI/UiFactory.cs (uGUI from code, LegacyRuntime.ttf) and DebugHud.cs: rpm, housing %, ground speed, clog, stalls, slipping, depth ahead.
PlayMode DriveTests (scripted OperatorInput, no devices): 10 m forward with the bail held clears ≥ 90% of the cells in the housing's path to ≤ ClearDepth; driving at the car stops at its edge; the 45 cm windrow drops rpm and, shoved without the bail, stalls the engine.

Commit: "U2-S5: ControllerTest"

────────────────────────────────────────────────────────────
STEP 6 — Docs [CI-GATE]
────────────────────────────────────────────────────────────

CLAUDE.md "### U2: driving" (tick ownership, sub-step size, blocking, the controls table, camera rules); GreyBoxBlowerFactory's stale "P11" comment now says M1; core-sim.md updated.

Commit: "U2-S6: docs"

────────────────────────────────────────────────────────────
FINAL ACCEPTANCE
────────────────────────────────────────────────────────────

A1. git log shows U2-S1 through U2-S6.
A2. T1 passes, economy audit included; unity-ci green on the head.
A3. (LOCAL, Dave) In ControllerTest with keyboard + mouse and a gamepad: cut a clean lane down the driveway; the machine lugs into the windrow and stalls if shoved; the chute and deflector respond; the camera never ends up inside the snow.

Report: the controls as built, DriveTests results, any economy-audit change, the LOCAL STEPS list, and git log. Mark the PR ready.
````

### What you do after this prompt

Drive it for ten minutes. Write down every feel note (too fast, turns too sharp, chute too slow). Those are tuning numbers in Core data, not new phases. Merge.

---

## M1 — Machine models

> The other chat's models come into the game. They already follow the grey-box contract (same pivot names, root, axes and scale) and have URP materials. M1 adds a Core art catalog, an Editor validator that proves each model meets the contract, a builder that makes a prefab per machine plus the art registry, and a visual factory that uses the real model when it's present and the grey box when it isn't (CI, and the MB4 until it's built). Number keys in ControllerTest swap machines.
>
> **Builds on:** U2. The conformed machine folders in `unity/Assets/Art/Models/Machines/<roster id>/`.

### Before you paste the prompt

- U2 merged. Make sure Unity has imported the nine machine folders (open the Editor once).
- Branch `feature/m1-models` off `origin/main`.
- Goal line: the template with `<ID>` = M1, N = 5.

### Prompt to paste

````
Read docs/plans/PLAYABLE_PROMPT_PLAN.md (Locked decisions: machine models, storms at night; Context discipline), docs/plans/U0_RECON.md (items 10, 11) and the U2 section of CLAUDE.md's Invariants before doing anything. U2 is complete. This is M1: bring the machine models in. The models are made elsewhere: never edit an FBX, texture or the M_<id> materials. If a model breaks the contract, the validator says so and the factory falls back to the grey box; note it in the PR for Dave to send back to the modeling chat.

The contract (from the modeling chat, Dec 7): folder Assets/Art/Models/Machines/<roster id>/ with <id>.fbx (Bake Axis Conversion ON), T_<id>_BaseColor/Normal/MetallicSmoothness/AO.png, M_<id>.mat (URP Lit), M_<id>_Lens.mat (emissive, machines with lights). Root on the ground at the housing's rear-center, +Z forward, +Y up, 1 unit = 1 m, every pivot with identity rotation. Pivots: AugerPivot (X), ChutePivot (Y) > DeflectorPivot (X) > ChuteExit (+Z = throw), Handlebar, WheelL (−X) / WheelR; extras ImpellerPivot (Z), BailL / BailR (X), Body (static); TrackL / TrackR on the Hondas; WheelFL/FR/RL/RR on the Mammoth; RearPivot > WheelRL/RR on the MT7. An optional LightsPivot. The MB4 isn't built.

CRITICAL WORK STYLE: one commit per STEP ("M1-S<n>: <label>"), push after each, draft PR at S1, view-before-edit, ~150-line files, no batching. T1 before every commit; [CI-GATE] steps wait on scripts/ci-wait.sh. Prefabs and the registry are written by Editor scripts into the gitignored Machines folder; nothing under it is committed except READMEs.

────────────────────────────────────────────────────────────
STEP 1 — Art catalog (Core)
────────────────────────────────────────────────────────────

Data/MachineArtCatalog.cs: one MachineArt record per roster id, same order as MachineRoster (a test enforces it): Status (Model | GreyBoxOnly — the MB4 until it's built), the running gear (TwoWheels, Tracks, FourWheels, Articulated), the wheel radius for rolling, the track scroll factor, and the lights fallback (offset and aim used when the model has no LightsPivot; default top-front of the housing, aimed 10° down). Also BlowerGeometry.From(MachineSpec) if U0 found the grey box can only build the WSnow18D. Tests: every roster id present; GreyBoxOnly has no running-gear assumptions; offsets within the machine's published size.

Commit: "M1-S1: art catalog"

────────────────────────────────────────────────────────────
STEP 2 — Model validator [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Editor/MachineModelValidator.cs: menu "SnowSim/Validate Machine Models" plus a BatchSteps entry. For each roster id with a folder: the FBX is present and its importer has Bake Axis Conversion on; every required pivot for its running gear exists with identity rotation; the root is at the origin; the housing's renderer width matches MachineRoster's clearing width within 2 cm; ChuteExit's +Z points up and forward; M_<id>.mat is URP Lit with all four maps assigned (BaseColor sRGB, Normal as normal map, MetallicSmoothness linear, AO linear); whether a Lens material and a LightsPivot exist. It writes docs/art/machine-check.md (one row per machine, pass/fail per check) and never changes an asset.
EditMode test (CI, no models): the validator runs on an empty folder without errors and reports every roster id as missing.
LOCAL STEP for Dave (or the Claude app via unityMCP execute_menu_item): run "SnowSim/Validate Machine Models" and commit docs/art/machine-check.md to this branch.

Commit: "M1-S2: model validator"

────────────────────────────────────────────────────────────
STEP 3 — Prefab and registry builder [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Editor/MachinePrefabBuilder.cs (menu "SnowSim/Build Machine Prefabs" + BatchSteps): for each machine that passes the validator, a prefab <id>.prefab in its folder: the model, a MachineVisualRig component holding references to the contract pivots (and LightsPivot or a Lights child at the catalog fallback), no colliders. Then Machines/Resources/MachineArtRegistry.asset (a ScriptableObject: roster id → prefab), generated by the script, never typed.
LOCAL STEP for Dave (or unityMCP): run "SnowSim/Build Machine Prefabs"; nothing to commit (all gitignored). EditMode test (CI): the builder skips missing or failing folders without errors.

Commit: "M1-S3: prefab builder"

────────────────────────────────────────────────────────────
STEP 4 — Visual factory and swapping [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Machine/MachineVisualFactory.cs: Create(rosterId) → the registry prefab when Resources.Load finds the registry and the prefab; otherwise the grey box built from that machine's geometry, with one log line saying why. MachineDriver drives either through the same pivot names. Running gear: wheels roll by radius; tracks scroll their material's UV offset by ground speed (a material instance, never the shared M_<id>); the Mammoth's four wheels roll; the MT7's RearPivot articulates with turn rate (visual only). ImpellerPivot spins with rpm; BailL is pressed while the bail is held. ControllerTest: keys 1–9 and 0 swap to roster machine 1–10 (rig and visual); ride-on machines only show for now — driving them is U6.
EditMode MachineVisualTests (CI: no models): every roster id gives a visual with all required pivots; a registry with a broken prefab falls back.

Commit: "M1-S4: visual factory"

────────────────────────────────────────────────────────────
STEP 5 — Review stand and docs [CI-GATE]
────────────────────────────────────────────────────────────

SnowTest key T lines up every available machine on a row with a neutral sky and the night toggle (N), for a lighting check. CLAUDE.md "### M1: machine models" (the contract, the catalog, the validator and builder menus, the registry path, the fallback); docs/asset-recon/machines.md status column updated from the catalog.

Commit: "M1-S5: review stand and docs"

────────────────────────────────────────────────────────────
FINAL ACCEPTANCE
────────────────────────────────────────────────────────────

A1. git log shows M1-S1 through M1-S5.
A2. T1 passes; unity-ci green on the head (grey-box path).
A3. (LOCAL, Dave) docs/art/machine-check.md is committed and every built machine passes, or the failures are listed for the modeling chat. After "Build Machine Prefabs": drive the real WSnow18D in ControllerTest (auger spins, chute and deflector turn, wheels roll); keys 1–9 show each built machine at the right scale and facing; tracks scroll on the Hondas; the review stand shows materials that look right by day and at night.

Report: the machine-check table, any contract failures to send back, the LOCAL STEPS list, and git log. Mark the PR ready.
````

### What you do after this prompt

Each time the modeling chat delivers a new or re-polished machine: replace its folder, then run "Validate Machine Models" and "Build Machine Prefabs". If you'd like the work lights placed exactly, ask the modeling chat to add a `LightsPivot` node at the light lenses (and to give the Toro 38475 a lens). Merge.

---

## U3 — Throw and land

> Snow leaves the chute and lands where Core says it does, at the time it would: a landing queue in Core, a plume built in C# whose particles match Core's ballistics, a landing preview ring drawn by the snow shader, and the chute-clog and shear-pin moments you can see and fix.
>
> **Builds on:** M1.

### Before you paste the prompt

- M1 merged. Branch `feature/u3-throw` off `origin/main`.
- Goal line: the template with `<ID>` = U3, N = 5.

### Prompt to paste

````
Read docs/plans/PLAYABLE_PROMPT_PLAN.md (Locked decisions: plume, preview, starter route (the tally); Code facts "From U0"; Context discipline), docs/plans/U0_RECON.md (items 3, 7 and Risks R8, R9) and docs/design/core-sim.md ("Machines", the throw paragraph) before doing anything. M1 is complete. This is U3: throw and land.

CRITICAL WORK STYLE: one commit per STEP ("U3-S<n>: <label>"), push after each, draft PR at S1, view-before-edit, ~150-line files, no batching. T1 before every commit; [CI-GATE] steps wait on scripts/ci-wait.sh. No new packages.

────────────────────────────────────────────────────────────
STEP 1 — Throw events and the landing queue (Core)
────────────────────────────────────────────────────────────

- Sim/ThrowEvent.cs: what one tick's throw is (start, launch velocity, drag k, wind, landing center, direction, sigma, mass, landed density, flight time, stones).
- MachineTick gains Step(…, List<ThrowEvent> outThrows) that does everything Run does except the splat; Run = Step + immediate Deposition.Splat, bit-identical to today (a test compares a seeded job before and after).
- Sim/LandingQueue.cs: Enqueue(event, nowSeconds), ApplyDue(grid, nowSeconds, tally) splats events whose flight time has passed into the tally it's given (U4 passes the active job's; R8), so MachineRig's single readonly Tally stays only for the reference Run; InFlightKg. Tests: each event applies exactly once; grid mass + in-flight mass is conserved; order kept.
- Sim/PlumeFit.cs: LinearDragFor(launch velocity, k, wind) → the linear damping per second that makes a particle under gravity land within 10% of Ballistics.Simulate's range; tests over every roster machine at powder, normal and wet densities.

Commit: "U3-S1: throw events and landing queue"

────────────────────────────────────────────────────────────
STEP 2 — The plume [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Throw/ThrowPlume.cs: a ParticleSystem built in C# at ChuteExit; each ThrowEvent emits particles (count from mass, capped per machine: ≤ 2k live for walk-behinds, ≤ 8k for the MB4) with EmitParams velocity = launch velocity + spread from sigma, lifetime = flight time, gravity 1, damping from PlumeFit, wind as external force; powder = small soft particles that drift and fade, wet = larger clumps that carry. Shaders/SnowParticle.shader: hand-written URP billboard, soft-lit by the main light, soft edges against the depth buffer. MachineDriver feeds ThrowEvents to both the plume and the LandingQueue on SnowWorld's tick.

Commit: "U3-S2: plume"

────────────────────────────────────────────────────────────
STEP 3 — Landing preview and aim assist [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Throw/LandingPreview.cs: ThrowPlanner.Predict every frame → shader globals _SnowSim_LandCenter, _SnowSim_LandDir, _SnowSim_LandSigma; SnowSurface.shader draws a thin ellipse ring there (key V toggles; on by default in test modes). Aim assist (ThrowPlanner.BestAim) behind key G, off by default; it nudges the chute target, never overrides the player's input while Q/E is held.

Commit: "U3-S3: landing preview"

────────────────────────────────────────────────────────────
STEP 4 — Clogs and shear pins [CI-GATE]
────────────────────────────────────────────────────────────

Use Core as it is (R9; don't add a ClearChute). A clogged chute makes the plume sputter and stop and shows on the debug HUD; clearing it is a held action (C, engine off or bail released) that calls MachineDynamics.ClearClog — 6 s, 3 s with the clean-out tool, as Core says. A snapped shear pin stops the auger visually while the engine runs; "replace pins" (held B) takes Core's ShearPinMinutes (6 game minutes) at Core's pin price; there's no pin inventory. The starter can't break pins, so test pins on a two-stage machine (ControllerTest keys 3–7). A jam shows a short shudder on the machine.

Commit: "U3-S4: clogs and pins"

────────────────────────────────────────────────────────────
STEP 5 — Tests, presets, docs [CI-GATE]
────────────────────────────────────────────────────────────

ControllerTest gains presets (keys F1 powder −12 °C, F2 normal −6 °C, F3 wet 0 °C, F4 windy). PlayMode ThrowLandingTests: scripted throws land within one cell of ThrowPlanner.Predict; 60 s of scripted clearing keeps grid + in-flight + off-grid mass within 0.1% of the start. Perf: plume + queue at the MB4 cap under 2 ms × perf scale. CLAUDE.md "### U3: throw and land".

Commit: "U3-S5: throw tests and docs"

────────────────────────────────────────────────────────────
FINAL ACCEPTANCE
────────────────────────────────────────────────────────────

A1. git log shows U3-S1 through U3-S5.
A2. T1 passes (bit-identical Run included); unity-ci green on the head.
A3. (LOCAL, Dave) In ControllerTest: the plume lands on the preview ring; piles build on the lawn and slump; wind bends powder; wet snow carries further and clogs near 0 °C; clearing the chute and replacing a pin work; the bigger machines (keys 2–7) visibly throw further.

Report: PlumeFit's worst error per machine, ThrowLandingTests results, perf numbers, the LOCAL STEPS list, and git log. Mark the PR ready.
````

### What you do after this prompt

Throw snow with every machine you have and judge it against real life. This is the "snow movement" priority, so spend time here. Put look notes in an issue, then merge.

---

## U4 — One full storm

> The first playable game: a new company (Normal or Hard), the first storm, the three neighbors' driveways on one street rasterized into one grid with grey-box houses, cars and trees, snow still falling, the plow ridge on schedule, the extension cord, night and day lighting with streetlights, porch lights and the blower's own lights, the zone overlay, a job HUD, then each job graded and the storm settled.
>
> **Builds on:** U3.

### Before you paste the prompt

- U3 merged. Branch `feature/u4-first-storm` off `origin/main`.
- Goal line: the template with `<ID>` = U4, N = 7.

### Prompt to paste

````
Read docs/plans/PLAYABLE_PROMPT_PLAN.md (Locked decisions: two clocks, slump, starter route, difficulty, cord, storms at night; Code facts "From U0"; Context discipline), docs/plans/U0_RECON.md (items 4, 5, 6 and Risks R3, R6, R7, R8, R10) and docs/design/core-sim.md ("World", "Career") before doing anything. U3 is complete. This is U4: one full storm.

CRITICAL WORK STYLE: one commit per STEP ("U4-S<n>: <label>"), push after each, draft PR at S1, view-before-edit, ~150-line files, no batching. T1 before every commit; [CI-GATE] steps wait on scripts/ci-wait.sh. No new packages. Rerun EconomyAuditTests after any Core change that touches jobs.

────────────────────────────────────────────────────────────
STEP 1 — Route window and job session (Core)
────────────────────────────────────────────────────────────

- Rasterizer.RouteWindow(district, lots, margin): the oriented window covering the given lots and the street between them. Any number of lots (the starter route is three; later routes add more), with a size guard that says when a window is too big for one grid (U6 chunks it).
- Sim/JobSession.cs (+ partials): from a Company, a Storm and that storm's triggered jobs on one route: the grid (RouteWindow → Rasterize), zones and a LandingTally per job, arrival hour (Jobs.For has none, R8: the session pre-runs the storm and takes the first hour any route job's trigger depth is reached on its lot, per U0 item 4), deadlines, ActiveJob(pose) (the lot under the machine, else the nearest; the LandingQueue gets that job's tally), Finish(jobId, gameHours) → JobMeasure.From, then MinutesLate from the deadline and DamageHits from the rig's StoneLandings on that lot, then Settlement.SettleJob, and broken shear pins copied back to the OwnedMachine; Miss for jobs past deadline, Close → Settlement.CloseStorm with a StormReport.
- Tests: the starter route on three seeds builds one grid holding all three lots; a session played by BotOperator (one machine, jobs in order) settles three jobs with grades in the range the economy audit expects; ActiveJob switches at lot lines.

Commit: "U4-S1: route and job session"

────────────────────────────────────────────────────────────
STEP 2 — Difficulty and the extension cord (Core)
────────────────────────────────────────────────────────────

- Data/Difficulty.cs: enum Normal, Hard, plus a DifficultyRules record (CordCuts: false on Normal, true on Hard). NewGame.Create takes a difficulty (default Normal) and stores it on the Company; existing tests and the economy audit stay green on Normal.
- MachineSpec gains PowerSource (Gas, Corded); the WSnow18D is Corded (R10). Corded machines keep the engine model (bog and stall) but use no fuel and restart instantly.
- Data/CordSpec.cs (length 30.5 m, repair cost and time) and Gameplay/CordModel.cs: the outlet per lot derived from its Garage feature (there's no lot field; R10), Plug(lotId), Unplug, Reach(pose) → slack or taut; when plugged in, the cord sets U2's tether (outlet, length) on a Corded machine, so a taut cord blocks further motion away from the outlet on every difficulty. Cut test, only when DifficultyRules.CordCuts: bail held and the housing footprint crosses the outlet→handle segment → motor stops, the cord needs repair (cash and game minutes).
Tests: reach, taut stop, cut on Hard, never cut on Normal for the same path, gas machines unaffected.

Commit: "U4-S2: difficulty and cord"

────────────────────────────────────────────────────────────
STEP 3 — The street, in Game mode [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Levels/GameFlow.cs (+ GameFlowStates.cs): Game mode opens a minimal New game panel (uGUI from code: seed, Normal / Hard; also `-seed=` and `-difficulty=` on the command line), starts NewGame.Create(seed, difficulty) (seed and difficulty shown in the HUD), takes the first storm with jobs, builds a JobSession, then RouteScene.cs: the SnowWorld from the session grid, pre-runs the storm from its start to the arrival hour with the jobs (fast, before the first frame), SolidsBuilder.cs extrudes grey-box houses, garages, cars, trees, mailboxes and fences from the District's lot geometry (boxes and cylinders, no colliders), and spawns the WSnow18D at the first client's driveway mouth with its cord at that client's outlet. Snow keeps falling on the game clock; plow passes drop the windrow when due. Scripts/Machine/CordView.cs: the cord as a sagging line from outlet to handle, red when taut; X at an outlet plugs in.

Commit: "U4-S3: Game mode street"

────────────────────────────────────────────────────────────
STEP 4 — Night and lights [CI-GATE]
────────────────────────────────────────────────────────────

About 93% of storms run mostly in the dark (R7), so the street has to work at night.
- Core (T1 tests): every machine has stock work lights (Dave, Dec 7; R6). MachineStats.HasLight becomes a LightLevel (Stock, Upgraded) that SpecResolver resolves into LightRange and LightIntensity. Accessory.LedLight keeps its $60 price and becomes "Upgraded lights" (brighter, reaching further; label and description updated in Upgrades.cs). Rerun EconomyAuditTests and explain any change.
- Core: Data/LightingSpec.cs (streetlight spacing and height, lumens and colour temperature for streetlights, porch lights and machine work lights, the shadow-casting budget) and World/SkyModel.cs: sun direction and intensity, sky and ambient colour, and an exposure target from the storm's clock (latitude fixed for the Bay Area, the storm's date), dimmed by cloud and snowfall rate. World/StreetLights.cs: pole positions along the route's curbs from the District (U0 item 5), at LightingSpec spacing, staggered across the street, plus one porch light per house front.
- Unity: Scripts/Levels/SkyLighting.cs drives the Sun light, RenderSettings ambient and a procedural sky colour from SkyModel each frame (no HDRI until S1). StreetLighting.cs builds grey-box poles (cylinder + head) with URP spot lights pointing down, and porch point lights that switch on at dusk; only the nearest LightingSpec.ShadowBudget streetlights cast shadows, re-picked as you walk. Scripts/Machine/MachineLights.cs puts the machine's work lights at its LightsPivot, else the Lights child M1's prefab builder placed from the catalog fallback (grey box: the default), with range and intensity from MachineStats' LightLevel, toggled with L and on automatically at night; the M_<id>_Lens material's emission follows the lights; the WSnow18D's lights are LED-white and narrow. Falling snow (U1 Snowfall) and the plume (U3) are lit by these lights through URP additional lights; check the URP asset's additional-light limit and per-object light count from U0 item 11, and if they must change, write it into UrpSettingsApplier as a LOCAL STEP (never hand-edit the asset).
- The HUD clock shows the time of day; ControllerTest gains N to jump the clock to 2 a.m. for checks.
PlayMode test: at 2 a.m. the scene has the expected streetlight count, no more than the shadow budget casting shadows, and machine lights on; at noon, streetlights and machine lights are off.

Commit: "U4-S4: night and lights"

────────────────────────────────────────────────────────────
STEP 5 — Zones and the job HUD [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/Zones/ZoneOverlay.cs: writes the active job's zone classes into the height texture's A channel; SnowSurface.shader tints must-clear, throw-OK, avoid and no-throw while Tab is held (and faintly always for must-clear edges). Scripts/UI/JobHud.cs: game clock and each job's deadline, the active client's name and % cleared, rpm and housing bars, clog and pin warnings, cord slack, snowfall rate and the next plow time; a job list (done / working / waiting / missed); Enter finishes the active job (confirm if coverage is under 90%).

Commit: "U4-S5: zones and HUD"

────────────────────────────────────────────────────────────
STEP 6 — Grades and the storm report [CI-GATE]
────────────────────────────────────────────────────────────

Scripts/UI/GradeScreen.cs: after Finish, the JobGrade (stars, coverage, bare vs slick, plow ridge, snow in the street or on the neighbors, buried cars, damage, lateness, pay, tip, fines and claims) in plain words. When every job is finished or missed: StormReportScreen.cs from Settlement.CloseStorm (revenue, costs, cash, reputation, tier progress, cancellations, new leads), with Next storm (the same company, next storm with jobs, rebuilds the route; no shop yet) and New game.

Commit: "U4-S6: grades and storm report"

────────────────────────────────────────────────────────────
STEP 7 — Smoke test and docs [CI-GATE]
────────────────────────────────────────────────────────────

PlayMode GameFlowSmokeTests: Game mode on a fixed seed with BotOperator driving the rig through MachineDriver (no input devices), game clock at 600× for the test: finishes the first job with ≥ 3 stars, reaches the storm report, and Next storm builds a new route without errors or leaks. PlayMode SnowPerfTests gains a route-size case (R3: the starter window's real size, ≈ 660 × 450 cells): one frame of snow jobs under 8 ms × perf scale; if it fails, report the timings and stop before tuning. CLAUDE.md "### U4: first storm" (GameFlow states, JobSession, difficulty rules, cord rules, lighting and the shadow budget, HUD keys); core-sim.md "What Unity has to do" all ticked except the career screens.

Commit: "U4-S7: smoke test and docs"

────────────────────────────────────────────────────────────
FINAL ACCEPTANCE
────────────────────────────────────────────────────────────

A1. git log shows U4-S1 through U4-S7.
A2. T1 passes, economy audit included; unity-ci green on the head.
A3. (LOCAL, Dave) Play `-mode=Game` on Normal: snow is falling when you arrive (at night if the storm says so: streetlights, porch lights and the Westinghouse's LEDs light the snow); plug in, clear three driveways, watch the plow drop its ridge, keep the snow off the street and the neighbors, and get three grades and a storm report that make sense. Then a Hard game: run over the cord once to see the cut. 60 fps or better at night in the Editor.

Report: the seed used for the smoke test and its grades, the cord numbers, the light counts and frame time at night, the LOCAL STEPS list, and git log. Mark the PR ready.
````

### What you do after this prompt

Play three storms. That's the first playable game. List what's missing to make the next storm feel like a business (the shop, buying the Toro, new leads, saving), then plan S1, U5 and U6.

---

## Answered questions (Dave, Dec 7, 2026)

1. **Time compression (U1):** 10× is right.
2. **Controls (U2):** the chute stays on Q/E, the camera on the mouse.
3. **Cord (U4):** cord cuts only on the Hard setting (the 100 ft length is kept; change CordSpec if it feels wrong).
4. **Starter route (U4):** all three neighbors on one street, one grid, built so routes can grow.
5. **Night storms (U4):** add the lights now (U4-S4).
6. **Old model set (from U0's R5):** remove the numbered `Art/Machines` set from git (U1-S0); the conformed set stays gitignored, so CI uses the grey box.
7. **Work lights (from U0's R6):** every machine has stock lights; the $60 LED accessory becomes Upgraded lights, brighter and reaching further (U4-S4).

## Deferred (not in this plan)

- **S1 — Scenery dressing:** neighborhood packs, Megascans and Poly Haven materials and HDRIs placed on the city generator's lots; real surface materials replace the flat colours.
- **U5 — Career loop:** shop and upgrades, buying machines, leads and bids, crews, the ledger, save and load, machine choice per storm.
- **U6 — Scale-up:** cul-de-sac and HOA routes, the truck, ride-on controls (Mammoth, MT7, MB4), and a chunked active-region grid for neighborhood-sized maps.
- **Audio:** engine, auger, chute, wind, plow truck. No phase has it yet.
- **Snow look polish:** sparkle, subsurface scattering, footprints and wheel tracks as detail normals, falling-snow lighting.
- **The MB4 model** (the other chat hasn't built it yet), and track animation beyond a scrolling texture.
- **Settings and rebinding,** pause menu, accessibility.
