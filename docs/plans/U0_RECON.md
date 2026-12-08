# U0_RECON.md — Recon for the playable plan

**Phase U0** of `docs/plans/PLAYABLE_PROMPT_PLAN.md`. Read-only: no code, test or project changes.
Gathered Dec 7, 2026 on `chore/u0-recon` (= `origin/main` @ `1d923ea`). T1 on unchanged code:
`scripts/core-test.sh` → **113 passed, 0 failed** (run with the Editor's bundled .NET SDK; this machine
has no standalone SDK).

Every answer cites `file:line`. "Not verified" means exactly that. Over 150 lines, so the detail is split:

| Part | Covers |
|---|---|
| [recon/01-code-facts.md](recon/01-code-facts.md) | Every "Code facts" line, confirmed ✅ or corrected ✏️ |
| [recon/02-snow-burst.md](recon/02-snow-burst.md) | 1 Burst-readiness · 2 Pinned arrays · 3 Main-thread Core per tick |
| [recon/03-time-route.md](recon/03-time-route.md) | 4 Time · 5 Starter route |
| [recon/04-machines.md](recon/04-machines.md) | 6 Electric machines · 7 Clogs and shear pins |
| [recon/05-unity.md](recon/05-unity.md) | 8 CI runner · 9 Cinemachine / Input System · 10 Art handoff · 11 Asmdefs |

## Answers in one line each

1. **Burst**: the kernels, `SnowFormulas`, `M` and `Float2/3` have nothing Burst rejects. The snowfall,
   settle/melt and commit loops call `SnowGrid` instance methods and must be lifted (U1-S1 as planned).
   `System.Math` doubles mean Burst ≈ Core to ~1e-5, never bit-identical. Spans come from
   **engine** APIs `NativeArray<T>.AsReadOnlySpan()` / `.AsSpan()` / `.ReadOnly.AsReadOnlySpan()`.
2. **Pinned arrays**: `ConvertExistingDataToNativeArray` (pointer and new `Span<T>` overloads),
   `SetAtomicSafetyHandle`, `AtomicSafetyHandle.Create/Release/CheckDeallocateAndThrow` and
   `UnsafeUtility.PinGCArrayAndGetDataAddress` all exist in 6000.6 (not compile-tested). Fallback =
   10 Core files, or a per-frame copy of two arrays.
3. **Per tick**: sweep, splat, pack and predict touch bounded windows. The only per-tick allocations are
   `BestAim`'s `float[]` and occasional `StoneLandings` growth.
4. **Time**: everything is "hours from storm start" floats, so a game clock maps 1:1. Jobs have a
   deadline (`Job.DeadlineH`) but **no arrival time**. `SettleJob` doesn't compute lateness; the caller
   sets `JobMeasure.MinutesLate`.
5. **Route**: Maple Heights lots 2–4, adjacent on the +Y side, Driveway package, due 07/09/07,
   **~600 × 440 cells (0.25–0.29 M)**. Garage front must be derived; `Lot.DoorPosition` exists. No
   residential poles. 93% of storms are mostly at night.
6. **Electric**: `MachineSpec.Electric`. Not in `MachineStats`, and the engine model ignores it
   (infinite tank, `Bsfc = 0`).
7. **Clogs and pins**: `MachineState.Clog` / `BrokenShearPins`. `MachineDynamics.ClearClog` exists
   (6 s, 3 s with `CleanOutTool`). There's no in-storm pin replacement, and the starter can't break pins.
8. **CI**: GameCI runs Unity `-batchmode` under `xvfb-run`, apparently **without** `-nographics` (final
   CLI command not verified). No perf-scale helper exists yet.
9. **Camera and input**: `CinemachineCamera` + `CinemachineOrbitalFollow` + `CinemachineRotationComposer`
   (+ `CinemachineDeoccluder`), axes driven from code. `InputActionMap` + `AddAction` / `AddBinding` /
   `AddCompositeBinding`. Bootstrap ignores `mode`, and the planned layout makes an asmdef cycle.
10. **Art**: the ignore rules are right for `Art/Models/Machines/`, but `main` already **tracks** 9 machines
    + 1 generic under `Art/Machines/` (~110 MB, no GLB/ORM/README, MB4 missing). Stale "P11"/"P2" comments.
11. **Asmdefs**: all runtime asmdefs reference only Core today. U1 adds Burst/Collections/Mathematics +
    unsafe to Snow, then the cross-references in part 5's table.

## Risks for the playable plan

Conflicts with a Locked decision or a phase prompt, items 1 and 2 first.

- **R1 — "Bit-identical" stops at Core (item 1; Locked: every per-cell step is a Core kernel).** Lifting
  snowfall and settle/melt means `AddSnow`/`RemoveSnow`'s math moves into static kernels. To stay
  bit-identical, `SnowGrid.AddSnow`/`RemoveSnow` must call the same static helper, not a copy. Burst jobs
  vs Core can only meet U1-S2's ≤ 1e-5 (double `System.Math` in `M`). No phase should tighten that.
- **R2 — Pinned views are unproven, and the safety net has a hole (item 2; Locked: one copy of the snow).**
  The APIs exist in 6000.6, but nothing compiles or schedules them until U1-S2's CI. The
  `AtomicSafetyHandle` only guards job access: main-thread Core (`MachineTick`, `PlowPass`, `JobMeasure`)
  writes through the managed arrays, which the safety system can't see. A missed `CompleteJobs()` is a
  **silent data race**, not an exception. Mitigation for U1-S3: `SnowWorld` asserts its last `JobHandle`
  is completed before raising `OnMainThreadTick`. Views are `Allocator.None`: release the handle, never
  `Dispose()` the array, unpin last.
- **R3 — The route grid is 7× U1's perf grid (items 1, 5; Locked: frame order, slump every frame).** The
  starter window is 0.25–0.29 M cells vs the 200 × 200 (40 k) perf test. Slump every frame calls
  `System.Math.Tan` in double 5× per cell (`SlumpKernel.cs:65, 73`): ~1.5 M `tan`/frame before drift.
  U1-S1/S2 should compute `TanRepose` once per cell into a scratch array before pass 1. That's the same
  value, so Core results stay bit-identical. U4 should add a perf test at route size (≈ 660 × 450).
- **R4 — Asmdef cycle (item 9/11; target layout + "Bootstrap branches by mode").** Bootstrap
  (`SnowSim.CoreRuntime`) would call `SnowTestScene`/`GameFlow` (`SnowSim.Levels`), while Levels uses
  `CameraRig`/`ControlMap` (planned in `Scripts/Core` = CoreRuntime). Unity rejects the cycle. Fix (U1-S6,
  no plan change in intent): Levels references CoreRuntime and **registers** its builders with Bootstrap
  (`[RuntimeInitializeOnLoadMethod]` → `Bootstrap.Register(AppMode, Action<Transform>)`). Bootstrap never
  references Levels. `BootstrapTests` assert a Ground plane that U1-S5 removes in SnowWorld modes.
- **R5 — Machine art is in git, at a different path and shape (item 10; Locked: machine models; CLAUDE.md
  "big binary assets never enter git").** `main` tracks `unity/Assets/Art/Machines/` (~110 MB of FBX/PNG,
  no LFS). So **CI imports the models**; "CI always gets the grey box" is false today, and every cold
  `Library` cache pays the import. The exports don't match the plan's facts: no GLB, no ORM, no README,
  numbered folder names instead of roster ids, MB4 missing, plus a generic `00_T1_SingleStage`. M1-S1's
  report and M1-S2's catalog must map those folders, and the gitignore/registry path decision has to be
  made first (Question 1).
- **R6 — Work lights vs the `LedLight` accessory (item 6; Locked: storms can be at night).** Locked says
  every machine carries its own lights. Core sells them: `Accessory.LedLight` ($60, `Upgrades.cs:19, 87`)
  → `MachineStats.HasLight` (`MachineStats.cs:47, 100`, "Unity reads this"). One must give (Question 2).
- **R7 — Night is the normal case (item 5).** 93% of storms are mostly in the dark, so U4's lighting isn't
  polish: the first playable storm will almost always be at night. U1–U3's test yards are daylight. The
  snow shader's additional-light path (U1-S5) carries the first real look, so U1's acceptance should
  include one point light.
- **R8 — Jobs have no arrival, and the rig has one tally (items 3, 4; Locked: starter route, "each job
  keeps its own zones and landing tally").** `Jobs.For` creates all jobs at storm start from the forecast
  total. `MachineRig.Tally` is a `readonly` single instance (`MachineRig.cs:48`) that `MachineTick.Run`
  splats into directly. Per-job tallies work only once U3's `LandingQueue.ApplyDue(grid, now, tally)`
  owns the splat, or with a Core change (settable tally, or swapping `Tally.Zones` + `Clear()` on job
  change). U4's `JobSession` must also set `MinutesLate` (and `DamageHits` from `StoneLandings`) before
  `SettleJob`, and copy `BrokenShearPins` back to `OwnedMachine`.
- **R9 — U3-S4 is out of step with Core (item 7).** `MachineDynamics.ClearClog` already exists (don't add
  `ClearChute`). Clear time is 6 s, 3 s with the tool (plan: "3 s, faster with the tool"). Pin replacement
  in Core data is `ShearPinMinutes = 6` (plan: 20 s game time). There's no pin inventory. The starter
  can't break pins, so pins are only testable on two-stage machines (ControllerTest swaps cover it).
- **R10 — The cord has no Core home yet (item 6; Locked: the corded starter has a real cord).**
  `Electric` isn't in `MachineStats`, and the engine model treats the WSnow18D like a gas engine with an
  infinite tank (it can stall, needs `Restart`). "A taut cord stops the machine" belongs in U2's
  `MachineMotion` blocking path as an extra constraint, not in Unity code. The outlet position must be
  derived from the Garage feature (no lot field).
- **R11 — CI graphics are unverified (item 8).** Batchmode under xvfb (no `-nographics` found) should let
  `ShaderUtil.ShaderHasError` and texture tests run, but the final command line wasn't seen. U1-S2's
  first CI log settles it. `Shader.Find` in a player build needs a shader reference (Always Included
  Shaders = ProjectSettings → LOCAL STEP); the build-smoke job won't catch a missing one.

## Questions for Dave

Only decisions the plan doesn't lock.

1. **Machine art location.** `main` already tracks the models in `unity/Assets/Art/Machines/` (~110 MB,
   plain git). (a) Move them to the gitignored `Art/Models/Machines/<roster id>/` and `git rm --cached`
   them, so CI stays grey-box as the plan says (history keeps the 110 MB). (b) Keep them tracked,
   preferably via Git LFS, and change the Locked decision, `.gitignore` and CLAUDE.md so CI builds with
   the real models. Recommendation: (a).
2. **Work lights.** Standard on every machine (drop `Accessory.LedLight`, or turn it into a brighter
   light-bar upgrade), or only with the $60 `LedLight` upgrade (then the starter works by streetlight and
   porch light until you buy one)?
3. **When can a job start?** Core has no arrival time. Options: any time during the storm; once the
   client's trigger depth (5 cm) is on the ground; or only after the snow stops.
4. **Deadline rule.** Core's "first deadline ≥ 1 h after the snow stops" sometimes gives the 07:00
   clients a whole extra day (storm ends 07:30 → due 07:00 tomorrow) while the 09:00 client is due that
   morning. Keep it, or make it "the next deadline after the snow stops, even if that's tight"?
5. **Shear pins.** In-storm replacement time: Core's 6 minutes (`ShearPinMinutes`) or the plan's 20 s of
   game time? And do you carry a limited pin supply bought in the shop, or is it unlimited with $12 per pin?
6. **Starter street seed.** The same starter street every new game (fixed seed), or a new city per game?

## Answers (Dave, Dec 7, 2026)

Locked into `PLAYABLE_PROMPT_PLAN.md` v1.2.

1. **(a)** Move the models to the gitignored `Art/Models/Machines/<roster id>/` and untrack them. CI stays
   grey-box. This has to happen before M1 (a Prerequisite now).
2. Every machine has stock work lights. `Accessory.LedLight` becomes a **brighter light-bar upgrade**
   (U4: Core data for both light levels, `MachineStats.HasLight` = the upgrade).
3. A job **opens when the client's trigger depth is on the ground** (from `Storm.SweBy(h)`, the same way
   `PlowTimes` finds its first pass). It can't be started before then.
4. **Keep** the deadline rule ("first deadline ≥ 1 h after the snow stops").
5. Pin replacement takes **20 s of game time** and uses up a pin from a **limited supply bought in the
   shop** (U3: `ShearPinMinutes` is replaced, and a pin count goes on `OwnedMachine`).
6. **New city per game**: `NewGame.Create` gets a fresh seed each new game. Tests keep fixed seeds.
