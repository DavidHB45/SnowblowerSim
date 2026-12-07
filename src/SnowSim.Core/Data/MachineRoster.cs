using System.Collections.Generic;

namespace SnowSim.Core.Data
{
    /// <summary>
    /// Dave's 10-machine ladder, in unlock order. Real makes and models: the game is personal,
    /// not for release. Specs are the published ones (Dec 2026); Unity meshes are built by Claude
    /// from Dave's photos, one folder per <see cref="MachineRosterEntry.Id"/>.
    /// </summary>
    public static class MachineRoster
    {
        const float In = 0.0254f;
        const float Ft = 0.3048f;

        public static readonly IReadOnlyList<MachineRosterEntry> All = new[]
        {
            new MachineRosterEntry(1, "westinghouse-wsnow18d", "Westinghouse", "WSnow18D",
                MachineClass.SingleStage, MachineDrive.Push, 18 * In, 10 * In, 25 * Ft,
                "15 A corded electric (120 V)"),
            new MachineRosterEntry(2, "toro-38475", "Toro", "38475",
                MachineClass.SingleStage, MachineDrive.Push, 18 * In, 12 * In, 25 * Ft,
                "99 cc Toro OHV"),
            new MachineRosterEntry(3, "ariens-920036", "Ariens", "920036",
                MachineClass.TwoStage, MachineDrive.Wheels, 24 * In, 20 * In, 40 * Ft,
                "212 cc Ariens AX"),
            new MachineRosterEntry(4, "toro-39961", "Toro", "39961",
                MachineClass.TwoStage, MachineDrive.Wheels, 28 * In, 21 * In, 49 * Ft,
                "252 cc Toro OHV"),
            new MachineRosterEntry(5, "toro-38844", "Toro", "38844",
                MachineClass.TwoStage, MachineDrive.Wheels, 32 * In, 21.5f * In, 60 * Ft,
                "420 cc Toro OHV"),
            new MachineRosterEntry(6, "honda-hss1332atd", "Honda", "HSS1332ATD",
                MachineClass.TwoStage, MachineDrive.Tracks, 31.9f * In, 21.7f * In, 56 * Ft,
                "389 cc Honda GX390"),
            new MachineRosterEntry(7, "honda-hsm1336i", "Honda", "HSM1336i",
                MachineClass.TwoStage, MachineDrive.Tracks, 36 * In, 22.8f * In, 62 * Ft,
                "389 cc Honda iGX390 hybrid (engine runs the auger, electric motors drive the tracks)"),
            new MachineRosterEntry(8, "ariens-mammoth-36", "Ariens", "Mammoth 850 with 36 in blower",
                MachineClass.RideOn, MachineDrive.FourWheelDrive, 36 * In, null, 50 * Ft,
                "852 cc Kawasaki FX850V EFI, 28.5 hp"),
            new MachineRosterEntry(9, "trackless-mt7", "Trackless", "MT7 with ribbon blower",
                MachineClass.RideOn, MachineDrive.FourWheelDrive, 60 * In, 38 * In, null,
                "74 hp John Deere 4.5 L diesel"),
            new MachineRosterEntry(10, "mb-equipment-mb4", "M-B Equipment", "MB4",
                MachineClass.Airport, MachineDrive.FourWheelDrive, 102 * In, 58 * In, 150 * Ft,
                "500 hp diesel drive plus a separate blower engine"),
        };

        public static MachineRosterEntry Starter => All[0];

        /// <summary>Returns the entry with this id, or null.</summary>
        public static MachineRosterEntry? Find(string id)
        {
            foreach (var m in All)
                if (m.Id == id) return m;
            return null;
        }
    }
}
