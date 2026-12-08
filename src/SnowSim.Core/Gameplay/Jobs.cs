using System.Collections.Generic;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;

namespace SnowSim.Core.Gameplay
{
    public enum JobState : byte { Pending, Done, Missed }

    /// <summary>One client's service for one storm.</summary>
    public sealed class Job
    {
        public Client Client = null!;
        public Storm Storm = null!;
        /// <summary>Deadline in hours from the storm's start.</summary>
        public float DeadlineH;
        public JobState State;
        public JobGrade Grade;
        public float FinishedH;
    }

    public static class Jobs
    {
        /// <summary>
        /// Hours from storm start to the client's deadline: their deadline hour on the first
        /// morning that leaves at least an hour after the snow stops.
        /// </summary>
        public static float DeadlineHours(Storm s, float deadlineClock)
        {
            float t = deadlineClock - s.StartClock;
            while (t < 0f) t += 24f;
            while (t < s.DurationH + 1f) t += 24f;
            return t;
        }

        /// <summary>Jobs this storm creates: every active client whose trigger depth was reached.</summary>
        public static List<Job> For(Storm s, IEnumerable<Client> clients)
        {
            var list = new List<Job>();
            float cm = s.TotalDepthM * 100f;
            foreach (var c in clients)
            {
                if (!c.Active || cm < c.TriggerCm) continue;
                list.Add(new Job { Client = c, Storm = s, DeadlineH = DeadlineHours(s, c.DeadlineClock) });
            }
            list.Sort((a, b) => a.DeadlineH.CompareTo(b.DeadlineH));
            return list;
        }

        public static float MinutesLate(float finishedH, float deadlineH) => M.Max(0f, (finishedH - deadlineH) * 60f);

        /// <summary>Clock string for a storm-relative hour, e.g. "06:45".</summary>
        public static string Clock(Storm s, float hoursFromStart)
        {
            float h = (s.StartClock + hoursFromStart) % 24f;
            int hh = (int)h, mm = (int)((h - hh) * 60f);
            return $"{hh:00}:{mm:00}";
        }
    }
}
