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
