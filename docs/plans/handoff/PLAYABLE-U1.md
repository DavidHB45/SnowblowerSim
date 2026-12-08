# Handoff: U1, snow on screen

**Goal:** the C1 snow sim runs as Burst jobs on the grid's own arrays and shows on screen in a
SnowTest yard with falling snow. Branch `feature/u1-snow`. The invariants are in CLAUDE.md under "U1: snow on screen".

## Steps done
- S0 `0356947`: superseded `Art/Machines/` exports were ignored. The `git rm` was already on main (54a7a51).
- S1 `f798175`: Core kernels (snowfall, settle, commit, slump TanRepose), SnowCell, TimeScale, GameClock and StormSchedule; StormRunner now runs on the schedule. KernelBitIdentityTests shows Core is bit-identical to a frozen copy of the C1 loops.
- S2 `a896855`: PinnedGrid (GCHandle zero-copy views), SnowJobs and SnowSteps; SnowJobsTests checks results within 1e-5 and that mass is conserved.
- S3 `684bfef`: SnowWorld frame order, OnMainThreadTick, AssertNoJobsRunning and MainThreadGrid.
- S4 `63b3f88`: RGBAHalf height texture, packed by a Burst job, and the `_SnowSim_*` globals.
- S5 `fd9adcd`: 64² chunk surface mesh and the `SnowSim/SnowSurface` shader (4 passes); Always Included Shaders is enforced by a test.
- S6: Bootstrap.Register (R4); SnowTest yard (driveway, lawn, curb, car, slope, looping storm); orbit camera; Snowfall particles; P/[/]/O/N keys; SnowPerfTests; GridRaycast and SnowPiles in Core.

## Decisions
- **Pinned grid shipped**, with no mirror or fallback. Views are never disposed, and the grid is unpinned last.
- **Surface vertices sit on cell centres**, not cell corners, so the texture and mesh agree texel-for-vertex. This departs from the Locked wording.
- Burst jobs match Core within ≤ 1e-5 × max(1, |v|), not bit-for-bit, because Burst uses double math.
- **Perf** (Editor, 200 × 200 grid): the worst frame has a median of 2.83 ms; a slump-only frame takes 1.15 ms. A route-sized grid would put slump near 8 ms per frame, so U4 should budget slump passes (R3).

## Open failures
- **CI has never run Unity:** the unity-tests job exits in about 2 s, which points to missing or invalid `UNITY_LICENSE` / `UNITY_EMAIL` / `UNITY_PASSWORD` secrets. Every gate instead ran EditMode 18/18 and PlayMode 7/7 in Dave's Editor through unityMCP.
- **R11 (does the CI runner have graphics?)** is unknown until CI runs. ShaderCompileTests will tell.
- **No PR yet:** `gh` is not installed. Open it at https://github.com/DavidHB45/SnowblowerSim/pull/new/feature/u1-snow

## Next
- Dave: fix the CI secrets, open the PR, and do the A3 visual check (`-mode=SnowTest` or F9). Then merge.
- U2: drive the blower (MachineTick from a MonoBehaviour, kinematic).
