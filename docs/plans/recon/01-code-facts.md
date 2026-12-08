# U0 recon, part 1: Code facts, confirmed or corrected

Checked against `chore/u0-recon` = `origin/main` @ `1d923ea` on Dec 7, 2026. Paths are from the repo
root; `Core/` means `src/SnowSim.Core/`. ✅ = confirmed, ✏️ = corrected or extended.

### Snow grid ✅ (two small corrections)
- Arrays: `Core/Snow/SnowGrid.cs:25-36` (`float[] Swe, Depth, Ground`; `byte[] Solid, Surface, Feature`;
  `ushort[] Lot`), all `readonly`, so they live as long as the grid (pinning once is safe).
  `internal ScratchA–D`: `SnowGrid.cs:39-42`.
- ✏️ `AddSnow` `SnowGrid.cs:82`, `RemoveSnow` `:90`, `WorldToCell` `:75`, `CellCenter` `:71`, but
  **`Compact` is in `SnowGrid.Step.cs:46`**, not `SnowGrid.cs`. Also public: `Index` `:65`,
  `InBounds` `:66`, `Density(i)` `:68`, `SurfaceHeight(i)` `:69`, `FillUniform` `:102`, `TotalMass` `:113`.
- Steps (`Core/Snow/SnowGrid.Step.cs`): `StepSnowfall(precipRate, airTempC, windSpeed, dt)` `:12`,
  `StepSettleAndMelt(airTempC, dt)` `:27`, `StepSlump(snowTempC, passes = 1)` `:54` (via
  `SlumpKernel.OutflowScale` / `Apply`), `StepDrift(wind, snowTempC, dt)` `:74` (via
  `DriftKernel.Outflow` / `Apply`), `private Commit(dSwe, dDepth)` `:95`. Snowfall, settle/melt and
  commit are inline loops ✅. ✏️ The inline loops call **instance** helpers (`AddSnow`, `Density`,
  `RemoveSnow`) and the static `SurfaceHeat(byte)` `:107`; see part 2, item 1.

### Storm ✅
`Core/Sim/StormRunner.cs:31` `Advance(dtHours)`: snowfall `:37` → settle/melt `:38` → drift in
`ceil(dt/300 s)` sub-steps `:39-40` → slump ×2 `:41` → plow passes due `:43-48` (`PlowPass.Apply`).
✏️ Temperature and wind are sampled at the step's **start** (`:34-35`), precipitation at its
**midpoint** (`:36`). Storm curves: `Core/Weather/Storm.cs` `PrecipRate` `:34` (mm/h), `TempAt` `:51`,
`WindAt` `:54`, `PlowTimes()` `:68` (allocates a `List<float>`; StormRunner calls it once, `:25`).

### Machine ✅ (order detail corrected)
`Core/Sim/MachineTick.cs:17` `Run(SnowGrid g, MachineRig rig, in OperatorInput input, in Conditions wx, float dt)`.
✏️ Exact order: chute slew + deflector clamp + heading `:21-24` → drive (grip, `MachineDynamics.Drive`,
deep-bank block, `Pose.Advance`) `:26-34` → **only if bail held and engine on:** intake sweep `:40`
then hazards `:43` → engine step `MachineDynamics.Step` `:48` → `ThrowSnow` `:54` (private `:58`;
`Ballistics.Simulate` `:67`, then `Deposition.Splat` `:70` at once; stones `:71-76`) → `PackUnderfoot`
`:55`. `MachineRig` (`Core/Sim/MachineRig.cs:39-71`): Spec, Upgrades, Stats, State, Pose, Rng,
`Tally` (**`readonly` field**, `:48`), `Hazards` (`List<HazardSite>`), `StoneLandings`, DepthAhead,
DensityAhead, LastExitSpeed, LastGroundSpeed, LastSlipping, Stalls, Jams, ClearedKg, WorkSeconds.
`OperatorInput` `MachineRig.cs:9-20` ✅, `Conditions` `:23-28` ✅. `MachinePose`
(`Core/Machine/MachinePose.cs:10-32`) with `Forward`, `Right`, `ToWorld`, `ThrowDirection`, `Advance` ✅.

### Aim and AI ✅
`Core/Sim/ThrowPlanner.cs`: `Predict` (two overloads, `:15` and `:18` with `out flightTime`),
`CellScore(g, zones, p)` `:30`, `Score(g, zones, p, dir, sigma)` `:50`,
`BestAim(g, zones, rig, density, in wx, out yaw, out deflector)` `:71`.
`Core/Sim/BotOperator.cs:19` `ClearRect(g, zones, rig, area, dt, maxSeconds, StormRunner? runner, Conditions? fixedWx)`.

### Job and career ✅ (lateness corrected)
`JobMeasure.From(g, zones, lotId, tally)` `Core/Gameplay/JobMeasure.cs:38`;
`Settlement.SettleJob(co, job, in m, finishedH, machine, machineHours, fuelL, report, ref rng)`
`Core/Career/Settlement.cs:28`; `MissJob` `:71`; `CloseStorm(co, storm, crewHours, report, ref rng)` `:82`;
`NewGame.Create(seed, companyName = "Harris Snow Co.")` `Core/Career/NewGame.cs:16`, cash $400 `:14`.
`Rasterizer.Rasterize(district, window, cellSize)` `Core/World/Rasterizer.cs:11`,
`JobWindow(district, lot, sideMargin = 4f)` `:47`. `ZoneMap.Build(g, lotId, ServicePackage)` →
`byte[]` `Core/World/ZoneMap.cs:55`. ✏️ `SettleJob` does **not** compute lateness from `finishedH`;
it only stores it (`Settlement.cs:63`). Grading reads `JobMeasure.MinutesLate`, which the caller sets
(`CrewSim.cs:61` does `Jobs.MinutesLate(clock, job.DeadlineH)`). See part 3, item 4.

### Unity ✅ (one more stale reference)
`Boot.unity` → `SnowSim.CoreRuntime.Bootstrap` (`unity/Assets/_Project/Scripts/Core/Bootstrap.cs:17`);
`Mode` from `-mode=` `:45-46`, F9 cycles `:61-76`; `Build` makes `SceneContent` + `Sun` + 40 m `Ground`
for every mode `:52-59` (`BootstrapScene.cs`). `GreyBoxBlowerFactory.Create()` `:29` /
`Create(BlowerGeometry)` `:31`; ✏️ `PivotNames` (`:23-24`) lists six pivots; `Handlebar` is built
(`BuildHandle` `:69`) but is not in that list. "until P11" is at `GreyBoxBlowerFactory.cs:9`; ✏️ also
stale: "(P2)" at `GreyBoxPrimitives.cs:52`. Tests: EditMode `GreyBoxBlowerFactoryTests` (3 tests),
PlayMode `BootstrapTests` (2 tests). One asmdef per folder ✅ (part 4, item 11).

### CI ✅ (Burst is a shim)
`.github/workflows/unity-ci.yml`: `core` → `unity-tests` (`game-ci/unity-test-runner@v4`,
`testMode: all`, `customParameters: -snowsimPerfScale 4`) → `unity-build-smoke` (PRs only,
`game-ci/unity-builder@v4`, StandaloneLinux64). Versions: `unity/Packages/manifest.json:5-50`.
✏️ `com.unity.burst` 2.0.0 is a **shim** (`package.json` `"type": "shim"`): its only code is
`Runtime/TypeForwarders.cs`, which forwards `BurstCompileAttribute` etc. to the engine's own
`UnityEngine.BurstModule`. The asmdef to reference is still `Unity.Burst`.
cinemachine 6.6.0, collections 6.6.0, burst, URP 17.6.0, test-framework 1.8.0 and ugui 2.6.0 resolve
as `builtin` (`unity/Packages/packages-lock.json`).

### Unity MCP — not verified this session
The `unityMCP` server failed to connect (ECONNREFUSED: the Editor wasn't open). Nothing in U0 needed it.

### Not in Code facts, but on `main` now ⚠️
`6e9cbd0` ("Updated Machines and Prompt Plan") committed nine machine exports plus a generic one to
**`unity/Assets/Art/Machines/`** (tracked, ~110 MB, no LFS). It also changed
`ProjectSettings/EditorSettings.asset` `m_EnterPlayModeOptions` 1 → 0 (domain reload now on when
entering Play Mode). See part 4, item 10, and the Risks.
