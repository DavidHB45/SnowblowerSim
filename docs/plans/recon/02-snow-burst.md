# U0 recon, part 2: Burst, pinned arrays, main-thread Core (items 1–3)

How things were checked: Core source read line by line. Engine APIs looked up in the installed
Editor's own docs, `…/6000.6.12f1/Editor/Data/Managed/UnityEngine/UnityEngine.CoreModule.xml` (cited as
`CoreModule.xml:<line>`). Package sources were read in `unity/Library/PackageCache/`. The Burst manual
isn't installed (the 2.0.0 package is a shim with no docs), so Burst language rules below come from
Burst 1.8 documentation and are marked *(Burst manual, not verified offline)*. Nothing was compiled
in Unity. U1-S2's CI run is the proof.

## Item 1 — Burst-readiness

**`SlumpKernel`** (`Core/Snow/SlumpKernel.cs`): static, no allocations, no exceptions, no strings,
no statics except `const Relax` `:17`. `Neighbor` uses a `switch` `:84`. `out float` params `:58`.
It calls `M.Tan` (→ `System.Math.Tan(double)`) **five times per cell in `Apply`** (`TanRepose` `:30`
via `:65` and `:73` ×4) and once in `OutflowScale` `:40`. Not a rejection, just a cost (see Risks, R3).
**Nothing Burst rejects.**

**`DriftKernel`** (`Core/Snow/DriftKernel.cs`): static, only `const` fields `:16-21`, `Float2` by value,
`out` params, private static helpers `Blocked` `:59`, `Upwind` `:83`. `Float2.Length` → `System.Math.Sqrt`.
**Nothing Burst rejects.**

**`SnowFormulas`** (`Core/Snow/SnowFormulas.cs`): static, `const` only, documented Burst-safe `:7`.
Uses `M.Exp`, `M.Sqrt`, `M.Pow`, `M.InvLerp`, `M.Clamp`. **Nothing Burst rejects.**

**`M`** (`Core/Math/M.cs`): every function wraps `System.Math` on doubles (`Sqrt` `:33`, `Exp` `:35`,
`Pow` `:37`, `Sin/Cos/Tan` `:39-43`, `Atan2` `:45`), and `SnowGrid.WorldToCell` uses
`System.Math.Floor` (`SnowGrid.cs:77`). Burst maps these `System.Math` methods to its intrinsics
*(Burst manual, not verified offline)*. Two cautions: (a) the work is done in **double** precision
(slower than `math.exp` on floats); (b) Burst's double `exp/pow/tan` aren't guaranteed to match
CoreCLR/Mono to the last bit, and `FloatMode.Fast` can reorder sums. So Burst vs Core is
"≤ 1e-5", **never bit-identical**. U1-S2's tolerance already allows for that. U1-S1's
bit-identical test is Core vs Core (dotnet), which is fine. Keep the jobs on the default
`FloatMode`/`FloatPrecision.Standard`.

**`Float2`/`Float3`** (`Core/Math/Float3.cs`): sequential blittable structs ✅. `static readonly`
`Zero`/`Up` `:19, :60-61` are readonly blittable statics (Burst allows those). `ToString()` with string
interpolation `:48, :90` is managed but only compiled if it's called; the kernels never call it.

**Inline loops that must be lifted in U1-S1** (they can't run in a job as they are, because they're
instance methods on a managed class):
- `StepSnowfall` (`SnowGrid.Step.cs:12-24`) calls `this.AddSnow` `:21` and writes `Swe[]`/`Depth[]`
  fields. The math (`SnowFraction`, `NewSnowDensity`, `M.Max/Min`) is Burst-safe. It lifts to
  `SnowfallKernel.Apply(Span<float> swe, Span<float> depth, i, snow, rain, rho)`.
- `StepSettleAndMelt` (`:27-43`) calls `this.Density(i)` `:33`, `this.RemoveSnow` `:41` and static
  `SurfaceHeat(Surface[i])` `:40` (a `switch`, Burst-safe). It lifts to `SettleKernel.Apply` with
  `ReadOnlySpan<byte> surface` plus inlined `RemoveSnow` math (`SnowGrid.cs:90-99`).
- `Commit` (`:95-104`) is private but pure math over four arrays: it lifts as-is to `CommitKernel.Apply`.
- `StepSlump`/`StepDrift` themselves loop over `this` arrays and internal scratch arrays. Only the
  kernels go into jobs, so these loops just stay as the reference.

No exceptions, `try`, `new` of reference types, LINQ, virtual or interface calls, or `in`/`ref` struct
traps were found in any of the code above. The only `in` params on the Burst path are in machine code
(`in MachineStats`), which Burst handles *(Burst manual)*.

**Spans from NativeArrays** — the APIs exist in 6000.6 as **engine** APIs (`UnityEngine.CoreModule`,
namespace `Unity.Collections`), not in the Collections 6.6 package:
- `NativeArray<T>.AsReadOnlySpan()` `CoreModule.xml:64955`
- `NativeArray<T>.AsSpan()` `CoreModule.xml:64963` ("read-write")
- `NativeArray<T>.ReadOnly.AsReadOnlySpan()` `CoreModule.xml:65263`

The Collections 6.6 package builds its own spans the same way (`FixedList.gen.cs:170-176`,
`new Span<T>(ptr, len)`), and its CHANGELOG `:43` adds Span support to `NativeList`/`UnsafeList`.
`Span<T>`/`ReadOnlySpan<T>` are supported inside Burst code but not as Burst function-pointer
entry-point parameters *(Burst manual)*. Jobs build the spans **inside `Execute`** and pass them to the
kernels, so that limit doesn't apply. A job field marked `[ReadOnly]` should use `AsReadOnlySpan()`:
whether `AsSpan()` throws on a read-only array under the safety system was not verifiable offline
(the IL wasn't inspected), so U1-S2 should just not do it.

## Item 2 — Pinned arrays

Present in 6000.6's CoreModule (so it compiles against these signatures; not compile-tested):
- `NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(void* ptr, int length, Allocator)` `CoreModule.xml:64309`
- **new overload** `ConvertExistingDataToNativeArray<T>(Span<T> data, Allocator)` `CoreModule.xml:64320`
- `NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref NativeArray<T>, AtomicSafetyHandle)` (listed in the same XML)
- `AtomicSafetyHandle.Create()`, `.Release(handle)`, `.CheckDeallocateAndThrow(handle)` (same XML)
- Pinning: `System.Runtime.InteropServices.GCHandle.Alloc(arr, GCHandleType.Pinned)` +
  `AddrOfPinnedObject()`, or Unity's own `UnsafeUtility.PinGCArrayAndGetDataAddress(Array, out ulong)`
  `CoreModule.xml:64814` / `UnsafeUtility.ReleaseGCObject(ulong)` `:64855`.

What the Editor safety system needs (inside `#if ENABLE_UNITY_COLLECTIONS_CHECKS`): one handle per view
(`AtomicSafetyHandle.Create()`), attached with `SetAtomicSafetyHandle(ref view, h)`, released with
`CheckDeallocateAndThrow` + `Release` in `PinnedGrid.Dispose` after every job is completed. Create the
views with `Allocator.None` and never call `NativeArray.Dispose()` on them (they don't own the memory).
Free the pin last. Needs `allowUnsafeCode: true` on `SnowSim.Snow` (pointer from `AddrOfPinnedObject`).
The Span overload doesn't remove the need to pin: a span over a managed array is GC-movable.
Seven arrays to pin per grid (`Swe, Depth, Ground, Solid, Surface, Feature, Lot`); jobs need the first
five. `ScratchA–D` are internal and not needed (jobs own scratch `NativeArray`s).

**Fallback (span view in Core)**: a `ref struct SnowGridView` over `Span`s, with `SnowGrid` keeping
the reference arrays. It would touch the **10 Core files whose APIs take `SnowGrid`**:
`JobMeasure.cs:38`, `IntakeSweep.cs:40,95`, `BotOperator.cs:20,67`, `MachineTick.cs:17,58,96,105,111,117,124`,
`StormRunner.cs:21`, `ThrowPlanner.cs:15,18,30,50,71`, `Deposition.cs:36,78,87`, `PlowPass.cs:18,48,60`,
`Rasterizer.cs:61` (+ `Rasterize` returns a `SnowGrid`), `ZoneMap.cs:55`. A cheaper fallback with no Core
API change: Unity owns `NativeArray`s and copies `Swe`/`Depth` in and out around each main-thread
window (`NativeArray.Copy` / `CopyFrom(T[])`). At the starter route's ~0.29 M cells that's
2 arrays × 1.2 MB each way per frame.

## Item 3 — Main-thread Core per tick

| Call | Cells touched | Per-tick allocations |
|---|---|---|
| `IntakeSweep.Sweep` `IntakeSweep.cs:40` | Bounded: housing box + 0.2 m ahead (`Bounds` `:46, :95-106`), two passes `:50` | none (`SweepResult` struct) |
| `Deposition.Splat` `Deposition.cs:36` | Bounded: ±2.5σ box. Pass 1 spans the **unclipped** box `:52-58`, pass 2 the clipped box `:70-75` | none |
| `PackUnderfoot` `MachineTick.cs:96` | 2–3 single cells | none |
| `ThrowPlanner.Predict` `ThrowPlanner.cs:18` | 1 cell (`GroundAt`) + `Ballistics.Simulate` ≤ 1200 steps (`Ballistics.cs:12-13`) | none |
| `MachineTick.CheckHazards` `:82` | none (`foreach` over `List<HazardSite>` = struct enumerator) | none |
| `MachineTick.ThrowSnow` stones `:75` | — | `StoneLandings.Add`: amortized `List` growth (rare, 20% of gravel throws) |
| `ThrowPlanner.BestAim` `:71` | 21 × 3 = 63 `Predict`s + `Score`s | **`float[] pitches` per call** `:80` |
| `MachineDynamics.SteadyRpm` | — (≤ 31 iterations `MachineDynamics.cs:105`) | none |

Whole-grid loops that would happen if called per tick: `PlowPass.Apply` (every column `PlowPass.cs:21-34`),
`JobMeasure.From` (`JobMeasure.cs:40`), `ZoneMap.Build` (allocates `new byte[g.Count]` `ZoneMap.cs:57`),
`Rasterizer.Area`. They're fine once per plow pass, job or setup, but they don't belong in the per-frame
loop. No closures or LINQ in any per-tick path.
