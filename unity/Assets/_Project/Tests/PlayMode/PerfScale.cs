using System;
using System.Globalization;

namespace SnowSim.Tests.PlayMode
{
    /// <summary>
    /// Perf-test ceiling multiplier (CLAUDE.md, P0 invariant): env SNOWSIM_PERF_SCALE, else the
    /// Unity arg -snowsimPerfScale (GameCI may not forward env), else 1. CI sets 4.
    /// </summary>
    public static class PerfScale
    {
        public const string EnvVar = "SNOWSIM_PERF_SCALE";
        public const string Arg = "-snowsimPerfScale";

        public static float Value => Resolve(Environment.GetEnvironmentVariable(EnvVar), Environment.GetCommandLineArgs());

        public static float Resolve(string env, string[] args)
        {
            if (TryParse(env, out float v)) return v;
            for (int i = 0; args != null && i < args.Length - 1; i++)
                if (string.Equals(args[i], Arg, StringComparison.OrdinalIgnoreCase) && TryParse(args[i + 1], out v))
                    return v;
            return 1f;
        }

        private static bool TryParse(string s, out float v) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0f;
    }
}
