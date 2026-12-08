# U0 recon, part 3: Time and the starter route (items 4–5)

The numbers below come from a throwaway probe (scratchpad only, not committed). It called
`NewGame.Create`, `Rasterizer.JobWindow`/`Rasterize` and `Season.Generate` from the built
`SnowSim.Core.dll` on seeds 1, 42, 2026, 7 and 12345.

## Item 4 — How hours flow

All storm time is **hours from the storm's start** (float). The clock of day is `Storm.StartClock + h`.
- **Storm placement**: `Storm.StartDay` (season day) + `StartClock` (local hour 0–24) `Storm.cs:18-19`.
  `StormGenerator.Make` rolls `StartClock = Range(14, 26) % 24` → **14:00 to 02:00** `StormGenerator.cs:30`;
  duration 3–24 h by type `:33-38`.
- **Weather at hour h**: `PrecipRate(h)` mm/h triangle `Storm.cs:34-39` (StormRunner divides by 3600 →
  kg/m²/s, `StormRunner.cs:36`); `TempAt(h)` linear start→end `:51`; `WindAt(h)` with gust
  `sin(2.7 h + Id)`; it drops to 40% after `DurationH + 3` `:54-59`. `PlowTimes()` → hours: first when
  5 cm is down, then every 3.5 h while snowing, plus cleanup at `DurationH + 1.5` `:68-79`.
- **StormRunner** keeps its own `Hours` `StormRunner.cs:18` and plows when `PlowTimes[n] <= Hours` `:43`.
  Its only time input is `Advance(dtHours)`, so a game clock maps 1:1: `dtHours = realDt × 10 / 3600`.
  At 10× and 60 fps, a frame is 0.17 game-seconds, so drift's 300 s sub-step (`:39`) gives 1 sub-step,
  and "≤ 0.25 h steps" (`:30`) holds trivially.
- **Job "arrival"**: there is **no arrival time**. `Jobs.For(storm, clients)` `Jobs.cs:36-47` makes a job
  for every active client whose `TriggerCm` (`Client.cs:25`, default 5 cm) is ≤ the storm's **forecast
  total** `TotalDepthM` (`Storm.cs:62`), up front, before any snow falls. Nothing says when a job opens
  (e.g. "when 5 cm is on the ground"). The game decides that; U4's `JobSession` can open a job when
  `SweBy(h)` reaches the trigger, a cheap formula (`Storm.cs:42-49`).
- **Deadline**: `Job.DeadlineH` (hours from storm start) `Jobs.cs:15`, from
  `Jobs.DeadlineHours(storm, client.DeadlineClock)` `:27-33`: the first `DeadlineClock` that is ≥ 1 h
  after the snow stops. `Client.DeadlineClock` (local hour) `Client.cs:27`.
- **Finishing**: `SettleJob(…, finishedH, …)` only stores `job.FinishedH` `Settlement.cs:63`. Lateness
  enters grading through `JobMeasure.MinutesLate` (`JobMeasure.cs:26`, `Grading.cs:55, 68`), which the
  **caller must set**: `m.MinutesLate = Jobs.MinutesLate(finishedH, job.DeadlineH)` (`Jobs.cs:49`;
  `CrewSim.cs:61` is the model). `JobMeasure.From` leaves it 0, and also `DamageHits` and
  `UnreachableFraction`.
- **CloseStorm** uses no hours except to advance the calendar:
  `Calendar.AdvanceTo(co, StartDay + 1 + (int)((StartClock + DurationH) / 24))` `Settlement.cs:94`.
  `crewHours` is only for wages `:86`.
- **Conclusion**: the compressed game clock only has to produce "storm hours". `Storm`, `StormRunner`,
  `Jobs` and `Settlement` all take hours as plain floats. Nothing reads wall time. `Jobs.Clock(storm, h)`
  `Jobs.cs:52` formats the HUD clock (it allocates a string, so it shouldn't run every frame).

## Item 5 — Starter route

- **District and lots**: `NewGame.Create` uses `co.City.Districts[0]` `NewGame.cs:24` = **"Maple Heights",
  Suburban, 8 lots per side** `CityGenerator.cs:16`, and lot **indices 1, 2, 3** `NewGame.cs:26-29`.
  Lots are generated +Y side first, left to right (`DistrictGenerator.cs:23-33`, ids from 1), so the
  clients are **lot ids 2, 3, 4, consecutive on the +Y side, sharing lot lines** (seed 1: x 21.9–41.7,
  41.7–60.4, 60.4–79.6). Addresses "104 / 108 / 112 <street>". Every seed tried gave the same pattern.
- **Package**: `ServicePackage.Driveway` for all three `NewGame.cs:33` (driveway + apron MustClear;
  walks and stoop ThrowAvoid, `ZoneMap.cs:28-35`). Per-push. **Deadlines 07:00, 09:00 (index 2 = lot 3),
  07:00** `NewGame.cs:35`. Trigger 5 cm (default).
- **Union window**: the union of the three `JobWindow`s (4 m side margin, down to the street centerline
  −1 m, `Rasterizer.cs:47-58`) measured **58–66 m × 43–45 m = 583–665 × 428–446 cells = 0.25–0.29 M
  cells** at 0.10 m (seed 1: 657 × 446). The window holds the +Y curb, the park strip, the sidewalk and
  half the street plus 1 m, so `PlowPass` puts the windrow on the +Y edge only (`PlowPass.cs:38-39`).
- **House and garage front**: there's **no lot field for the garage front**. It can be derived two ways:
  (a) the lot's `Feature` with `Kind == Garage`: front edge = `Rect.MinY` for +Y lots (built at
  `LotBuilder.cs:55`; seed 1: y 14.6–15.7 m), x-span = the garage door; or (b)
  `StreetHalfWidth + Lot.DrivewayLength` (`LotBuilder.cs:66`) with the driveway x-span from the
  `Driveway` feature. For the cord outlet, use the garage front edge beside the driveway, on the house
  side (`garageLeft` isn't stored; derive it from House vs Garage feature x). **Porch light**:
  `Lot.DoorPosition` **exists** (`Layout.cs:38`, set at `LotBuilder.Details.cs:14` = house front face
  `hy0`; mirrored for −Y lots `LotBuilder.cs:92`).
- **Streetlights**: residential districts have **no poles**. `FeatureKind.LightPole` (`Types.cs:13`) is
  placed only downtown (`DistrictGenerator.Town.cs:43`, 40% of storefronts, at curb + 0.3–0.6 m) and in
  commercial lots (`DistrictGenerator.Commercial.cs:52`, every 15 m on islands). For Maple Heights: curb
  at y 4.50–4.65, park strip 4.65–6.15, sidewalk 6.15–7.65 (`StreetStyle.cs:6-11, 36`). A pole line in
  the park strip (y ≈ 5.4) at even spacing, skipping aprons (driveway x-span) and mailboxes (curb + 0.4 m,
  beside the driveway, `LotBuilder.Details.cs:54-55`), needs a new `StreetLights` placement in Core.
  Street length is ~145–160 m. Poles should be `Solid` features so they rasterize (`ZoneMap` already
  makes them NoThrow `:51`).
- **Night**: over 625 storms (5 seeds × 5 seasons), **72% start between 17:00 and 07:00, 93% are mostly
  in the dark (17–07), and in 67% the snow stops in the dark.** Jobs come due at 07:00 or 09:00 on the
  first morning ≥ 1 h after the snow stops. Seed 1 season 0: storms start 20:12–23:24, and most deadlines
  fall 31.6–35 h after the start. A quirk of the 1 h rule: storm 2 (20:12 + 11.3 h, ends 07:30) is due
  09:00 that morning for lot 3 (12.8 h) but 07:00 **the next day** for lots 2 and 4 (34.8 h). So nearly every
  first storm is played mostly or entirely at night. The lighting decision is load-bearing.
