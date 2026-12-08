# Core simulation (phase C1)

Everything here is pure C# in `src/SnowSim.Core`, tested headless (`scripts/core-test.sh`). Unity
calls it; it never calls Unity. Numbers are tuning data and live next to the code that uses them.

## Snow

| Process | Model | Where |
|---|---|---|
| Snowfall | Water equivalent from the storm curve; new-snow density from air temperature (Hedstrom & Pomeroy 1998) plus a wind-packing term (CROCUS). Rain above +0.5 °C densifies existing snow. | `SnowFormulas.NewSnowDensity`, `SnowGrid.StepSnowfall` |
| Settling | Overburden compaction + destructive metamorphism (Anderson 1976). 20 cm of fresh snow loses ~⅓ of its depth in a day. | `SnowFormulas.SettlementRate` |
| Melt | Degree-day, faster on asphalt than lawn. | `SnowFormulas.MeltRate` |
| Packing | Snow under a contact pressure densifies toward 600 kg/m³: boots ~280, blower tires ~420 (packed, slick), tracks barely. | `SnowFormulas.CompactedDensity` |
| Slump | Angle-of-repose relaxation: powder ~35°, wet snow up to ~65°. Thrown piles settle into realistic cones; overhanging banks fall into your cleared path. | `SlumpKernel` |
| Drifting | Loose snow moves when wind beats a density-dependent threshold; flux ∝ excess³; lee shelter behind anything taller upwind. Driveways refill on windy nights; snow piles against fences. | `DriftKernel` |
| City plow | Plows the street on a schedule and leaves a dense (450 kg/m³) ridge across every driveway mouth. | `PlowPass`, `Storm.PlowTimes` |

## Machines

The ten roster machines (`MachineRoster` → `MachineCatalog`), each with power, mass, exit speed,
grip, chute and price. Per tick: the intake takes snow under the housing (up to 1.6× its height
collapses in; packed snow only partly breaks on paddle machines); the engine holds governed rpm
until the snow being fed exceeds its power, then lugs; snow the impeller can't keep up with backs
up in the housing; shoving on with a full housing chokes and stalls it. Wet snow near freezing
clogs the chute, worst when the engine is lugging. Wheels slip where tracks grip. Buried
newspapers, doormats and hoses jam paddles or snap shear pins.

Throw: quadratic-drag ballistics relative to the wind. Powder slows and drifts sideways; wet
clumps carry; a fat stream shields itself. Landing spreads over a Gaussian footprint and is
tallied by what it hit (lawn, street, neighbor, car).

| Machine | In-game throw (normal snow) | Published max |
|---|---|---|
| Westinghouse WSnow18D | 6.1 m | 25 ft (7.6 m) |
| Toro 38475 | 6.1 m | 25 ft |
| Ariens 920036 | 9.8 m | 40 ft |
| Toro 39961 | 12.0 m | 49 ft |
| Toro 38844 | 14.6 m | 60 ft |
| Honda HSS1332ATD | 13.6 m | 56 ft |
| Honda HSM1336i | 15.1 m | 62 ft |
| Ariens Mammoth (36") | 12.2 m | 50 ft |
| Trackless MT7 | 10.9 m | not published (45 ft assumed) |
| M-B MB4 | 36.6 m | 150 ft |

Upgrades per machine: engine, impeller, drive, chute (3 levels each) plus drift cutters, skid
shoes, chains, light, clean-out tool. Overdue service costs up to 15% power and clogs more.

## World

`CityGenerator.Generate(seed)`: suburban streets, hillside streets (graded, gravel, long
driveways), two main streets with storefront sidewalks, commercial lots with islands, poles and
staff cars, and the regional airport apron. Lots have houses, garages, single/double driveways,
aprons through the curb, front walks and stoops, foundation beds with shrubs, trees, mailboxes,
parked cars, side paths with gates, and buried hazards. Per job, every cell is must-clear,
throw-OK, throw-avoid (beds, shrubs) or no-throw (street, neighbors, public sidewalk, cars,
buildings). The fit trap: ride-ons can't do walks; wide walk-behinds don't fit garden gates;
paddle machines throw stones off gravel.

## Career

You start with the corded Westinghouse, $400 and three neighbors. Storms (six types, seeded
seasons of ~25, forecasts that sharpen as they approach) create jobs for clients whose trigger
depth is reached, due by their morning deadline. A job is graded from what's actually on the
ground: coverage, bare vs. slick, the plow ridge, snow in the road or on the neighbors, buried
cars, stone damage, lateness. Stars set pay, tips, fines, claims, satisfaction, churn and
referrals. Reputation is a running review score.

The company grows through tiers: Kid With a Blower → Neighborhood Pro → Route Operator (truck,
new neighborhoods, Main Street) → Small Business (crews, commercial bids) → Contractor → City's
Best (rank #1 against three rivals who already serve ~55% of the city). Costs: fuel, service,
shear pins, insurance that grows with clients, truck running costs, crew wages with a 4-hour
call-out, yard rent. Crews work their routes off-screen (`CrewSim`) with the same grading.

The five-season economy audit (`EconomyAuditTests`) plays a sensible strategy on three seeds and
must land: tier 1–2 after year one, tier ≥ 3 and 40+ clients by year five, never broke.

## What Unity has to do (next phases)

- ✅ **U1** Run the kernels as Burst jobs on `SnowGrid`'s own arrays (pinned zero-copy
  NativeArray views, not a mirror), with snowfall, settle/melt and commit lifted into kernels
  and a game clock + storm schedule driving them (`SnowWorld`).
- ✅ **U1** Render depth to a heightfield shader (`SnowSurfaceTexture` + `SnowSurfaceMesh` +
  `SnowSim/SnowSurface`), with falling snow and a SnowTest yard.
- Drive `MachineTick`'s sequence from a MonoBehaviour (U2; kinematic, from Core, not physics).
- Landing preview from `ThrowPlanner.Predict` (U3; drawn by the snow shader, not a decal).
- HUD for rpm, clog, housing, clock and deadlines (U2–U4); the career screens (route, shop,
  leads, bids, crew, ledger) (U5).
