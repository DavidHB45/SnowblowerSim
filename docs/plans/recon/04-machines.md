# U0 recon, part 4: Electric machines, clogs and shear pins (items 6–7)

## Item 6 — Electric machines

- **Field**: `MachineSpec.Electric` (`bool`, `Core/Machine/MachineSpec.cs:18`, doc: "Corded electric: no fuel,
  no engine stall from flooding, just a cord to manage"). Only the WSnow18D sets it
  (`Core/Data/MachineCatalog.cs:18`). `HybridDrive` `:20` is a different thing (MB4 track motors).
- **`MachineStats` has no `Electric` field** (`MachineStats.cs:10-49`; `SpecResolver.Resolve` `:54-103`
  doesn't copy it). Burst-side or tick code that needs it must read `rig.Spec.Electric` (main thread),
  or U4 adds it to `MachineStats`.
- **The engine model doesn't branch on it.** `grep Electric` over Core finds only the field and the
  catalog entry. Electric-ness is faked with data: `FuelTankL = 1e6f, Bsfc = 0f` (`MachineCatalog.cs:23`),
  so `FuelRate` = 0 (`MachineDynamics.Step.cs:93`) and the tank never empties (`:63-65`). Everything
  else is the same as gas: governed rpm, lugging (`SteadyRpm` `MachineDynamics.cs:103`), **stalls when
  choked** (`MachineDynamics.Step.cs:37-47`), `Restart` (`:103-109`), jam → `EngineOn = false`
  (`Hazards.cs:66-70`). The spec's doc comment says "no engine stall from flooding", but there's no
  flooding model at all, so nothing contradicts it in code.
- **Fuel cost**: `Settlement.SettleJob` picks diesel price when `Bsfc < 0.3` (`Settlement.cs:39`). With
  `Bsfc = 0` the WSnow18D is priced as **diesel**, but `fuelL` will be ~0, so the charge is ~0. It's harmless,
  just odd.
- **Cord**: nothing in Core yet. There's no outlet, cord length, tension or cut. The closest thing:
  `HazardKind.ExtensionCord` (`Hazards.cs:7`), a *buried* cord the intake can strike (80% jam,
  `Hazards.cs:45`; placed 4% of the time near the garage, `LotBuilder.Details.cs:86`). U4's `CordModel`
  is new code. Note the naming overlap with the player's own cord.

## Item 7 — Clogs and shear pins

- **State** (`MachineState`, blittable, `Core/Machine/MachineDynamics.cs:8-24`):
  `float Clog` 0..1 `:14` (at 1 nothing leaves the chute, `MachineDynamics.Step.cs:51`; intake space = 0,
  `:112-113`); `byte BrokenShearPins` 0–2 `:19`. Also `HousingKg` `:16`, `EngineOn` `:10`.
- **Clog build-up**: `ClogRate` `MachineDynamics.Step.cs:82-90` (wet snow −2…+0.5 °C × density 200–380,
  worse when the stream is slow); self-clears at 0.05/s when idle at > 0.9 rpm `:88`. A jam (hazard) sets
  `Clog = 1` and stops the engine `Hazards.cs:66-70`.
- **Clear the chute — exists**: `MachineDynamics.ClearClog(ref MachineState, in MachineStats, bool intakeEngaged, float dt)`
  `MachineDynamics.Step.cs:96-101`. It refuses while the bail is held and drains `Clog` at
  `1 / ClogClearTime` per second. It doesn't require the engine off. Used by the bot
  (`BotOperator.cs:42, 69`). **So U3-S4's "add MachineDynamics.ClearChute if it doesn't exist" isn't
  needed: use `ClearClog`.** The plan's "engine off or bail released" matches its bail check; "engine off"
  isn't enforced.
- **Clean-out tool**: `Accessory.CleanOutTool = 16` (`Upgrades.cs:21`, $15 `:88`) →
  `MachineStats.ClogClearTime` = **3 s with the tool, 6 s without** (`MachineStats.cs:40, 95`). The plan's
  "C, 3 s, faster with the tool" should read "6 s, 3 s with the tool" to match Core.
- **Shear pins — no in-storm repair method.** A strike breaks one (`Hazards.Strike` `:53-60`,
  `Hazards.Apply` `:71-73`; auger machines only, `ShearPinChance` returns 0 for SingleStage `:25`). Effect:
  that auger half feeds at 30% (`IntakeSweep.AugerFactor` `:88-93`, left half first). The only reset is
  **between storms at service**: `Company.ServiceMachine(OwnedMachine)` charges
  `ServiceCost + BrokenShearPins × VehicleCatalog.ShearPinCost` under `LedgerCategory.Service` and zeroes
  them (`Career/Company.Shop.cs:35-42`). The career fleet keeps its own copy:
  `OwnedMachine.BrokenShearPins` (`Career/Fleet.cs:16`). Constants in `VehicleCatalog`: `ShearPinCost = 12f`
  `Fleet.cs:57`, **`ShearPinMinutes = 6f`** `Fleet.cs:58` (the plan says 20 s game time; Core data says
  6 min). `LedgerCategory.ShearPins` exists (`Ledger.cs:8`) but nothing charges to it. There's no pin
  inventory: "uses a pin" needs a new field. U3-S4 needs a new pure method (e.g.
  `MachineDynamics.ReplacePin(ref MachineState)` + a charge to `LedgerCategory.ShearPins`). The
  rig's `MachineState.BrokenShearPins` must also be copied back to `OwnedMachine` after a job
  (nothing in Core does that today).
- **The starter can't break pins**: the WSnow18D is `SingleStage` → `ShearPinChance = 0`. It can only
  jam/clog. Pins first matter at the Ariens 920036 (roster tier 3, the first two-stage).
