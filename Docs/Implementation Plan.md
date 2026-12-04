# SeekingForJade — Implementation Plan & Roadmap

## Milestone 1: Core Physics & Cutting Prototype ✅
- [x] Procedural icosphere deformed rock generator with non-uniform silhouettes.
- [x] Dynamic runtime 3D mesh plane slicer (`MeshSlicer.cs`).
- [x] Custom URP Jade SSS internal shader with procedural grain and veins.
- [x] Multi-spectrum inspection flashlight (`InspectionFlashlight.cs`).
- [x] Tier 1 Throw & Smash mechanic with impact detection and crude break penalty (`RockImpactBreaker.cs`).
- [x] Tier 3 Workshop cutting drop saw station with blade animation and audio (`CuttingSawStation.cs`).
- [x] Free rock foraging quarry with cooldown (`MiningPile.cs`).
- [x] NPC trader with buy catalog and appraisal scale selling (`JadeTraderNPC.cs`, `PlayerWallet.cs`).
- [x] Visual overhaul: dark slate workshop floor, industrial blade guard/hub, stable rock placement.

## Milestone 2: Low-Poly Visual Overhaul & Rock Diversity ✅
- [x] Faceted low-poly procedural environment (*How to Fish* aesthetic) via `LowPolyMeshGenerator.cs`.
- [x] Watertight procedural mesh topology: pre-deformed vertices eliminating gaps/tears on quarry outcrop and boulders.
- [x] Conifer pine trees, leafy deciduous trees, rolling hill perimeter, and winding dirt paths.
- [x] Rustic timber workshop shelter with warm hanging brass lantern.
- [x] 4 distinct authentic boulder varieties: Hpakant River, Mo-Sha Black Sand, White Salt, and Tape-Wrapped Mystery.
- [x] Physical interactive market inspection table with 4 candidate rocks on coasters at Master Chen's stall.
- [x] Subsurface optical light halo reacting to torch beam and jade rarity/translucency (`ProceduralRock.cs`).
- [x] High-polygon organic stone silhouettes (level 3 subdivisions with multi-octave Perlin displacement).
- [x] Dynamic 3-piece smash shatter (`RockImpactBreaker.cs`) with -60% value penalty vs clean saw cuts.
- [x] First-person stylized arms/hands holding flashlight and third-person multiplayer artisan avatar (`LowPolyCharacterBuilder.cs`, `PlayerVisuals.cs`).

## Milestone 3: Multiplayer Synchronization & Bazaar Atmosphere ✅
- [x] Network synchronization for procedural rocks (seed, weight, quality attributes replicated via NGO).
- [x] Networked impact shattering: Server-authoritative mesh split & shard scatter replicated across peers.
- [x] Networked cutting station: Server-authoritative saw slicing and blade movement (`CuttingSawStation.cs`).
- [x] Networked trader & appraisal scale: Synchronized market display sales, per-player wallets, and scale weigh-ins (`JadeTraderNPC.cs`, `PlayerWallet.cs`).
- [x] Player-to-player rock handoff / swap interaction (`PlayerInteraction.cs`).
- [x] Proximity voice chat (Unity Vivox `16.13.0` + `Authentication` `3.9.1`: 3D spatial voice `4m`/`24m`, Open Mic `[M]` Mute, `[V]` Push-to-Talk, and Settings mic UI via `ProximityVoiceManager.cs`).
- [x] Workshop soundscapes: diamond blade grinding, water coolant spray, rock impact thuds, campfire crackle, and valley ambience.

## Milestone 4: Lapidary Crafting & Processing Mini-Games ✅
- [x] Window grinding station (*Kāi Chuāng*): mini-game to expose coin-sized jade patches (`WindowGrindingStation.cs`).
- [x] Core drilling: drilling cylindrical jade cores out of cut slabs (`CoreDrillingStation.cs`).
- [x] Bangle & pendant carving lathe: turn rough slabs/cores into finished jewelry pieces for 3x - 10x value multipliers (`CarvingLatheStation.cs`).
- [x] Diamond buffing wheel: polish cut faces and jewelry to mirror glassy finishes (`BuffingWheelStation.cs`).
- [x] Complete Menu & UI Flow: Main Menu (Continue, New Game, Load Game JSON save slots, Join Multiplayer), Settings (Audio, Mouse/FOV, Display Resolution/Mode/Quality/VSync), Controls & Guide, and `[Esc]` Multiplayer-Safe Pause Menu (`GameMenuController.cs`, `GameSettingsManager.cs`, `SaveSlotManager.cs`).

## Milestone 5: Economy, Progression & Metagame ✅
- [x] Player progression: Apprentice -> Cutter -> Master Appraiser -> Jade Tycoon (`PlayerProgression.cs`, rank appraisal bonuses, rank-up celebrations, and HUD progress badge).
- [x] High-stakes VIP auction room with live bidding wars (`VipAuctionHouse.cs` + `VipAuctionPavilion`, pedestal preview, anti-snipe timer, NPC rival bidders + NGO peer bidding wars, and gavel delivery).
- [x] Specialized boulder origins (`BoulderOrigin`: `RiverGravel`, `MountainQuarry`, `MoSha`, `OldMineLaoKeng`, plus `MountainQuarryBoulder.asset` and `OldMineLaoKengBoulder.asset`).
- [x] Tool upgrades: High-power 365nm UV torches, laser-guided wire saws (`115%` value retention), and automated hydraulic clamps (`WorkshopUpgradeStation.cs` + `UpgradeBenchStation`, persisted in `SaveSlotManager.cs`).
