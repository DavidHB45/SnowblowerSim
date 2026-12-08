using System;
using System.Runtime.InteropServices;
using SnowSim.Core.Snow;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace SnowSim.Snow
{
    /// <summary>
    /// Zero-copy NativeArray views over a Core <see cref="SnowGrid"/>'s managed arrays, so Burst
    /// jobs and main-thread Core share one copy of the snow (Locked decision; U0 R2).
    /// The arrays are pinned for the PinnedGrid's lifetime. Views are Allocator.None: they never
    /// own memory, are never Dispose()d, and carry their own AtomicSafetyHandle in the Editor and
    /// dev builds. Dispose releases the safety handles, frees the scratch arrays and unpins last.
    /// Main-thread Core writes through the managed arrays are invisible to the safety system:
    /// callers must complete every job first (SnowWorld asserts it).
    /// </summary>
    public sealed unsafe class PinnedGrid : IDisposable
    {
        public readonly SnowGrid Grid;
        public readonly int Width, Height, Count;
        public readonly float CellSize;

        // Views over the grid (read-write: Swe, Depth; read-only for jobs: Ground, Solid, Surface).
        public NativeArray<float> Swe, Depth, Ground;
        public NativeArray<byte> Solid, Surface;

        // Job scratch (owned, persistent).
        public NativeArray<float> Tan, Scale, Qx, Qy, DSwe, DDepth;

        private readonly GCHandle[] _pins = new GCHandle[5];
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        private readonly AtomicSafetyHandle[] _safety = new AtomicSafetyHandle[5];
#endif
        public bool IsDisposed { get; private set; }

        public PinnedGrid(SnowGrid grid)
        {
            Grid = grid;
            Width = grid.Width;
            Height = grid.Height;
            Count = grid.Count;
            CellSize = grid.CellSize;
            Swe = View(grid.Swe, 0);
            Depth = View(grid.Depth, 1);
            Ground = View(grid.Ground, 2);
            Solid = View(grid.Solid, 3);
            Surface = View(grid.Surface, 4);
            Tan = Scratch();
            Scale = Scratch();
            Qx = Scratch();
            Qy = Scratch();
            DSwe = Scratch();
            DDepth = Scratch();
        }

        private NativeArray<T> View<T>(T[] array, int slot) where T : unmanaged
        {
            _pins[slot] = GCHandle.Alloc(array, GCHandleType.Pinned);
            void* ptr = (void*)_pins[slot].AddrOfPinnedObject();
            var view = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(ptr, array.Length, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            _safety[slot] = AtomicSafetyHandle.Create();
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref view, _safety[slot]);
#endif
            return view;
        }

        private NativeArray<float> Scratch() =>
            new NativeArray<float>(Count, Allocator.Persistent, NativeArrayOptions.ClearMemory);

        /// <summary>Call only after every job using this grid has completed.</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            for (int k = 0; k < _safety.Length; k++)
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(_safety[k]);
                AtomicSafetyHandle.Release(_safety[k]);
            }
#endif
            DisposeScratch(ref Tan);
            DisposeScratch(ref Scale);
            DisposeScratch(ref Qx);
            DisposeScratch(ref Qy);
            DisposeScratch(ref DSwe);
            DisposeScratch(ref DDepth);
            // Views are dropped, never disposed (they don't own the memory); unpin last.
            Swe = default;
            Depth = default;
            Ground = default;
            Solid = default;
            Surface = default;
            for (int k = 0; k < _pins.Length; k++) if (_pins[k].IsAllocated) _pins[k].Free();
        }

        private static void DisposeScratch(ref NativeArray<float> a)
        {
            if (a.IsCreated) a.Dispose();
            a = default;
        }
    }
}
