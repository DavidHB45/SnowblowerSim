# Machines: Claude-built roster

There are no game-ready models of these machines to download, so Claude builds each one by script
in headless Blender, from Dave's photos and the published specs, with real branding (the game is
personal, not for release). The roster and its specs live in code:
`src/SnowSim.Core/Data/MachineRoster.cs`. Change the ladder there.

| Tier | Id (folder name) | Machine | Class / drive | Builder | Status |
|---|---|---|---|---|---|
| 1 | `westinghouse-wsnow18d` | Westinghouse WSnow18D | single-stage, push | single-stage | Built (Blowers_01-02_Unity.zip) |
| 2 | `toro-38475` | Toro 38475 | single-stage, push | single-stage | Built (Blowers_01-02_Unity.zip) |
| 3 | `ariens-920036` | Ariens 920036 | two-stage, wheels | two-stage | Waiting on photos |
| 4 | `toro-39961` | Toro 39961 | two-stage, wheels | two-stage | Waiting on photos |
| 5 | `toro-38844` | Toro 38844 | two-stage, wheels | two-stage | Waiting on photos |
| 6 | `honda-hss1332atd` | Honda HSS1332ATD | two-stage, tracks | two-stage + tracks | Waiting on photos |
| 7 | `honda-hsm1336i` | Honda HSM1336i | two-stage hybrid, tracks | two-stage + tracks | Waiting on photos |
| 8 | `ariens-mammoth-36` | Ariens Mammoth 850 with 36" head | ride-on, 4WD | ride-on | Waiting on photos |
| 9 | `trackless-mt7` | Trackless MT7 with ribbon blower | ride-on, 4WD | ride-on | Waiting on photos |
| 10 | `mb-equipment-mb4` | M-B Equipment MB4 | airport blower, 4WD | truck | Waiting on photos |

## How a machine gets built

1. Dave sends photos named per the photo checklist in the *Snow Sim Machine List* sheet
   (front, back, sides, 3/4 views, controls, chute, auger housing, decals, optional scale shot).
2. Claude builds it with the shared builder for its class, so parts are reused across machines:
   one single-stage builder, one two-stage builder, shared wheels, tracks, handles and chutes.
   Models don't need to be exact; matching silhouette, proportions, colors and branding is the bar.
3. Claude bakes PBR textures (2048 by default; 4096 only for a machine that needs close-ups),
   checks renders against the photos, and exports FBX + GLB + textures + a Unity README.
4. The build script goes in `art/machines/`. Dave imports the export into
   `unity/Assets/Art/Models/Machines/<id>/` (gitignored except the README).

## Pivot contract (every machine)

Same names and frame as the grey-box blower (`GreyBoxBlowerFactory`): root on the ground at the
housing rear-center, +Z forward, +Y up; `AugerPivot` spins about X, `ChutePivot` yaws about Y,
`DeflectorPivot` pitches about X, `ChuteExit` emits along +Z, `WheelL` / `WheelR` spin about X.
Tracked and ride-on machines add their own drive pivots; their README lists them.
