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

---

## Future Roadmap (Milestones 6–9)

## Milestone 6: Character Animations, Multiplayer Sync & Expressive Bazaar ✅
> **Goal**: Replace static/local-only player visuals with full server/owner-replicated animations across NGO peers, visible third-person flashlight aim, player emotes, and a living animated Master Chen NPC.

- [x] **Networked Locomotion & Posture Sync (`PlayerVisuals.cs`, `PlayerMovement.cs`, `PlayerAnimatorController.controller`)**:
  - Replace local-only `CharacterController.velocity` speed estimation with synchronized NGO locomotion state (`netMoveX`, `netMoveZ`, `netSpeed`, `netIsGrounded`, `netIsSprinting`, `netLookPitch`) driving a 2D directional locomotion BlendTree (`Idle`, `RunForward`, `Sprint`, `RunBackward`, `StrafeLeft`, `StrafeRight`), `JumpStart`/`Falling`, and procedural head/neck look-pitch across remote peers.
- [x] **Full Action & Crafting Animations Across Peers (`UpperBodyMask.mask`)**:
  - Replicate action triggers (`Mining`, `Throw`, `Interact`) via `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]` -> `[ClientRpc]` and sustained UpperBody override poses (`IsCarrying`, `IsWorking`) across connected clients, alongside subtle first-person `FPHands` locomotion bob, carry brace, and action recoil.
  - Sync third-person inspection flashlight power & spectrum color (`Warm` / `Cool` / `UV`) via `netTorchOn`/`netTorchMode`, projecting a visible `ThirdPersonTorch` spotlight + translucent `TorchBeamCone` aligned to the remote player's gaze.
- [x] **Expressive Co-op Emotes (`[G]` / `[1–4]` Emote Bar)**:
  - Synchronized social emotes (`Wave`, `Point`, `Applaud`, `Celebrate`) with `GameHUD` `EmoteWheelPanel`, procedural Wave/Applaud overlays, Animator triggers, and synthesized spatial SFX (`SFX_EmoteClap.wav`, `SFX_EmoteCheer.wav`).
- [x] **Animated Master Chen NPC (`MasterChenAnimator.cs`, `TraderAnimatorController.controller`, `JadeTraderNPC.cs`)**:
  - Nearest-player head/neck look-at tracking behind the bazaar counter plus synced dialogue greeting gestures, purchase welcomes, scale appraisal reactions, and excited `Celebrate` animations on high-tier (`>= Lavender` / `$800+`) jade sales.

## Milestone 7: Interactive Shop Camera, Bargaining & Quest System ✅
> **Goal**: Make shop browsing tactile and cinematic while guiding progression through structured promotion exams and shared co-op collector orders.

- [x] **Cinematic Shop Focus Camera (`ShopCameraController`)**:
  - Pressing `[E]` at Master Chen's display table or `UpgradeBenchStation` smoothly transitions the camera into close-up focus on the active item without freezing multiplayer gameplay.
  - Support `[A]`/`[D]` or mouse wheel to glide smoothly between stall boulders / bench upgrades, Left-Mouse drag to rotate the candidate boulder `360°`, and `[F]`/`[T]` to shine the inspection torch directly in close-up inspection mode.
  - Handle live multiplayer state gracefully: remote peers see the browsing player inspecting the stall; if another player buys the focused boulder mid-inspection, the camera smoothly shifts to an adjacent slot with a clear toast.
- [x] **Merchant Bargaining / Haggle Mechanic (`JadeTraderNPC.cs`)**:
  - Allow one negotiation attempt per display boulder (`[H]` or UI action in close-up shop mode) to ask Master Chen for a `-10%` to `-15%` discount, with success odds and counter-offers influenced by the player's `LapidaryRank` and server-authoritative negotiated pricing.
- [x] **Two-Tier Quest & Commission System (`QuestManager` `NetworkBehaviour`)**:
  - **Fixed Promotion Exams (Skill & Process Progression, Anti-RNG)**: Structured milestone tasks assigned by Master Chen (e.g., clean saw cut, *Kāi Chuāng* window exposure, crafted core/pendant/bangle, VIP auction participation) that verify core mastery rather than pure luck and act as prerequisites for rank promotions and valley zone unlocks.
  - **Shared Co-op Collector Orders Board**: Repeatable room-wide contracts from NPC buyers (*Baron Wu*, *Lady Lin*, *Collector Zhao*) requesting specific rarity tiers, carved forms, or mirror polish for `+30%–50%` payout bonuses where teammates can collaborate on different crafting steps.
- [x] **Quest Tracker HUD & JSON Persistence**:
  - Add a compact, toggleable Quest Tracker widget to `GameHUD` (`GameHUDCanvas`) with live objective counters, completion toasts, and full server-authoritative save/restore integration in `SaveSlotManager.cs`.

## Milestone 8: Expanding Valley Locations, Trophy Showcase & Day/Night Bazaar ✅
> **Goal**: Seamlessly expand the single-scene valley as players earn higher ranks, re-layout the courtyard for comfortable movement with rotating multi-node Quarry Hotspots, let players curate jade masterpieces, and introduce an 8-minute Day/Night cycle tailored for subsurface torch play.

- [x] **Unobstructed Courtyard Layout & Multi-Node Mining Hotspots (`Milestone8Setup.cs`, `MiningPile.cs`, `MiningHotspotManager.cs`)**:
  - Carved an unobstructed `6.2m` Courtyard Ring Road and 4 clear radial spokes around a compact central Campfire hearth island (`Campfire_Hearth` + `CourtyardSeating`), moving every station off the main walkways: **NW Craft Hub** (`BuffingWheelStation`, `WindowGrindingStation`, `CuttingWorkbench`, `CoreDrillingStation`, `CarvingLatheStation`), **East Market Plaza** (`TraderStall`, `TrophyShowcaseStand` positioned right beside Master Chen, `UpgradeBenchStation`, `QuestBoardStation`, `TimeBellStation`), standalone **South VIP Auction Terrace**, and **SW 3 Starter Quarry outcrops**.
  - Added rotating **Value Surge (`+35% Value`)** and **Lucky Vein (`+1 Rarity Tier`)** glowing crystal Hotspots per zone so miners move across outcrops rather than camping one node.
- [x] **Impassable Mountain Valley, Diegetic Barriers & 4 Stylized Biomes (`LowPolyMeshGenerator.cs`, `ValleyZoneManager.cs`, `ValleyZoneGate.cs`, `ValleyHazardRespawn.cs`)**:
  - Expanded `SampleScene.unity` (`~144m x 144m` via `ExpandedValleyTerrain.asset`) ringed by steep impassable `>70°` mountain cliffs so players cannot run around locked gates; 3 narrow canyon mouths use wall-to-wall diegetic barriers that unlock server-authoritatively when either the matching Promotion Exam completes OR a player reaches the matching Rank, and persist in `SaveSlotManager.cs`:
    - **Zone 2 — Hpakant Riverbed Archipelago** (*Exam I / Cutter* unlock, `BrokenBridge` barrier): Collapsed river bridge over an unswimmable turquoise river (`ValleyHazardRespawn`), restored into `3` alluvial islands connected by timber footbridges and decorated with hanging vines, floating lily pads, and lotus blossoms.
    - **Zone 3 — Snowy Highland Peaks** (*Exam II / Master Appraiser* unlock, `Rockslide` barrier): Cleared mountain rockslide opening onto `3` elevated snow-dusted alpine peaks over a deep chasm (`ValleyHazardRespawn`), joined by `3` hanging rope suspension bridges and alpine rocks/pines.
    - **Zone 4 — Subterranean Old Mine *Lao Keng*** (*Exam III / Jade Tycoon* unlock, `FloodedMineBlockade` barrier): Drained & unboarded mine portal leading into a `100%` enclosed dark slate cavern inside the mountain with timber support arches, warm lanterns, steel mine rails, `2` ore minecarts, crates with pickaxes & yellow hardhats, glowing emerald seams, and `3` high-tier outcrops.
- [x] **Masterpiece Trophy Showcase & Collector's Jade Compendium (`TrophyShowcaseStation.cs`, `JadeCompendiumManager.cs`)**:
  - Built 3-pedestal velvet `TrophyShowcaseStand` right beside Master Chen's stall where players mount/retrieve favorite exposed or crafted jade pieces (`+2%` to `+4%` per pedestal, up to `+12%` Master Chen appraisal prestige bonus, synced over NGO and saved in JSON).
  - Added `[C]` / Pause Menu **Collector's Jade Compendium** modal (`GameMenuController`) logging discovered `BoulderOrigin`s, `JadeRarity` tiers, `CraftedForm`s, highest single sale, and active prestige.
- [x] **Dynamic Day/Night Cycle, Paid Time Bell ($400) & Night Lantern Shadow Market (`DayNightCycleManager.cs`, `VipAuctionHouse.cs`)**:
  - Smooth 8-minute cycle (`5m` day / `3m` dusk+night) driving sun/moon directional angle, ambient/sky tint, `TimeBadgePanel` clock in `GameHUD`, automatic courtyard lantern intensity modulation, and a courtyard `TimeBellStation` (`[E] — $400`) backed by server-authoritative `PlayerWallet` deduction to advance between Day and Night Market without breaking time pacing.
  - Night Lantern Shadow Auctions (`20:00+`) automatically favor `OldMineLaoKeng`/`MoSha` lots with heightened rare/mystery rolls and bonus prestige multiplier.

## Milestone 9: Bazaar Toys, Cosmetics & Co-op Fun (Gold Sinks) ✅
> **Goal**: Give high-rank players joyful, social ways to spend surplus currency in multiplayer co-op sessions.

- [x] **Curiosities & Novelty Stall (`CuriositiesShop.cs`, `ShopCameraController.cs`)**:
  - Built `CuriositiesStall` (`(4.2, 0, 12.6)`) with close-up Shop Focus Camera framing (`EnterCuriositiesFocus`: `[A]`/`[D]`/scroll cycling across tabletop props, `[E]`/`[B]` purchase/equip, `[Q]`/`[Esc]` exit) offering `9` NGO-synchronized gadgets, consumables, and cosmetics (`ShrinkElixir $350`, `GiantElixir $550`, `BrassMegaphone $650`, `JadeFireworkPack $200 / +5 charges`, `HandcartUnlock $450`, `CostumeSilkCap $300`, `CostumeMinerHelmet $450`, `CostumeAppraiserLoupe $600`, `CostumeTycoonRobe $1200`), server-authoritative wallet deduction, instant equip/use/recall, and full JSON save persistence.
- [x] **Size Elixirs (`PlayerToysController.cs`, `PlayerMovement.cs`, `PlayerVisuals.cs`)**:
  - Foot-anchored `NetworkVariable<float> netTargetScale` (`0.45x` tiny artisan / `1.65x` towering tycoon) cycled via `[X]`, scaling `ThirdPersonAvatar`, `CharacterController` (`height`, `radius`, bottom-anchored `center.y`), camera eye height (`-1.0 + 1.60 * scale`), movement stride/jump height, and dynamic footstep/emote pitch.
- [x] **Vivox Proximity Megaphone (`ProximityVoiceManager.cs`, `PlayerToysController.cs`)**:
  - Brass bullhorn (`[N]`) worn on the left hand and bottom-left FP view that boosts Vivox 3D positional range (`24m / 4m` -> `85m / 18m`) with `+6 dB` mic gain compensation and gold `MEGAPHONE 85m [N]` HUD indicator.
- [x] **Synchronized Artisan Costumes (`PlayerToysController.cs`)**:
  - Procedural URP Lit hats & garments (`SilkCap`, `MinerHelmet` with soft cave headlamp `Point` light, `AppraiserLoupe`, and ceremonial `TycoonRobe` + crown) attached to Humanoid rig bones, cycled via `[U]` and persisted in `SaveSlotManager.cs`.
- [x] **Celebration Jade Fireworks (`JadeFireworkLauncher.cs`) & Multi-Boulder Handcart (`BazaarHandcart.cs`)**:
  - Launchable sky fireworks (`[K]`) broadcasting ascending comet trails, glowing faceted low-poly emerald/lavender/gold `ParticleSystem` bursts, flash lighting, and spatial whistle/boom SFX across all connected peers.
  - Pushable `5`-slot wooden `BazaarHandcart` (`(-7.2, 0, -7.8)`) with terrain-following `NetworkTransform` movement, spinning spoked wheels, `[E]` load/push, `[R]` unload, and `[B]` tiny-passenger ride when shrunk (`0.45x`).

---

## Milestone 10: Valley QA, Deeper Biome Stylization & Dedicated Appraisal Counter ✅
> **Goal**: Polish existing world geometry, colliders, materials, and visual richness across all 4 zones, and cleanly separate Master Chen's weighing scale onto its own dedicated appraisal table.

- [x] **Map Geometry, Collider & Texture Audit (`Milestone8Setup.cs`, `Milestone10Setup.cs`)**:
  - Fixed `AddZoneLanternPost` local positioning (`localPosition`), removing `BridgeLantern_E`/`BridgeLantern_W` from the central courtyard onto the West Gorge bridge ends.
  - Replaced center-crossing bridges in Zone 2 (*Riverbed Archipelago*) and Zone 3 (*Snowy Highland Peaks*) with trimmed shore-to-shore (`BuildTrimmedTimberBridge`) and rim-to-rim (`BuildTrimmedSuspensionBridge`) spans with shortened `SafetyGuard_L/R` walls so islands and peak caps are 100% unobstructed; lifted `PeakSnowBlanket_0..2` and `PassLandingSnow` above cylinder cap rims.
  - Added trunk `CapsuleCollider`s to all `33/33` procedural pine & deciduous trees, stripped the degenerate zero-scale `Glass_01` `BoxCollider` inside `HouseWall_11_LITE` (`0` Play Mode collider warnings), grounded `House_01_LITE` (`Y = 0`), and calibrated `M_Stylized_Lantern` luminance to `0.59`.
- [x] **Deeper Per-Biome Micro-Dressing & Atmospheric Storytelling (`Milestone10Setup.cs`)**:
  - **Zone 1 (Central Courtyard)**: Aligned beveled granite flagstone pads (`M_FlagstoneGrey`), East Market Plaza high lantern garland, courtyard tea table + jade teapot, and stacked cargo crates behind stalls.
  - **Zone 2 (Hpakant Riverbed Archipelago)**: Riverside reeds with cattails (`M_MossReed`), wooden mooring bollards with hemp-gold rope coils, dock crates, pier lanterns, and stepping slabs.
  - **Zone 3 (Snowy Highland Peaks)**: Stacked 3-tier alpine stone cairns, mountain prayer-flag garlands (`M_FlagCrimson`, `M_FlagTeal`), and weathered alpine trail signpost.
  - **Zone 4 (Subterranean Old Mine *Lao Keng*)**: Mine gallery warning signposts, wooden ore wheelbarrow with jade ore chunk, stacked spare timber beams, cable winch spool, and glowing emerald stalagmites/stalactites.
- [x] **Dedicated Appraisal Side-Counter for Master Chen (`JadeTraderNPC.cs`, `PlayerInteraction.cs`, `Milestone10Setup.cs`)**:
  - Removed the cramped counter-top scale plate and decorative prop colliders from `TraderStall`, spaced `MarketSlot_0..3` evenly, shifted `TrophyShowcaseStand` to `(7.4, 0, 10.1)`, and built a dedicated standalone **`AppraisalSideCounter`** at `(9.45, 0, 7.85)`.
  - Built a sculpted animated two-pan brass balance scale (smoothly tilting `ScaleBeamPivot` with self-leveling `ScaleLeftPan`/`ScaleRightPan`), velvet weighing mat, desk lamp, direct `[E]` placement while carrying jade (`RequestPlaceCarriedRockOnScaleServerRpc`), zero-GC `Physics.OverlapSphereNonAlloc` scale collection, and isolated `[E]` selling retaining Master Chen's animated appraisal reactions and Trophy Prestige bonuses.

## Milestone 11: Master Lapidary Forms, Rich Jade Taxonomy & Relics of the Jade Deity ✅
> **Goal**: Deepen crafting mastery and gemological discovery with richer final forms, meaningful mini-game consequences, stackable jade modifiers, and mythic Relics.

- [x] **Expanded Master Carving Workshop (`CarvingLatheStation.cs`, `LapidaryMeshGenerator.cs`, `PlayerInteraction.cs`)**:
  - Expanded the existing Carving Lathe into a unified **Master Carving Workshop** (zero courtyard clutter) cycling 6 selectable blueprints via `[R]` before Pass 1: **Pendant** (`3x–5.5x`, 3 passes), **Signet Ring** (`4x–6.8x`, 3 passes), **Jade Bangle** (`6x–10x`, 4 passes), **Jade Chain Necklace** (`7x–11.2x`, 4 passes), **Guardian Jade Figurine** (`8.5x–12.8x`, 5 passes), and **Ceremonial Jade Hat** (`9.5x–14x`, 6 passes).
  - Authored watertight, outward-winding flat-shaded procedural low-poly meshes (`LapidaryMeshGenerator` + `EnsureOutwardShell`) cached cleanly per form and replicated via `RockNetworkState.CraftedForm`.
- [x] **Mini-Game Failure Outcome (`FlawedCarving`)**:
  - Failing precision chisel passes below `40%` average quality (`FailureQualityThreshold = 0.40f`) chips the workpiece into an asymmetric, gouged **Flawed Abstract Carving** (`CraftedForm.FlawedCarving`, `0.60x–0.85x` value multiplier, excluded from Exam jewelry/Trophy Prestige progression) with distinct low-pitch audio, toast warning, and humorous Master Chen commentary (`JadeTraderNPC.cs`).
- [x] **Expanded Origins, Rarities, Stackable Modifiers & Gemological Lore (`RockData.cs`, `JadeQuality.cs`, `ProceduralRock.cs`, `JadeInternalURP.shader`)**:
  - Added 2 new geological origins (`SnowPeakVein`, `ImperialSanctum`) with crust materials (`M_Crust_SnowPeak.mat`, `M_Crust_ImperialSanctum.mat`) & `RockData` assets (`SnowPeakFrostBoulder.asset`, `ImperialSanctumBoulder.asset`) wired into `Quarry_Outcrop_3`, `LaoKeng_Outcrop_3`, and `VipAuctionHouse`.
  - Added 3 new `JadeRarity` tiers (`IceWhite`, `HoneyAmber`, `CelestialEmerald` with `JadeRarityUtility` logical tier ranking) and `[Flags] JadeModifier` (`StarlightFlecked`, `DragonVein`, `FrostCore`, `ThunderCharged`, `AncientMoss`, `Moonlit`) with deterministic biome/night-market weighted rolling, multiplicative stack synergies (`1.12x` for 2 traits, `1.28x` for 3+), optical flashlight trait & lore cards (`GameHUD.cs`), and subtle shader/MaterialPropertyBlock shimmer & vein accents.
- [x] **Relics of the Jade Deity & Trophy Auras (`ProceduralRock.cs`, `MiningPile.cs`, `TrophyShowcaseStation.cs`, `MiningHotspotManager.cs`, `JadeCompendiumManager.cs`, `SaveSlotManager.cs`)**:
  - Added ultra-rare (`0.5%–1.5%`, scaled by zone, hotspots, luck aura, and `relicChanceMultiplier`) mythic Relic discoveries (`JadeDragonSeal` `\$7,500`, `CelestialLotusOrb` `\$8,800`, `EmperorsPhoenixFan` `\$10,200`) with sculpted ceremonial meshes, radiant Fresnel shader rims, and point-light pedestal halos.
  - Mounting Relics on `TrophyShowcaseStation` grants `+5%` Prestige plus co-op room-wide passive auras (`+20%` Appraisal Value from Dragon Seal, `+15%` Rare Trait Luck from Lotus Orb, `+25%` Hotspot Frequency & Lucky Vein bias from Emperor's Phoenix Fan), synced across NGO, tracked in the expanded 3-column Collector's Compendium `[C]`, and persisted cleanly in `SaveSlotManager.cs`.

## Milestone 12: Living Valley Events, Tiered Hotspots & Strategic Gold Sinks ✅
> **Goal**: Turn the valley into an unpredictable, living world with rare timed opportunities, dramatic elemental events, and impactful long-term economic investments.

- [x] **Rarer, Timed & Rarity-Tiered Mining Hotspots (`MiningHotspotManager.cs`, `MiningPile.cs`, `ProceduralRock.cs`)**:
  - Rebalanced quarry hotspots to spawn infrequently (`120–240s` intervals per unlocked zone after a `30s` courtyard warmup, scaled by Phoenix Fan & Leyline Compass Charm) and expire after strict timed windows (`70s` / `58s` / `48s` with `<= 15s` pulsing beacon warning).
  - Implemented 3 hotspot tiers (**Common Glow**: `+25%` value / `0.20` luck; **Rare Surge**: `+1` rarity / `+45%` value / `0.45` luck; **Mythic Leyline**: `+2` rarity / `+75%` value / guaranteed trait) backed by overloaded `ProceduralRock.ServerApplyHotspotBonus`.
- [x] **Temporary Ephemeral Outcrop ("Wandering Motherlode") (`WanderingMotherlodeOutcrop.cs`, `ValleyWorldEventManager.cs`, `PlayerInteraction.cs`)**:
  - Spawned every `6–10 min` inside obstacle-verified clearings across unlocked zones lasting `95–120s` (`4` rich extractions, guaranteed trait, `+1` rarity, `2.5x` Deity Relic odds) with rotating emerald crystal cluster, translucent URP sky beacon (`M_MotherlodeBeaconBeam.mat`), server proximity guard (`6.0m`), and spatial chime (`SFX_MotherlodeChime.wav`).
- [x] **Rare Elemental Valley World Events (`ValleyWorldEventManager.cs`, `DayNightCycleManager.cs`, `GameHUD.cs`, `AudioAssetGenerator.cs`)**:
  - **Lightning Strike**: Electrifies a zone outcrop for `90s` with burst VFX & `SFX_Thunderclap.wav`, infusing boulders mined there with the exclusive **`ThunderCharged`** modifier.
  - **Valley Tremor**: Dust/debris impulse & `SFX_ValleyTremor.wav` (`75s`), boosting rarity tiers and Deity Relic odds across the affected zone.
  - **Moonlit Jade Mist**: Ambient emerald-silver valley fog blend (`DayNightCycleManager.UpdateFogAndSky` + `GetMistFogBlend01()` for `90s`) boosting **`Moonlit`** and **`FrostCore`** modifier odds, with dedicated `WorldEventBanner` HUD countdown.
- [x] **Workshop Talismans/Charms & Night Auction Exclusives (`WorkshopUpgradeStation.cs`, `VipAuctionHouse.cs`, `JadeTraderNPC.cs`, `ShopCameraController.cs`, `SaveSlotManager.cs`)**:
  - Expanded `WorkshopUpgradeStation` to 8 catalog slots with 3 purchasable Master Appraiser bench charms (**Jade Appraiser Seal** `+12%` appraisal, **Lucky Cicada Charm** `+12%` trait luck & `1.25x` Relic odds, **Leyline Compass Charm** `+30%` event/hotspot speed) and 4 tabletop front-shelf wooden plinths + exhibits on `UpgradeBenchStation`.
  - Added 2 **Night Shadow Auction (`20:00+`)** exclusive relics (**Eclipse Dragon Amulet** `+15%` appraisal / `+15%` trait luck / `1.5x` Relic odds and **Moonlit Merchant Talisman** halving Time Bell cost to `\$200` + `+15%` Night Market sale value) plus Night Shadow Auction `DeityRelic` lots, persisted via `workshopCharmMask` in `SaveSlotManager`.

## Milestone 13: Quest Board & Journal Overhaul, Illustrated Compendium Book & Courtyard Hangouts ✅
> **Goal**: Elevate progression readability, turn the Compendium into an heirloom keepsake, lock expansion zones strictly behind exams, and add playful co-op social hangouts.

- [x] **Exam-Gated Progression Only (`ValleyZoneManager.cs`, `QuestManager.cs`)**:
  - Removed standalone `LapidaryRank` gate bypasses so expansion zones (*Hpakant Riverbed*, *Highland Mountain Quarry*, *Old Mine Lao Keng*) unlock strictly upon completing their respective **Promotion Exam** (`Exam I / II / III`), embedding each rank threshold (`Cutter` `\$1,200`, `MasterAppraiser` `\$4,500`, `JadeTycoon` `\$12,000`) directly as the 4th step inside the exam.
- [x] **Multi-Contract Co-op Quest Board & `[J]` Quest Journal Window (`QuestManager.cs`, `GameMenuController.cs`, `PlayerInteraction.cs`, `SaveSlotManager.cs`)**:
  - Interacting (`[E]`) with `QuestBoardStation` opens `QuestBoardPanel` (`MenuState.QuestBoard`) presenting `5` NGO-replicated room-wide contracts across **Timed Rush** (`180–270s`), **Specialty / Rare Modifier** (`1–3` qty or modifier requirement), and **3-Stage Chain Orders** (`Cut/Grind -> Carve/Polish -> Sell`); the co-op room can accept **`1–3` active contracts simultaneously**.
  - Pressing **`[J]`** opens `QuestJournalPanel` (`MenuState.QuestJournal`) displaying detailed Promotion Exam steps + zone unlock target, all 3 active contract slots with live countdown timers/stage progress, **Pin to HUD**, **Abandon**, and HUD side-tracker toggle.
- [x] **Illustrated Collector's Jade Compendium Book (`CompendiumPhotoStudio.cs`, `JadeCompendiumManager.cs`, `JadeTraderNPC.cs`, `TrophyShowcaseStation.cs`, `GameMenuController.cs`)**:
  - Upgraded `CompendiumPanel` (`[C]`) into a paginated hardcover book with **Page 1 (Field Bestiary)** and **Pages 2+ (Masterpiece Photo Gallery)** (`6` cards per spread, up to `30` entries per save slot).
  - Created off-world `CompendiumPhotoStudio` rendering lightweight `256×256` `RenderTexture` PNG snapshots to `Saves/Photos/<slotId>/` on scale sales and Trophy Showcase mounts, synced cleanly across NGO via scalar metadata without sending PNG bytes over the network.
- [x] **Courtyard Social Hangouts (`BazaarMirror.cs`, `StoneBasketballCourt.cs`, `CourtyardBenchSeat.cs`, `PlayerMovement.cs`, `PlayerVisuals.cs`, `RockImpactBreaker.cs`, `JadeFireworkLauncher.cs`)**:
  - **Proximity Dressing Mirror (`BazaarMirrorStation`)**: `512×768` `RenderTexture` reflection rendering strictly within `4.5m` (`0` GPU render cost outside range), surfacing local 3rd-person avatar and head/torso cosmetics in real time.
  - **Stone Basketball Hoop Court (`StoneBasketballCourt`)**: Half-court pad at `(10.60, 0, -10.80)` with wooden backboard, octagonal brass rim, central trigger (`HoopRimTrigger`), synced NGO scoreboard + reset plaque (`[E]`), non-shatter court radius (`5.6m`), and emerald-gold mini-firework bursts (`SpawnMiniCelebrationBurst`).
  - **Campfire Bench Sitting (`CourtyardBenchSeat`)**: `4` synced seats on `CourtyardSeating` around `Campfire_Hearth` (`[E]` to sit, mouse free-look, procedural seated leg/hip posture via `PlayerVisuals`, disconnect cleanup, `[Space]`/`[E]` to stand).

## Milestone 14: Performance Profiling & Unity 6 / URP / NGO Optimization Pass ⏳
> **Goal**: Maximize frame pacing, GPU batching efficiency, and network bandwidth cleanliness across the completed valley.

- [ ] **Static Batching & Environmental Mesh Combining**:
  - Mark all non-moving courtyard/biome props, buildings, flagstones, and cliff rocks for static batching or combine static sub-meshes per biome chunk to cut draw calls.
- [ ] **Lighting, Shadow & Camera Culling Audit**:
  - Audit real-time shadow casters across Zones 1–4 (disable shadows on small foliage, lily pads, crystals, and distant mountain trees) and add distance culling/activation for underground Mine and Zone lanterns + `RenderTexture` mirrors.
- [ ] **Zero-GC Update Loops & NGO Bandwidth Audit**:
  - Profile CPU scripts in Play Mode to eliminate residual allocations in `Update()`/`LateUpdate()`, verify `MaterialPropertyBlock` & cached material usage, and tune `NetworkTransform` send rates and `NetworkVariable` dirty thresholds under multi-client load.
