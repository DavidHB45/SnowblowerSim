using System.Runtime.CompilerServices;

namespace SnowSim.Core.Maths
{
    /// <summary>Float math helpers over System.Math. Burst-safe: no allocations, no exceptions.</summary>
    public static class M
    {
        public const float Pi = 3.14159265f;
        public const float Deg2Rad = Pi / 180f;
        public const float G = 9.81f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Max(float a, float b) => a > b ? a : b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Min(float a, float b) => a < b ? a : b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Max(int a, int b) => a > b ? a : b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Min(int a, int b) => a < b ? a : b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Abs(float a) => a < 0f ? -a : a;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float InvLerp(float a, float b, float v) => b == a ? 0f : Clamp01((v - a) / (b - a));
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sqrt(float a) => a <= 0f ? 0f : (float)System.Math.Sqrt(a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Exp(float a) => (float)System.Math.Exp(a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Pow(float a, float b) => a <= 0f ? 0f : (float)System.Math.Pow(a, b);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sin(float a) => (float)System.Math.Sin(a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Cos(float a) => (float)System.Math.Cos(a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Tan(float a) => (float)System.Math.Tan(a);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Atan2(float y, float x) => (float)System.Math.Atan2(y, x);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float SmoothStep(float a, float b, float v) { float t = InvLerp(a, b, v); return t * t * (3f - 2f * t); }

        /// <summary>Rotate a 2D vector (x right, y forward) by angle radians counter-clockwise.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Float2 Rotate(Float2 v, float angle)
        {
            float c = Cos(angle), s = Sin(angle);
            return new Float2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
