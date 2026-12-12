# SeekingForJade — Changelog & Update History

All changes made to the codebase are tracked here in chronological order:

### [2026-12-13] - Standalone Windows 64-bit Build Pipeline & Runtime Asset Registry
- **Runtime Asset Registry (`Assets/Scripts/Core/RuntimeAssetRegistry.cs`, `Assets/Resources/RuntimeAssetRegistry.asset`, `Assets/Scripts/Editor/BuildAssetRegistryPreprocessor.cs`)**:
  - Added `RuntimeAssetRegistry` ScriptableObject in `Assets/Resources/` holding direct serialized references to `Assets/ProceduralRockNetwork.prefab` (preserving its NGO `GlobalObjectIdHash` in `DefaultNetworkPrefabs.asset`), `Assets/Materials/M_Jade_Internal.mat`, `Assets/Audio/SFX_RockImpactSmash.wav`, all 8 `RockData` boulder assets in `Assets/Settings/`, and core URP shaders (`Universal Render Pipeline/Lit`, `Universal Render Pipeline/Unlit`, `Universal Render Pipeline/Particles/Unlit`, `SeekingForJade/JadeInternalURP`).
  - Added `BuildAssetRegistryPreprocessor` (`IPreprocessBuildWithReport` + `SeekingForJade/Build/Refresh Runtime Asset Registry` menu item) to automatically populate and validate `RuntimeAssetRegistry.asset` prior to player builds.
- **Standalone Asset & Shader Fallback Fixes (`ProceduralRockGenerator.cs`, `ProceduralRock.cs`, `RockImpactBreaker.cs`, `MeshSlicer.cs`, `CompendiumPhotoStudio.cs`, `TrophyShowcaseStation.cs`, `VipAuctionHouse.cs`, `BazaarHandcart.cs`, `BazaarMirror.cs`, `RockVFXManager.cs`, `JadeFireworkLauncher.cs`, `ValleyWorldEventManager.cs`)**:
  - Updated runtime loaders to resolve `ProceduralRockNetwork`, `RockData`, `M_Jade_Internal`, `SFX_RockImpactSmash`, and URP shaders via `RuntimeAssetRegistry` before Editor/Resources fallbacks, fixing missing runtime fallbacks in `MeshSlicer.Slice` and `RockImpactBreaker.PlaySmashAudio`.
- **Multiplayer PlayerSettings & Build Verification (`ProjectSettings/ProjectSettings.asset`, `Builds/SeekingForJade_Win64/SeekingForJade.exe`)**:
  - Enabled `runInBackground = true` (preventing NGO/Vivox disconnects when alt-tabbing) and updated `productName` to `SeekingForJade`.
  - Produced and smoke-tested the release `StandaloneWindows64` build (`Builds/SeekingForJade_Win64/SeekingForJade.exe`); verified clean startup in `Player.log` with zero runtime exceptions.

### [2026-12-12] - Unity Multiplayer Services (Relay Join Code) Co-op Support
- **Package & Session Management (`Packages/manifest.json`, `Assets/Scripts/Core/MultiplayerSessionManager.cs`, `Assets/Scripts/Audio/ProximityVoiceManager.cs`)**:
  - Added `com.unity.services.multiplayer` (`2.5.1`) to enable Relay-backed online sessions without VPN or port forwarding.
  - Added `MultiplayerSessionManager` wrapping `MultiplayerService.Instance.CreateSessionAsync(...).WithRelayNetwork()`, `JoinSessionByCodeAsync(...)`, and clean session teardown (`DeleteAsync` / `LeaveAsync`).
  - Unified Unity Gaming Services initialization and anonymous authentication (`EnsureServicesReadyAsync`) so Vivox proximity voice and Relay sessions never race during startup.
- **Join Code & Direct IP Menu Integration (`Assets/Scripts/UI/GameMenuController.cs`)**:
  - Added **Online (Relay Join Code)** vs **LAN / Direct IP** toggle to New Game (defaulting to Online Relay for New/Load Game; Standalone Tutorial remains instant local LAN).
  - Updated **Join Multiplayer** with a **Join Code (Online)** / **Direct IP (LAN)** mode switcher and 6-character code input.
  - Displayed the active **Room Join Code** in the HUD session badge and added a **Room Code + Copy** bar to the Pause Menu (`[Esc]`).

### [2026-12-11] - Economy Progression Rebalance, Unlockable Workstations & Hardcore 3-Day Rent Quota
- **Zone/Trader Progression Ceilings & Balanced Crafting (`JadeQuality.cs`, `LapidaryMeshGenerator.cs`, `ProceduralRock.cs`, `MiningPile.cs`, `JadeTraderNPC.cs`)**:
  - Rebalanced jade rarity base prices (`$5` to `$2,800/kg`) and restrained carving/core multipliers (`1.35x–4.6x`, yielding `~1.3x–3.3x` net profit after weight retention) so crafting remains lucrative without breaking progression math.
  - Added `ProceduralRock.ServerClampToProgressionCap` and enforced per-zone rarity/weight ceilings (`StarterCourtyard`: max `BeanGreen` `4.5kg`, `0%` Relics; `HpakantRiverbed`: max `IceWhite` `7.5kg`, `0%` Relics; `HighlandMountainQuarry`: max `HoneyAmber` `10.5kg`; `OldMineLaoKeng`: uncapped) plus progression-scaled Master Chen market stock and pricing.
- **Unlockable Lapidary Workstations (`WorkshopUpgradeStation.cs`, `PlayerInteraction.cs`, `TutorialManager.cs`)**:
  - Players start with only the `CuttingWorkbench` (Cutting Saw) unlocked to reduce early-game overwhelm; expanded `UpgradeBenchStation` to 12 catalog items adding `Window Grinder ($250)`, `Diamond Buffing Wheel ($500)`, `Core Drilling Press ($900, Cutter)`, and `Master Carving Lathe ($1,400, Cutter)`, synced via NGO `netCharmMask` and persisted in `SaveSlotManager`.
  - Gated station prompts and server mount RPCs behind unlock checks (auto-unlocked in Standalone Tutorial Mode; gracefully skipped in New Game tutorial if locked).
- **Final Endgame Objective — Old Mine Escape Minecart (`EscapeMinecartStation.cs`, `PlayerInteraction.cs`, `GameMenuController.cs`, `AdminDemoPanel.cs`)**:
  - Added procedural golden-trimmed `EscapeMinecartStation` with floating emerald beacon inside Zone 4 (*Old Mine Lao Keng* at `(42.0, 0.08, 2.8)`).
  - Boarding the cart requires **`$25,000`** plus **at least 1 Mythic Deity Relic** (carried in hand or mounted on `TrophyShowcaseStation`), triggering a Victory fanfare and the **`ESCAPED JADE VALLEY!`** victory screen with full run stats and Freeplay / Main Menu options.
  - Added a 1-click **`Teleport to Escape Minecart`** button to the `[F8]` Admin Demo Panel for fast defense presentations.
- **Admin / Demo Presentation Panel (`AdminDemoPanel.cs`, `PlayerMovement.cs`, `ProceduralRock.cs`, `DayNightCycleManager.Quota.cs`)**:
  - Added `[F8]`-toggleable right-side Admin Demo Panel for quick live showcases: Noclip Fly Mode (`WASD` + `Space`/`Ctrl` + `Shift`), `+$1,000` / `+$100,000` cash grants, Unlock All 4 Biomes, Unlock All Stations & Upgrades, Max Rank (`Jade Tycoon`), on-demand boulder spawner by rarity (`Bean Green` through `Celestial Emerald` + `Deity Relic`), Day/Night toggle, `+1 Day` advance, and Hardcore Quota Fail demo trigger.
- **Hardcore 3-Day Rent Quota System (`DayNightCycleManager.cs`, `DayNightCycleManager.Quota.cs`, `GameHUD.cs`, `GameMenuController.cs`, `SaveSlotManager.cs`)**:
  - Added NGO-synced Day tracking and an escalating `×3` 3-day rent quota (`$450 → $1,350 → $4,050 → $12,150...`) that automatically deducts from team/player balances at dawn after Day 3.
  - Added top-right `QuotaBadgePanel` on `GameHUD` (green when ready, gold normally, red on Day 3 if short), hardcore `WORKSHOP SEIZED` Game Over screen (deletes failed hardcore save slot and shows run stats), and full save/load persistence.

### [2026-12-11] - Hybrid Guided Onboarding Tutorial & 3D Waypoint Guide
- **Guided Tutorial System (`Assets/Scripts/Core/TutorialManager.cs`)**:
  - Added client-local, multiplayer-safe `TutorialManager` with a 9-step English onboarding flow covering the core bazaar loop: foraging a free boulder (`MiningPile`), gemological flashlight & spectrum inspection (`[F]`/`[T]`), precision saw cutting (`CuttingSawStation`), polishing (`BuffingWheelStation`), scale appraisal & selling (`AppraisalSideCounter`), browsing/haggling at Master Chen's stall (`TraderStall`), exploring workshop tools & charms (`WorkshopUpgradeStation`), touring fun gear & co-op gold sinks (`CuriositiesShop`), and opening Guild Exams & Contracts (`QuestManager` / `[J]`).
  - Built a procedural flat-shaded URP golden 3D downward waypoint arrow (`TutorialWaypointArrow`) that floats and rotates above each active target station, paired with zero-GC directional compass/distance updates on the HUD (`↑ Straight ahead`, `→ Turn right`, `← Turn left`, `↓ Behind you`) and synthesized completion chimes.
- **Hybrid Menu Entry Points & HUD Card (`GameMenuController.cs`, `GameHUD.cs`)**:
  - Added a standalone **`Tutorial (Guided)`** button on the Main Menu (launches a clean, unsaved local Host session directly into Step 1) and a **`Guided Tutorial: ON / OFF`** toggle in the New Game panel (auto-enabled for first-time players via `PlayerPrefs`).
  - Added a top-center `TutorialCardPanel` on `GameHUD` with automatic stacking below Auction/World Event banners, `[F1]` quick skip, and a Pause Menu **`Skip / Replay Guided Tutorial`** toggle.
- **Gameplay Step Hooks (`PlayerInteraction.cs`, `InspectionFlashlight.cs`, `CuttingSawStation.cs`, `BuffingWheelStation.cs`, `JadeTraderNPC.cs`)**:
  - Wired clean client-targeted tutorial notifications for mining, flashlight power/spectrum cycling, saw slicing, buffing completion, and Master Chen trades without affecting multiplayer authority.

### [2026-12-09] - Milestone 13 (QA Polish): UI Badge Unification, Live Mirror Camera, Court Collider & Photo Gallery Fix
**Branch**: `fannulain-branch`
- **Quest Board & Quest Journal UI Unification (`GameMenuController.cs`, `GameHUD.cs`)**:
  - Unified category badge pills (`CreateCategoryBadgePill` `146×34`) and action buttons (`122×38`) across both `QuestBoardPanel` and `QuestJournalPanel`, fixed washed-out `disabledColor` on the `Pinned` state button, removed redundant prefix tags in journal headers, and updated the HUD tracker footer prompt to `[J] Quest Journal`.
- **Dressing Mirror Reflection & Basketball Court Collider/Scoreboard Fix (`BazaarMirror.cs`, `SampleScene.unity`)**:
  - Repositioned `MirrorCamera` cleanly in front of `MirrorSurfaceQuad` (`+anchor.forward * 0.08f`), temporarily disabled the surface renderer during mirror capture, bound URP `_BaseMap` UV scale/offset `(-1, 1) / (1, 0)`, and switched `ClearFlags` to `Skybox` so real-time reflections display the player avatar & courtyard properly.
  - Replaced the inflated `CapsuleCollider` on `StoneBasketballCourt/CourtPad` with a flush convex `MeshCollider` (`topY = 0.075m`) and shortened `ScoreboardPost` (`Y = 0..0.88m`, tucked `Z = -2.07m`) below `ScoreboardPlaque` with forward-offset `ScoreboardText` so zero clipping occurs.
- **Compendium Photo Gallery Layout & Studio Render Fix (`GameMenuController.cs`, `CompendiumPhotoStudio.cs`)**:
  - Locked `CompendiumPanel` (`1160×680`), page containers (`520px`), spread columns (`512px`), and `PhotoCard_0..5` (`152px`) inside `128×128` gold-framed `RawImage` thumbnails so cards never overflow onto navigation buttons.
  - Switched temporary studio capture cleanup in `CompendiumPhotoStudio` to `DestroyImmediate` (preventing same-frame ghost occlusion across batch renders), applied `_BaseColor` tint when falling back to `M_Jade_Internal.mat`, calibrated studio lights (`3.2f` / `1.8–2.6f`), tightened 3/4 camera framing, and bumped cached portrait prefix to `v3_`.

### [2026-12-09] - Milestone 13: Quest Board & Journal Overhaul, Illustrated Compendium Book & Courtyard Hangouts
**Branch**: `fannulain-branch`
- **Exam-Only Zone Unlocks & Multi-Contract Co-op Quests (`ValleyZoneManager.cs`, `QuestManager.cs`, `GameMenuController.cs`, `PlayerInteraction.cs`, `SaveSlotManager.cs`)**:
  - Removed standalone rank unlock bypasses in `ValleyZoneManager` so expansion zones unlock strictly upon finishing Promotion Exams I–III, adding each required rank (`Cutter`, `MasterAppraiser`, `JadeTycoon`) as the 4th explicit requirement step inside `QuestManager`.
  - Replaced single-order cycling with 5 NGO-replicated `QuestContractState` board offers (`TimedRush`, `RareModifier`, `ChainOrder`) and up to 3 simultaneous active room contracts synced across peers, complete with `1.0s` rush countdowns, multi-stage chain progression (`Cut/Grind -> Carve/Polish -> Sell`), full `QuestBoardPanel` (`[E]`), and `[J]` `QuestJournalPanel` (with Pin/Abandon & HUD tracker toggle).
- **Illustrated Compendium Hardcover Book & 3D Photo Studio (`CompendiumPhotoStudio.cs`, `JadeCompendiumManager.cs`, `JadeTraderNPC.cs`, `TrophyShowcaseStation.cs`, `GameMenuController.cs`)**:
  - Added off-world `CompendiumPhotoStudio` capturing/caching `256×256` `RenderTexture` PNG snapshots to `Saves/Photos/<slotId>/` whenever exposed jade is sold on Master Chen's scale or mounted on `TrophyShowcaseStation` (up to `30` featured entries per slot, synced via scalar metadata without sending PNG bytes over NGO).
  - Transformed `[C]` `CompendiumPanel` into a two-section book (`Page 1` Field Bestiary matrix + `Pages 2+` 6-card `RawImage` Photo Gallery spreads with page navigation).
- **Courtyard Social Hangouts (`BazaarMirror.cs`, `StoneBasketballCourt.cs`, `CourtyardBenchSeat.cs`, `PlayerMovement.cs`, `PlayerVisuals.cs`, `RockImpactBreaker.cs`, `JadeFireworkLauncher.cs`, `SampleScene.unity`)**:
  - Built `BazaarMirrorStation` beside `CuriositiesStall` with proximity-gated `512×768` `RenderTexture` capture (`<= 4.5m`, `0` cost beyond `4.5m`) and temporary mirror avatar capture helpers on `PlayerVisuals`.
  - Built `StoneBasketballCourt` (`(10.60, 0, -10.80)`) with backboard, octagonal brass rim, `HoopRimTrigger`, NGO scoreboard + reset plaque, `5.6m` non-shattering throw guard in `RockImpactBreaker`, and `JadeFireworkLauncher.SpawnMiniCelebrationBurst` celebration bursts.
  - Added 4-seat `CourtyardBenchSeat` around `Campfire_Hearth` supporting seated free-look (`PlayerMovement`), procedural seated leg/hip pose (`PlayerVisuals`), disconnect cleanup, and `[Space / E]` stand-up exit.

### [2026-12-09] - Milestone 12: Living Valley Events, Tiered Hotspots & Strategic Gold Sinks
**Branch**: `fannulain-branch`
- **Timed & Rarity-Tiered Hotspots (`MiningHotspotManager.cs`, `MiningPile.cs`, `ProceduralRock.cs`)**:
  - Rebalanced quarry hotspot cadence to `120–240s` per unlocked zone (`30s` courtyard warmup, `75–150s` outer zones) scaled by Emperor's Phoenix Fan and Leyline Compass Charm, with strict expiration timers (`70s` `CommonGlow`, `58s` `RareSurge`, `48s` `MythicLeyline`) and `<= 15s` urgent beacon pulsing.
  - Added tiered crystal colors, prompt countdown badges, and `ProceduralRock.ServerApplyHotspotBonus` scaling rarity steps (`+0..+2`), value multipliers (`+25%..+75%`), modifier luck, and guaranteed traits on Mythic Leyline.
- **Wandering Motherlode & Elemental Valley Events (`WanderingMotherlodeOutcrop.cs`, `ValleyWorldEventManager.cs`, `DayNightCycleManager.cs`, `PlayerInteraction.cs`, `GameHUD.cs`, `AudioAssetGenerator.cs`)**:
  - Created NGO-synced `WanderingMotherlodeOutcrop` and `ValleyWorldEventManager` spawning a `95–120s` 4-extraction ephemeral emerald crystal outcrop in obstacle-validated clearings across unlocked zones (`+1` rarity, guaranteed modifier, `2.5x` Relic odds, sky beacon `M_MotherlodeBeaconBeam.mat`, SFX `SFX_MotherlodeChime.wav`).
  - Added `LightningStrike` (`90s` outcrop infusion guaranteeing `ThunderCharged` + `SFX_Thunderclap.wav`), `ValleyTremor` (`75s` high-rarity & Relic boost + `SFX_ValleyTremor.wav`), and `MoonlitJadeMist` (`90s` emerald-silver valley fog blend in `DayNightCycleManager` + `Moonlit`/`FrostCore` bias) with dedicated `GameHUD.WorldEventBanner`.
- **Workshop Talismans, Tabletop Exhibits & Night Auction Exclusives (`WorkshopUpgradeStation.cs`, `VipAuctionHouse.cs`, `JadeTraderNPC.cs`, `ShopCameraController.cs`, `GameMenuController.cs`, `SaveSlotManager.cs`)**:
  - Expanded `WorkshopUpgradeStation` to 8 slots (`3` Master Appraiser bench charms: `JadeAppraiserSeal`, `LuckyCicadaCharm`, `LeylineCompassCharm`; `2` Night Shadow Auction exclusives: `EclipseDragonAmulet`, `MoonlitMerchantTalisman`) with 4 front-shelf wooden plinths & carved exhibits on `UpgradeBenchStation` (`M_CharmJade.mat`).
  - Enabled `VipAuctionHouse` Night Shadow Auctions (`20:00+`) to feature exclusive Charms and `DeityRelic` pedestal lots, applied `MoonlitMerchantTalisman`'s `50%` Time Bell discount (`$200`) and `+15%` Night Market bonus alongside `JadeAppraiserSeal` (`+12%`) and `EclipseDragonAmulet` (`+15%`) in `JadeTraderNPC`, surfaced active buffs in `GameMenuController` Compendium, and persisted `workshopCharmMask` via `SaveSlotManager`.

### [2026-12-08] - Workstation Mounted-Rock Lock & Raycast Routing Fix
**Branch**: `fannulain-branch`
- **Station-Mounted Pickup & Desync Fix (`ProceduralRock.cs`, `PlayerInteraction.cs`, all 5 Workstations)**:
  - Added NGO-replicated `RockNetworkState.IsStationMounted` (`ProceduralRock.IsStationMounted` + `ServerSetStationMounted`) set when clamping/mounting onto `CuttingSawStation`, `WindowGrindingStation`, `CoreDrillingStation`, `CarvingLatheStation`, or `BuffingWheelStation` and cleared on slice, drill completion, eject, collect, or station reset.
  - Added `HoldsRock(ProceduralRock)` on all 5 workstations and routed `PlayerInteraction` raycasts hitting a mounted rock directly to its owning station, while blocking client pickup (`PickUpRock`) and server pickup RPCs (`RequestPickUpServerRpc`) so mounted rocks can never be stolen mid-process or teleported back on completion.

### [2026-12-08] - Milestone 11: Master Lapidary Forms, Rich Jade Taxonomy & Relics of the Jade Deity
**Branch**: `fannulain-branch`
- **Unified Master Carving Workshop & Watertight Meshes (`CarvingLatheStation.cs`, `LapidaryMeshGenerator.cs`, `PlayerInteraction.cs`)**:
  - Expanded `CarvingLatheStation` to cycle 6 blueprints via `[R]` before Pass 1 (`Pendant` `3x–5.5x`, `SignetRing` `4x–6.8x`, `Bangle` `6x–10x`, `JadeNecklace` `7x–11.2x`, `JadeFigurine` `8.5x–12.8x`, `CeremonialHat` `9.5x–14x`) with escalating pass counts (`3–6`) and chisel speeds (`1.15–1.85`).
  - Authored watertight, outward-winding (`EnsureOutwardShell`) flat-shaded procedural meshes for `CarvedRing`, `CarvedNecklace`, `CarvedFigurine`, `CarvedCeremonialHat`, `FlawedCarving`, `JadeDragonSeal`, `CelestialLotusOrb`, and `EmperorsPhoenixFan`, plus fixed `CarvedPendant` face winding and added cached mesh reuse.
  - Implemented the `< 40%` precision chisel failure outcome (`CraftedForm.FlawedCarving`, `0.60x–0.85x` value, excluded from Exam crafting credit & Trophy prestige) with bespoke Master Chen teasing commentary (`JadeTraderNPC.cs`).
- **Expanded Origins, Rarities & Stackable Jade Modifiers (`JadeQuality.cs`, `RockData.cs`, `ProceduralRock.cs`, `JadeInternalURP.shader`)**:
  - Added 2 new geological origins (`SnowPeakVein`, `ImperialSanctum`), 2 crust materials (`M_Crust_SnowPeak.mat`, `M_Crust_ImperialSanctum.mat`), and 2 `RockData` assets (`SnowPeakFrostBoulder.asset`, `ImperialSanctumBoulder.asset`) wired into `Quarry_Outcrop_3`, `LaoKeng_Outcrop_3`, and `VipAuctionHouse`.
  - Added 3 new rarity tiers (`IceWhite`, `HoneyAmber`, `CelestialEmerald`) with `JadeRarityUtility` logical tier ranking, plus `[Flags] JadeModifier` (`StarlightFlecked`, `DragonVein`, `FrostCore`, `ThunderCharged`, `AncientMoss`, `Moonlit`) with biome/night-market rolling, stacking value synergies (`1.12x` / `1.28x`), flashlight trait/lore readouts (`GameHUD.cs`), and custom shimmer/Fresnel shader accents (`JadeInternalURP.shader`, `ProceduralRock.ApplyJadeMaterialProperties`).
- **Relics of the Jade Deity, Trophy Auras & Compendium/Save Integration (`MiningPile.cs`, `TrophyShowcaseStation.cs`, `MiningHotspotManager.cs`, `QuestManager.cs`, `BazaarHandcart.cs`, `JadeCompendiumManager.cs`, `GameMenuController.cs`, `SaveSlotManager.cs`)**:
  - Added mythic Relic drops on quarry mining (`JadeDragonSeal`, `CelestialLotusOrb`, `EmperorsPhoenixFan`, `\$7,500–\$10,200` base value) that players can sell to Master Chen or mount on `TrophyShowcaseStation` to activate room-wide co-op buffs (`+20%` Appraisal Value, `+15%` Rare Trait Luck, `+25%` Hotspot Frequency & Lucky Vein odds).
  - Updated `QuestManager`, `BazaarHandcart`, `JadeCompendiumManager` (`netModifierMask`, `netRelicMask`), the 3-column `CompendiumPanel`, and `SaveSlotManager` JSON serialization with backwards-compatible records.

### [2026-12-08] - Milestone 10 (Follow-Up QA Polish): Tree Normals, Seamless Paths, Biome Colliders & Night Lanterns
**Branch**: `fannulain-branch`
- **Procedural Meshes & Terrain (`LowPolyMeshGenerator.cs`)**:
  - Reversed inverted triangle winding on pine/deciduous tree trunks and pine cone outer/underside faces so zero inside-out backface culling occurs.
  - Upgraded `GeneratePathRibbon` to a continuous mitered strip sharing loop/segment corner vertices, eliminating wedge gaps in the Zone 1 courtyard ring road and North Pass climb.
  - Refined `EvaluateExpandedValleyHeight` with a flat NE courtyard cottage pocket (`(13.2, 10.8)`, `r = 6.8m`), seamless North Pass ramp crest (`2.80m`), and widened Zone 4 mine tunnel mouth (`|Z| <= 5.4m`), plus added procedural `GenerateMountainCapMesh` for an organic faceted low-poly mountain peak above Zone 4.
- **Zone 1–4 Visual & Collider Fixes (`Milestone8Setup.cs`, `Milestone10Setup.cs`)**:
  - **Zone 1**: Relocated `House_01_LITE` (`(13.2, 0, 10.8)`) clear of cliffs, perimeter foliage, and `TraderStall`; added `8` perimeter courtyard lantern posts (`Courtyard_PerimeterLanterns`).
  - **Zone 2**: Removed water-overlapping `Path_RiverIslandTrails`, added grounded `RiverLandingDeck` pier + perpendicular `Bridge_EntryToIsland1` (`90°` zero-overlap junction), anchored `VineArch_Island1/2` with twin timber posts & knee braces down to the riverbed, and moved all lanterns, cattails, and bollards out of walkways.
  - **Zone 3**: Replaced inflated `CapsuleCollider` on `PassLandingCap` & `PeakCap_0..2` with convex `MeshCollider` matching visual geometry to `0.000m`; aligned North Pass ramp flush (`0.15m` step); un-squashed `RopeTie_L/R` vertical hangers onto `bridge.transform`; added catenary segmented ropes to `BuildPrayerFlagSpan`; relocated rocks/pines/flags/signposts clear of bridge landings; added miniature night lanterns to suspension bridge pylons.
  - **Zone 4**: Replaced boxy `Mine_MountainCrownA/B` cubes with faceted `MineMountainCapMesh.asset`, tucked `Mine_EntryBrow`/`Mine_EntryWall_N/S`, added staggered `MinePortalRock_0..9` boulders & timber lintel sealing the doorway with zero exterior holes or interior terrain wedges, and separated permanent `M_MineLantern.mat`.
- **Night-Reactive Lantern System (`DayNightCycleManager.cs`, `M_Stylized_Lantern.mat`)**:
  - Automatically turns off outdoor lantern lights & globe emission in daylight and smoothly ignites warm HDR golden glow across Zone 1, Zone 2, and Zone 3 lanterns during Dusk/Night via zero-GC `MaterialPropertyBlock` (excluding permanent Zone 4 mine lights & `MedievalTownLite_MAIN` atlas posts).
- **Final Cottage, Mountain Crown & Mine Sign Refinement (`LowPolyMeshGenerator.cs`, `Milestone8Setup.cs`, `Milestone10Setup.cs`)**:
  - Moved `House_01_LITE` slightly back to `(13.8, 0, 12.2)` inside a wider NE cottage meadow alcove (`r = 5.8m`), giving clean walking/visual clearance behind Master Chen's `TraderStall` canopy and slopes.
  - Replaced abrupt East tunnel cliff edges with smooth flanked slopes (`|Z| in 3.3..9.5`), added closed `-X` vertical brow skirt quads (`Y = 3.90..4.25m`) to `GenerateMountainCapMesh`, and tucked `Mine_EntryWall_N/S`, `Mine_NorthWall/SouthWall`, and `Mine_EntryBrow` completely inside the broad green mountain ridge.
  - Repositioned `MineWarningSign_0/1` to `(24.0, 0, ±2.85)` angled cleanly toward incoming miners with zero wall clipping.
  - Replaced separate `Mine_MountainCrown` (`MineMountainCapMesh.asset`) with one continuous `FacetedTerrain` East mountain (`>= 5.45..12.5m` clearance above cavern roof), doorway cutout + vertical `-X` brow skirt (`Y = 3.80m`) and `±3.95m` flank wings, monolithic airtight stone vestibule (`Mine_VestibuleWall_N/S`, `Mine_VestibuleCeiling`), recessed `Gate_LaoKeng`, flat mine rail dirt floor (`Y = 0.02m`), and `10/10` convex `MeshCollider` `MinePortalRock` boulders.

### [2026-12-08] - Milestone 10: Valley QA, Deeper Biome Stylization & Dedicated Appraisal Counter
**Branch**: `fannulain-branch`
- **Map Geometry, Collider & Material QA (`Milestone8Setup.cs`, `Milestone10Setup.cs`, `M_Stylized_Lantern.mat`)**:
  - Fixed `AddZoneLanternPost` to use `localPosition`, eliminating `BridgeLantern_E`/`BridgeLantern_W` stray placement inside the central courtyard.
  - Replaced center-crossing bridges with trimmed shore-to-shore (`BuildTrimmedTimberBridge` in Zone 2) and rim-to-rim (`BuildTrimmedSuspensionBridge` in Zone 3) bridges with shortened `SafetyGuard_L/R` walls so every island and snowy peak is completely unobstructed; fixed `PeakSnowBlanket_0..2` & `PassLandingSnow` elevation so white snow sits crisply atop the peaks.
  - Added trunk `CapsuleCollider`s to all `33/33` pine and deciduous trees, removed degenerate zero-scale `Glass_01` `BoxCollider` inside `HouseWall_11_LITE` (`0` runtime collider warnings), grounded `House_01_LITE`, and calibrated `M_Stylized_Lantern.mat` diffuse luminance (`0.86 -> 0.59`).
- **Dedicated Appraisal Side-Counter (`JadeTraderNPC.cs`, `PlayerInteraction.cs`, `Milestone10Setup.cs`)**:
  - Removed the cramped `AppraisalScalePlate` and decorative prop colliders from `TraderStall`, evenly spaced `MarketSlot_0..3`, shifted `TrophyShowcaseStand` (`(7.4, 0, 10.1)`), and constructed standalone **`AppraisalSideCounter`** (`(9.45, 0, 7.85)`) with flush tabletop collider (`top = 0.925m`), emerald velvet weighing mat, desk lamp, and smoothly tilting two-pan brass balance scales (`ScaleBeamPivot` / `ScaleLeftPan` / `ScaleRightPan`).
  - Replaced `Physics.OverlapSphere` with zero-GC `OverlapSphereNonAlloc` and added direct `[E]` placement (`RequestPlaceCarriedRockOnScaleServerRpc`) onto the velvet weighing tray while carrying jade.
- **4-Biome Micro-Dressing (`Milestone10Setup.cs`, `M_FlagstoneGrey`, `M_MossReed`, `M_FlagCrimson`, `M_FlagTeal`)**:
  - **Zone 1**: Aligned granite flagstone hub pads, raised `Carpet_01`, Market Plaza lantern garland, tea table + jade teapot, and stacked cargo crates.
  - **Zone 2**: Riverside reeds with cattails, mooring bollards with rope coils, dock crates, pier lanterns, and shore stepping slabs.
  - **Zone 3**: 3-tier alpine stone cairns, mountain prayer-flag garlands, and weathered trail signpost.
  - **Zone 4**: Mine warning signposts, jade-filled ore wheelbarrow, spare timber beams, cable winch spool, and glowing floor/ceiling stalagmite/stalactite formations.

### [2026-12-06] - Planning Update: Milestones 10–14 Roadmap Defined
**Branch**: `fannulain-branch`
- **Detailed Polish, Depth & Optimization Roadmap (`Docs/Implementation Plan.md`, `README.md`)**:
  - Structured next-phase improvements into 5 cohesive milestones: **Milestone 10** (map QA, Zone 3 bridges, tree colliders, biome micro-dressing, dedicated Master Chen appraisal counter), **Milestone 11** (expanded unified Carving Workshop + flawed outcomes + rich modifiers + *Relics of the Jade Deity*), **Milestone 12** (rarer/tiered timed hotspots, wandering motherlodes, elemental world events, charms & Night Auction exclusives), **Milestone 13** (exam-only zone locks, `1–3` shared co-op contracts & `[J]` Quest Journal, Bestiary + `RenderTexture` photo gallery Compendium Book, dressing mirror, stone basketball court & bench sitting), and **Milestone 14** (Unity 6 / URP / NGO optimization pass).

### [2026-12-05] - Milestone 9: Bazaar Toys, Cosmetics & Co-op Fun (Gold Sinks)
**Branch**: `fannulain-branch`
- **Curiosities & Novelty Stall (`CuriositiesShop.cs`, `ShopCameraController.cs`, `Milestone9Setup.cs`, `SaveSlotManager.cs`)**:
  - Built `CuriositiesStall` (`(4.2, 0, 12.6)`) with close-up Shop Focus Camera browsing (`EnterCuriositiesFocus`: `[A]`/`[D]`/scroll cycling across tabletop exhibits with gold selection marker, `[E]`/`[B]` purchase/equip/recall, auto-hiding FP megaphone during focus) across `9` gold sinks (`ShrinkElixir $350`, `GiantElixir $550`, `BrassMegaphone $650`, repeatable `JadeFireworkPack $200` for `+5` rockets, `HandcartUnlock $450`, and `4` Artisan Costumes `$300–$1,200`) plus full JSON save persistence.
- **Size Elixirs & Synchronized Artisan Costumes (`PlayerToysController.cs`, `PlayerMovement.cs`, `PlayerVisuals.cs`, `GameHUD.cs`)**:
  - Added foot-anchored owner-replicated scaling (`0.45x` tiny artisan / `1.65x` towering tycoon on `[X]`), dynamically scaling `CharacterController` bounds, camera eye-height, movement stride/jump height, and footstep/emote audio pitch.
  - Added `[U]`-cycled Humanoid-bone-attached URP outfits (`SilkCap`, `MinerHelmet` with headlamp light, `AppraiserLoupe`, and ceremonial `TycoonRobe` + crown) synced to remote peers and tracked cleanly on bottom-left `ToysStatusPanel`.
- **Vivox Proximity Megaphone (`ProximityVoiceManager.cs`)**:
  - Added `[N]` toggleable Brass Megaphone prop (3rd-person left hand + sleek FP corner bullhorn) boosting microphone gain (`+6 dB`) and dynamically switching Vivox 3D positional range from `24m / 4m` to `85m / 18m` with gold `MEGAPHONE 85m [N]` HUD indicator.
- **Celebration Jade Fireworks & Multi-Boulder Handcart (`JadeFireworkLauncher.cs`, `BazaarHandcart.cs`, `ValleyHazardRespawn.cs`, `PlayerInteraction.cs`, `AudioAssetGenerator.cs`, `GameMenuController.cs`)**:
  - Implemented `[K]` server-synced sky rockets with ascending spark trails, faceted low-poly URP emerald/lavender/gold `ParticleSystem` bursts, flash point lighting, and synthesized `SFX_FireworkLaunch.wav` / `SFX_FireworkBoom.wav`.
  - Built pushable `5`-boulder wooden `BazaarHandcart` (`(-7.2, 0, -7.8)`) with terrain-hugging `NetworkTransform` sync, spinning spoked wheels, `[E]` load/push, `[R]` unload (fixing duplicate spawn checks on `ProceduralRockGenerator`), `[B]` shrunken (`0.45x`) teammate ride seat, hazard respawn recall, plus `SFX_ElixirDrink.wav`, `SFX_MegaphoneClick.wav`, and `SFX_Footstep.wav`.

### [2026-12-05] - Milestone 8 (Rework): Impassable Mountain Valley, Stylized Biomes, Clear Paths & Paid Time Bell
**Branch**: `fannulain-branch`
- **Paid Courtyard Time Bell (`DayNightCycleManager.cs`, `PlayerWallet.cs`)**:
  - Updated `TimeBellStation` (`bellRingCost = 400`) to require `$400` via server-authoritative `PlayerWallet.ServerTrySpendMoney` deduction (plus insufficient-funds toast notification) so advancing between Day and Night Lantern Market serves as a balanced gold sink.
- **Unobstructed Courtyard Paths & Trophy Relocation (`Milestone8Setup.cs`)**:
  - Built a clean `6.2m` Courtyard Ring Road and 4 unobstructed radial dirt spokes circling a compact central Campfire hearth island (`Campfire_Hearth` + `CourtyardSeating`), ensuring zero stations or hearths block walking routes; relocated `TrophyShowcaseStand` directly beside Master Chen's `TraderStall` in East Market Plaza and separated the 5-station NW Craft Hub cleanly along the perimeter.
- **Impassable Mountain Perimeter & Diegetic Environmental Barriers (`LowPolyMeshGenerator.cs`, `ValleyZoneGate.cs`, `ValleyHazardRespawn.cs`)**:
  - Rebuilt `ExpandedValleyTerrain.asset` (`~144m x 144m`) encircled by steep `>70°` mountain cliffs so players cannot circumvent locked zones; replaced plain pass gates with wall-to-wall `ValleyBarrierStyle` obstacles (`BrokenBridge`, `Rockslide`, `FloodedMineBlockade`) that animate open/restored on Exam or Rank unlock, plus `ValleyHazardRespawn` safety teleporters in the unswimmable river and alpine chasm.
- **4 Stylized Biomes (`Milestone8Setup.cs`, `Assets/Materials/M_*.mat`)**:
  - **Zone 1 (Central Meadow Valley)**: Low-poly trees, multi-clump bushes (`GenerateLowPolyBush`), courtyard boulders, and `3` Starter Quarries.
  - **Zone 2 (Hpakant Riverbed Archipelago)**: `3` flat river islands connected by timber footbridges (`localPosition`/`localRotation` placement), hanging vine curtains, floating V-notch water lily pads (`GenerateLilyPad`), and pink lotus blossoms.
  - **Zone 3 (Snowy Highland Peaks)**: Cleared North rockslide pass leading onto `3` elevated snow-dusted peaks joined by `3` rope suspension bridges with alpine pines and boulders over a deep chasm.
  - **Zone 4 (Subterranean Old Mine *Lao Keng*)**: `100%` enclosed dark slate underground cavern (`Mine_FloorSlab`, `Mine_CeilingSlab`, `Mine_NorthWall`/`SouthWall`/`BackWall`, `Mine_MountainCrownA/B` with zero sky/terrain leaks), heavy timber support arches, warm hanging lanterns, steel mine rails with wooden sleepers, `2` ore-filled minecarts, propped pickaxes, yellow hardhats, and glowing emerald veins.

### [2026-12-05] - Milestone 8: Expanding Valley Locations, Trophy Showcase & Day/Night Bazaar
**Branch**: `fannulain-branch`
- **Spacious Courtyard Re-Layout & Rotating Mining Hotspots (`Milestone8Setup.cs`, `MiningPile.cs`, `MiningHotspotManager.cs`, `ProceduralRock.cs`)**:
  - Re-arranged the central courtyard with generous `3.5–4.5m` walkable aisles: grouped Craft Hub + Trophies along the North arc, Master Chen's Stall + Upgrade Bench + Quest Board + Time Bell along the East Market Plaza, standalone VIP Auction Terrace to the South, and 3 Starter Quarry outcrops along the West edge.
  - Added server-authoritative `MiningHotspotManager` rotating `ValueSurge (+35% Value)` and `LuckyVein (+1 Rarity Tier)` crystal beacons across outcrops in every zone (`ProceduralRock.ServerApplyHotspotBonus`).
- **Seamless Valley Expansions (`LowPolyMeshGenerator.cs`, `ValleyZoneManager.cs`, `ValleyZoneGate.cs`, `QuestManager.cs`, `PlayerProgression.cs`)**:
  - Expanded terrain into a single-scene `~115m x 115m` valley (`ExpandedValleyTerrain.asset`) with 3 seamless gated expansion regions unlocking on Exam completion OR matching `LapidaryRank`: **Hpakant Riverbed** (West, timber bridge & turquoise water + `3` outcrops), **Highland Mountain Quarry** (North, climbable ramp to `+3.0m` cliff plateau + `3` outcrops), and **Old Mine *Lao Keng* Vault** (East, lowering carved stone seal, glowing seam crystals + `3` high-tier outcrops); fixed `GeneratePathRibbon` quad winding so dirt walkways render crisply from above.
- **Trophy Showcase Stand & Collector's Jade Compendium (`TrophyShowcaseStation.cs`, `JadeCompendiumManager.cs`, `GameMenuController.cs`, `JadeTraderNPC.cs`)**:
  - Built 3-pedestal velvet `TrophyShowcaseStand` with NGO-synced rotating 3D preview meshes and up to `+12%` appraisal prestige bonus on scale sales (`[+X% Trophy]`).
  - Added Collector's Jade Compendium (`[C]` hotkey + Pause Menu button) tracking discovered origins, rarities, crafted forms, highest single sale, unlocked valley zones, and trophy prestige.
- **Dynamic Day/Night Cycle & Night Shadow Auctions (`DayNightCycleManager.cs`, `VipAuctionHouse.cs`, `GameHUD.cs`, `SaveSlotManager.cs`, `AudioAssetGenerator.cs`)**:
  - Added 8-minute synchronized Day/Night cycle (`5m` day / `3m` dusk+night) with courtyard `TimeBellStation` (`[E]` to advance day/night), top-right `TimeBadgePanel`, automatic lantern glow ramping, Night Shadow Auctions at `VipAuctionPavilion`, synthesized `SFX_TimeBell.wav` & `SFX_GateUnlock.wav`, and full JSON persistence in `SaveSlotManager.cs`.

### [2026-12-05] - Milestone 7: Interactive Shop Camera, Bargaining & Quest System
**Branch**: `fannulain-branch`
- **Rank-Scaled Merchant Bargaining (`JadeTraderNPC.cs`)**:
  - Added server-authoritative one-attempt-per-boulder haggling (`RequestHaggleDisplayRockServerRpc` / `TryHaggleDisplayRockLocal` / `NotifyHaggleResultClientRpc`), scaling success rates and discounts with `LapidaryRank` (`Apprentice 45%/10%`, `Cutter 60%/12%`, `Master Appraiser 75%/14%`, `Jade Tycoon 85%/15%`) and triggering Master Chen animations (`Appraise`/`Greet`).
- **Cinematic 360° Shop Focus Camera & HUD (`ShopCameraController.cs`, `PlayerInteraction.cs`, `PlayerMovement.cs`, `PlayerVisuals.cs`, `InspectionFlashlight.cs`, `GameHUD.cs`, `GameMenuController.cs`)**:
  - Pressing `[E]` on Master Chen, his stall counter, display boulders, or `UpgradeBenchStation` glides the camera into close-up focus clamped cleanly to the courtyard counter-front arc without freezing multiplayer; supports `[A]`/`[D]`/scroll lot switching, `[L-Click]` drag `360°` boulder rotation, `[F]`/`[T]` direct torch inspection, `[H]` haggle, `[B]` boulder purchase (separating Talk to Master Chen onto `[R]` and guarding against same-frame `[E]` input bleed), and automatic lot shifting if a remote peer claims a viewed rock.
  - Added `ShopFocusPanel` and dynamic `DialoguePanel` vertical stacking above it in `GameHUD`, `[Esc]` shop-focus exit priority in `GameMenuController`, and updated Controls & Guide documentation.
- **Networked Two-Tier Quest & Co-op Order System (`QuestManager.cs`, `QuestBoardStation`, `SaveSlotManager.cs`, Lapidary Stations)**:
  - Implemented `QuestManager` (`NetworkBehaviour`) with three fixed anti-RNG **Promotion Exams** (`Cutter +$250`, `Master Appraiser +$600`, `Jade Tycoon +$1,500`), repeatable room-wide **Co-op Collector Orders** (`+30%–50%` + flat bonus cash, `[R]` board refresh with `12s` cooldown), `[J]`-toggleable `QuestTrackerPanel`, hooks across all crafting/upgrade/auction/scale loops, and full JSON save persistence.
  - Added `Milestone7Setup.cs`, wired `QuestManager` audio in `AudioAssetGenerator.cs`, attached `ShopCameraController` to `Player.prefab`, and built the low-poly `QuestBoardStation` (`(-5.85, 0, -2.95)`) with `M_QuestParchment.mat` in `SampleScene.unity`.

### [2026-12-05] - Milestone 6: Character Animations, Multiplayer Sync & Expressive Bazaar
**Branch**: `fannulain-branch`
- **Multi-Layer Animator Controllers & UpperBody Mask (`Milestone6AnimationSetup.cs`, `UpperBodyMask.mask`, `PlayerAnimatorController.controller`, `TraderAnimatorController.controller`)**:
  - Replaced basic Player controller with a 2D Freeform Directional `Locomotion` BlendTree (`Idle`, `RunForward`, `Sprint`, `RunBackward`, `StrafeLeft`, `StrafeRight`), `JumpStart`/`Falling`, triggered one-shots (`Mining`, `Throw`, `Interact`, `EmoteCelebrate`, `EmotePoint`), and a Layer 1 `UpperBody` override state machine (`Empty`, `Carrying`, `Working`) masked via `UpperBodyMask.mask`.
  - Built `TraderAnimatorController.controller` with `Idle`, `Greet`, `Appraise`, and `Celebrate` reaction states for Master Chen.
- **Networked Locomotion, Third-Person Torch Beam & Co-op Emotes (`PlayerVisuals.cs`, `PlayerMovement.cs`, `InspectionFlashlight.cs`, `PlayerInteraction.cs`, `GameHUD.cs`, `GameMenuController.cs`)**:
  - Synchronized `MoveX/Z`, `Speed`, `IsGrounded`, `IsSprinting`, `IsCarrying`, `IsWorking`, `LookPitch`, and handheld flashlight state (`netTorchOn`/`netTorchMode`) across NGO peers, plus first-person `FPHands` subtle bob/carry/recoil motion and `LateUpdate` pitch/wave/applaud Humanoid bone overlays.
  - Added visible `ThirdPersonTorch` prop (`SpotLight` + translucent `Particles/Unlit` `TorchBeamCone`) aimed along remote players' gaze and tinted dynamically to Warm/Cool/UV inspection modes.
  - Added `[G]` / `[1–4]` Emote Wheel Bar in `GameHUD` (`EmoteWheelPanel`) with networked Wave, Point, Applaud, and Celebrate emotes backed by newly synthesized audio (`SFX_EmoteClap.wav`, `SFX_EmoteCheer.wav`).
- **Animated Master Chen NPC (`MasterChenAnimator.cs`, `JadeTraderNPC.cs`, `SceneSetupHelper.cs`, `AudioAssetGenerator.cs`)**:
  - Added client-side nearest-player head/neck look-at tracking and synced reaction RPCs for greets, table purchases, scale appraisals, and high-tier jade celebrations; wired assets into `Player.prefab`, `SampleScene.unity`, and `SceneSetupHelper.cs`.

### [2026-12-04] - Roadmap Expansion (Milestones 6–9)
**Branch**: `fannulain-branch`
- **Detailed Future Milestones (`Docs/Implementation Plan.md`, `README.md`)**:
  - Planned **Milestone 6**: Networked character locomotion/carry/crafting/flashlight-beam animations, `[G]` co-op emotes, and animated Master Chen NPC.
  - Planned **Milestone 7**: Interactive `360°` close-up Shop Focus Camera (`[E]`/`[A]`/`[D]` + close-up torch inspection), Rank-scaled bargaining, anti-RNG Promotion Exams, and shared co-op Collector Orders Board.
  - Planned **Milestone 8**: Seamless single-scene valley expansion (Hpakant Riverbed, Highland Mountain Quarry, Old Mine *Lao Keng* Vault), Masterpiece Trophy Showcase + Collector's Jade Compendium, and Day/Night cycle with Night Lantern Shadow Auctions.
  - Planned **Milestone 9**: Co-op Bazaar gold sinks including Shrink/Giant size pills, Vivox 80m+ Megaphone integration, synced Artisan Costumes & Hats, celebration Jade Fireworks, and a multi-boulder wooden handcart.

### [2026-12-04] - Milestone 5: Economy, Progression & Metagame
**Branch**: `fannulain-branch`
- **Specialized Geological Boulder Origins (`RockData.cs`, `ProceduralRock.cs`, `Milestone5Setup.cs`)**:
  - Added `BoulderOrigin` enum (`RiverGravel`, `MountainQuarry`, `MoSha`, `OldMineLaoKeng`) and `BoulderOriginUtility`, replicated across NGO via `RockNetworkState` and persisted in `SaveSlotManager.SavedRockRecord`.
  - Created two new origin `RockData` assets and URP Lit crust materials (`MountainQuarryBoulder.asset` + `M_Crust_MountainQuarry.mat`, `OldMineLaoKengBoulder.asset` + `M_Crust_OldMineLaoKeng.mat`) alongside origin tuning for all existing boulder presets.
- **Player Progression & Ranks (`PlayerProgression.cs`, `JadeTraderNPC.cs`, `CarvingLatheStation.cs`, `GameHUD.cs`, `Player.prefab`)**:
  - Added server-authoritative `PlayerProgression` tracking lifetime earnings, sales count, and crafted items from `Apprentice` -> `Cutter` (`+5%`) -> `Master Appraiser` (`+12%`) -> `Jade Tycoon` (`+20%`), displaying progress in a symmetrical `RankBadgePanel` beneath `WalletPanel` and firing rank-up celebration toasts.
- **Networked Workshop Tool Upgrades (`WorkshopUpgradeStation.cs`, `InspectionFlashlight.cs`, `CuttingSawStation.cs`, Lapidary Stations, `SaveSlotManager.cs`)**:
  - Added `WorkshopUpgradeStation` on `UpgradeBenchStation` (`(-5.6, 0, 0.2)`) with `[R]` catalog cycling and `[E]` server-authoritative upgrades: **High-Power 365nm UV Torch** (`$450`, `4.5m` range, `UV 365NM PRO` deep clarity/crack scan, partial tape penetration), **Laser-Guided Wire Saw** (`$950`, `1.35s` cut, `115%` yield retention, glowing `LaserGuideBeam`), and **Automated Hydraulic Clamps** (`$1,400`, auto-start/retract saw + `+25%` station speed and widened precision sweet spots).
  - Extended `SaveSlotManager` JSON save data to persist Host rank totals and unlocked workshop upgrades cleanly across sessions.
- **High-Stakes VIP Auction Pavilion (`VipAuctionHouse.cs`, `GameHUD.cs`, `PlayerInteraction.cs`, `AudioAssetGenerator.cs`, `SampleScene.unity`)**:
  - Built cozy emerald-and-gold `VipAuctionPavilion` at `(5.8, 0, -2.95)` featuring rotating certified pedestal lots (`OldMineLaoKeng`, `MoSha`, `MountainQuarry`), `[E]` Start/Bid & `[B]` Jump Bid interactions, `7s` anti-snipe extensions, dynamic NPC rival bidders (*Baron Wu*, *Lady Lin*, *Collector Zhao*, *Merchant Song*), NGO multiplayer bidding, winner delivery, top-center `VipAuctionBanner` HUD ticker, and synthesized audio (`SFX_AuctionGavel.wav`, `SFX_UpgradeChime.wav`).

### [2026-12-03] - Milestone 4: Lapidary Crafting & Processing Mini-Games
**Branch**: `fannulain-branch`
- **Procedural Lapidary Geometry & Extended Rock Sync (`LapidaryMeshGenerator.cs`, `ProceduralRock.cs`, `JadeTraderNPC.cs`)**:
  - Created `LapidaryMeshGenerator.cs` generating watertight flat-shaded low-poly meshes for *Kāi Chuāng* window patches, chamfered cylindrical jade cores, octagonal heirloom pendants, and faceted torus bangles.
  - Extended `RockNetworkState` and `ProceduralRock` with `HasWindow`, `WindowQuality`, `PolishLevel`, `CraftedForm`, `CraftQuality`, and `HasCoreDrilled`, plus server-authoritative mutations, `KaiChuangWindow` child visual, `_Smoothness` polish rendering, and jewelry/polish multipliers (`1.8x–2.6x` core, `3x–5.5x` pendant, `6x–10x` bangle, `+35%` mirror polish).
  - Updated `JadeTraderNPC` appraisal scale to accept and break down windowed boulders, drilled cores, carved jewelry, and mirror-polished jade.
- **Lapidary Mini-Game HUD (`GameHUD.cs`)**:
  - Added reusable `LapidaryMiniGamePanel` with progress bar, configurable green sweet-spot zone, live indicator needle, and control badges (`ShowMiniGame` / `HideMiniGame`).
- **Four Networked Lapidary Workstations (`WindowGrindingStation.cs`, `CoreDrillingStation.cs`, `CarvingLatheStation.cs`, `BuffingWheelStation.cs`, `PlayerInteraction.cs`)**:
  - **Window Grinding (*Kāi Chuāng*)**: Hold `[E]` heat-management mini-game exposing a coin-sized jade window on raw boulders and stripping tape wrapping.
  - **Core Drilling Press**: Hold `[E]` pressure-zone mini-game extracting a new networked cylindrical jade core from saw-cut slabs.
  - **Bangle & Pendant Carving Lathe**: `[R]` toggles Pendant vs Bangle recipe and `[E]`/`[Space]` times oscillating chisel passes to morph slabs/cores into finished jewelry.
  - **Diamond Buffing Wheel**: Hold `[E]` mirror-polishing station raising `_Smoothness` and value (`+35%`) across all NGO peers.
- **Courtyard Assembly & Workshop Audio (`LapidaryStationsSetup.cs`, `AudioAssetGenerator.cs`, `SceneSetupHelper.cs`, `SampleScene.unity`)**:
  - Built all 4 low-poly stations in `SampleScene.unity` with `NetworkObject`, `ParticleSystem` FX, and 4 newly synthesized spatial WAV clips (`SFX_GrinderBurr_Loop`, `SFX_CoreDrill_Loop`, `SFX_LatheChisel_Hit`, `SFX_BuffingWheel_Loop`); cleaned 12 stale stacked `Rock_*` objects at Master Chen's counter.
- **Accidental Disconnect & Lobby Camera Fixes (`NetworkUI.cs`, `LobbyCameraController.cs`, `ProceduralRock.cs`, `PlayerInteraction.cs`)**:
  - Fixed IMGUI `GUIUtility.keyboardControl` focus bug in `NetworkUI.cs` where pressing `[Space]` after clicking `Host` triggered `Disconnect` and despawned the player/camera/wallet; hid the `Disconnect` button while cursor is locked (`[Esc]` unlocks it) and ignored IMGUI `Space`/`Return` events during locked gameplay.
  - Added `LobbyCameraController` on `LobbyCamera` in `SampleScene.unity` (and `SceneSetupHelper.cs`) to provide an active `Camera` and `AudioListener` before connecting or after disconnecting, preventing `"No cameras rendering"` HUD blackouts and missing listener warnings.
  - Migrated legacy pre-sliced scene rocks (`isSliced && CraftedForm.RawBoulder` -> `CraftedForm.CutSlab`) in `ProceduralRock` and updated the `"Holding: ..."` prompt in `PlayerInteraction.cs` to display `GetDisplayLabel()` and estimated jade value.
- **HUD Canvas Isolation, Reload-Safe Resets & Live Diagnostics (`GameHUD.cs`, `LobbyCameraController.cs`, `PlayerMovement.cs`, `NetworkUI.cs`, `PlayerWallet.cs`, `ProceduralRockGenerator.cs`, `RockVFXManager.cs`)**:
  - Isolated persistent HUD elements (`WalletPanel` and `CrosshairRing`) onto a dedicated `GameHUDStaticCanvas` (`sortingOrder = 51`), separate from `GameHUDCanvas` dynamic/animated panels (`DialoguePanel`, `InteractionPrompt`, `TorchInspectionPanel`, `LapidaryMiniGamePanel`, `TransactionToast`).
  - Hardened `GameHUD` lifecycle (`InitializeIfNeeded` on pre-`Awake` `EnsureExists`, `OnDestroy` cleanup), TMP dialogue typewriter (`ForceMeshUpdate`, `int.MaxValue` completion, sprite-backed `Divider` and `GaugeMarker`), and added `[F9]` HUD diagnostic snapshot (`LogDiagnosticSnapshot`) with automatic static-canvas/wallet recovery.
  - Added `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` static resets to `GameHUD`, `PlayerWallet`, `ProceduralRockGenerator`, `RockVFXManager`, and `LobbyCameraController` for `Reload Domain disabled` Play Mode safety, plus `LobbyCameraController.RefreshActiveState()` handoff hooks in `PlayerMovement` and `NetworkUI`.
- **Full Cozy Bazaar Game UI System (`GameMenuController.cs`, `GameSettingsManager.cs`, `SaveSlotManager.cs`, `GameHUD.cs`, `SampleScene.unity`)**:
  - Built `GameMenuController` (`MenuState`: MainMenu, NewGame, LoadGame, JoinMultiplayer, Settings, ControlsGuide, PauseMenu, InGame) matching the `GameHUD` emerald-and-gold palette over a swaying `LobbyCamera` vista with an InputSystem `EventSystem`.
  - Added Main Menu with dynamic `Continue`, `New Game` (save name, Standard/Artisan/Hardcore starting cash, port), scrollable `Load Game` (save metadata, Load, confirm-Delete), `Join Multiplayer` (IP + Port + connect/cancel/timeout handling), two-column `Settings` (Master/Ambient/SFX volumes, Mouse Sensitivity, Invert Y, Display Resolution, Window Mode, Graphics Quality, VSync, FOV), `Controls & Guide`, and `Quit Game`.
  - Added `[Esc]` Pause Menu (`Resume Game`, `Save Game`, `Settings`, `Controls & Guide`, `Return to Main Menu`, `Quit Game`) with 60s Host autosave and live gameplay input/flashlight/interaction gating without `Time.timeScale = 0` so multiplayer stays synchronized.
  - Added `GameSettingsManager` (`PlayerPrefs` persistence + `OnSettingsChanged`) and `SaveSlotManager` (JSON save slots under `Application.persistentDataPath/Saves` restoring Host cash and procedural/crafted rocks server-authoritatively).
  - Added `GameHUD.SetHudVisible(bool)` and top-left `SessionBadge` pill (`Host · SaveName · Players | [Esc] Menu`) while deferring legacy `NetworkUI.OnGUI()` whenever `GameMenuController` is active.
- **Unity Vivox 3D Proximity Voice Chat (`ProximityVoiceManager.cs`, `GameSettingsManager.cs`, `GameMenuController.cs`, `GameHUD.cs`, `SceneSetupHelper.cs`, `SampleScene.unity`)**:
  - Installed `com.unity.services.authentication` `3.9.1` alongside `com.unity.services.vivox` `16.13.0` for UGS-backed Vivox authentication.
  - Added `ProximityVoiceManager` (`NetworkBehaviour` on `VoiceChatManager` in `SampleScene.unity`) running `UnityServices -> Authentication -> VivoxService` init, server-synced 3D positional audio channels (`ConversationalDistance = 4m`, `AudibleDistance = 24m`, `InverseByDistance`), 10 Hz `Set3DPosition` updates, Open Mic `[M]` Mute/Unmute by default, and Inspector/Settings Push-to-Talk `[V]`.
  - Extended `GameSettingsManager` and `GameMenuController` `SettingsPanel` with **Voice Chat (Vivox 3D Proximity)** controls (`Microphone Device` stepper, `OPEN MIC [M]` / `PTT [V]` toggle, `Mic Input Gain`, and `Voice Chat Volume`), added `VoiceStatusBadge` in `GameHUD`, and updated `ControlsPanel`.

### [2026-12-03] - Documentation Restructuring & Milestone 3 Multiplayer + Workshop Audio
**Branch**: `fannulain-branch`
- **Documentation Split (`Docs/` + Lean `README.md`)**:
  - Extracted detailed requirements, technical architecture, roadmap, and changelog out of `README.md` into `Docs/SRS.md`, `Docs/Architecture.md`, `Docs/Implementation Plan.md`, and `Docs/Changelog.md`.
  - Refactored `README.md` into a concise entry point with links to `Docs/`, updated Controls table, and Milestone overview; updated `GEMINI.md` living-documentation rules.
- **Networked Cutting Station (`CuttingSawStation.cs`)**:
  - Converted `CuttingSawStation` to `NetworkBehaviour` (`[RequireComponent(typeof(NetworkObject))]`) with `NetworkVariable<SawState>`, `NetworkVariable<float>` arm travel progress, and `NetworkVariable<NetworkObjectReference>` clamped rock reference.
  - Added server-authoritative `ServerLoadRock`, `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]` (`RequestStartCutServerRpc`, `RequestResetStationServerRpc`), network spawning of sliced `pieceB` halves, and 3D spatialized clamp/grind/chime `ClientRpc` audio feedback.
- **Networked Trader, Appraisal Scale & Per-Player Wallet (`JadeTraderNPC.cs`, `PlayerWallet.cs`)**:
  - Converted `PlayerWallet` to `NetworkBehaviour` attached to `Assets/Player.prefab` with server-authoritative `NetworkVariable<int> netCash`, per-client lookup (`GetForClient`), and targeted owner transaction toasts (`NotifyTransactionClientRpc`, `NotifyToastClientRpc`, backed by `GameHUD.ShowToast`).
  - Converted `JadeTraderNPC` to `NetworkBehaviour`: display boulders now spawn and restock server-authoritatively on `OnNetworkSpawn()`, purchases deduct cash from the buyer's wallet and place the boulder into their hands (`RequestBuyDisplayRockServerRpc`, `RequestBuyFirstAvailableServerRpc`), and scale appraisal (`RequestSellPlacedSlicesServerRpc`) deduplicates multi-collider hits, despawns sold pieces over NGO, credits the seller, and plays coin/dialogue feedback.
- **Player-to-Player Rock Handoff / Swap (`PlayerInteraction.cs`)**:
  - Added `[E]` player-to-player rock handoff and two-player rock swap (`RequestHandOffRockServerRpc`), sliced-rock clamping guard at the saw station, and `PlayInteractionAudioClientRpc` pickup/drop/handoff sound effects.
- **Rock Network Fixes & Compiler Cleanup**:
  - Updated `ProceduralRock.ApplyNetworkState` to assign `rockData.crustMaterial` prior to local slicing and preserve `isKinematic` while a rock is carried (`!nt.enabled`).
  - Made `RockImpactBreaker.OnCollisionEnter` server-authoritative in multiplayer and added `ProceduralRock.BroadcastSmashEffectClientRpc` for remote VFX and 3D smash audio.
  - Resolved `CS0414` warning in `InspectionFlashlight.cs` via `IsInspectingTapeRock` property.
- **Workshop & Bazaar Soundscapes (`AudioAssetGenerator.cs`, `BazaarSoundscape.cs`)**:
  - Generated 10 deterministic PCM `.wav` assets in `Assets/Audio/` (`SFX_SawBladeGrind_Loop`, `SFX_SawMotorSpin`, `SFX_SliceSuccess`, `SFX_RockImpactSmash`, `SFX_RockPickupDrop`, `SFX_QuarryMine`, `SFX_CoinTrade`, `SFX_FlashlightClick`, `AMB_BazaarValley_Loop`, `AMB_CampfireCrackle_Loop`) configured with Unity 6 `AudioImporter` settings (`forceToMono` for 3D SFX, Vorbis compression, appropriate `LoadType`).
  - Wired audio across `CuttingWorkbench`, `TraderStall`, `MiningQuarry`, `Campfire_Hearth`, `BazaarSoundscape`, `Assets/Player.prefab`, and `Assets/ProceduralRockNetwork.prefab`; updated `SampleScene.unity` NGO scene objects/cleanup via Unity MCP and aligned `SceneSetupHelper.cs`.

### [2026-12-02] - Visual Improvements: Art Direction Standard, Rigged Trader, Bazaar Textures, Calibrated URP Flashlight & Cozy uGUI HUD
**Branch**: `feature/visual-improvements`
- **Canonical Art Direction Skill & Rules**: Created `.agents/skills/seeking-for-jade-art-style/SKILL.md` and updated `GEMINI.md` establishing **Master Chen (`Trader_Character.fbx`)** as the gold-standard visual benchmark (faceted low-poly silhouettes, calibrated URP PBR palette with diffuse luminance `0.04–0.82`, Blender→Unity Humanoid export checklist, lighting, and UI cohesion rules).
- **Custom Rigged Master Chen (`Trader_Character.fbx`)**: Exported `Trader_Character.blend` (Blender 5.3) with normalized `1.0m` scale, 46 standardized Humanoid bones (`Hips` root, legs under `Hips`, fingers under hands), Humanoid `Trader_CharacterAvatar`, `TraderAnimatorController.controller` wired to the `Idle` clip (fixing `GetClipFromAsset` to skip `tpose` sub-clips), and 9 extracted URP Lit materials. Scaled to `1.2x` (`~1.81m` eye level) behind `TraderStall` in `SampleScene.unity`.
- **Stylized Textures & Bazaar Environment Dressing**:
  - Generated 9 stylized low-poly URP textures in `Assets/Textures/Stylized/` (`T_Stylized_WoodPlanks`, `T_Stylized_RoofShingles`, `T_Stylized_Metal`, `T_Stylized_Brass`, `T_Stylized_EmeraldCanopy`, `T_Stylized_DirtPath`, `T_Stylized_Grass`, `T_Flashlight_Cookie`, `T_UI_RoundedPanel`) and wired them onto workshop, counter, roof, brass appraisal scale, paths, and terrain materials.
  - Built an emerald-and-gold striped merchant canopy (`StallCanopy`) with timber posts, brass counter trim, candles, and gem sacks over `TraderStall`, grounded street-lamps (`Lantern_01_LITE`) flanking both stalls, laid flagstone plaza pads (`Floor_01_LITE`) and woven rug (`Carpet_01`), added crossroads signpost (`Pointer_01`), cozy merchant cottage backdrop (`House_01_LITE`), and meadow grass/flower tufts via `VisualImprovementsSetup.cs` (`SeekingForJade/Apply Visual Improvements`).
- **URP Flashlight Overexposure Fix**:
  - Replaced extreme URP Spotlight intensities (`1600–2200`) in `InspectionFlashlight.cs` and `Player.prefab` with calibrated intensities (`7.5–9.0`), smooth close-range distance attenuation (`0.25m–1.85m`) to counter `1/d²` blowout, and a soft radial `T_Flashlight_Cookie` mask.
  - Calibrated `ProceduralRock.InspectWithLight` subsurface halo offset (`+0.14m` along normal, intensity `0.22–1.15`) to showcase true internal jade hue without washing out stone crusts, lowered `M_WhiteSalt_Crust` smoothness to `0.15`, enabled `renderPostProcessing = true` on `PlayerCamera`, and switched `SampleSceneProfile.asset` to **ACES Tonemapping** with **clamped Bloom** (`threshold = 1.15`, `intensity = 0.22`, `clamp = 3.5`).
- **Cozy uGUI + TextMeshPro `GameHUD`**:
  - Created `Assets/Scripts/UI/GameHUD.cs` (Screen Space - Overlay Canvas, `1920x1080` CanvasScaler, 9-slice rounded gold-framed emerald-charcoal panels, zero per-frame GC) replacing all legacy clipping `OnGUI()` boxes in `PlayerInteraction.cs`, `InspectionFlashlight.cs`, and `PlayerWallet.cs`.
  - Features auto-wrapping interaction prompts with gold `[Key]` badges, a dedicated bottom-center Master Chen Dialogue Box with typewriter reveal, a right-side Torch Inspection Card with visual Water-Level bar + jade hue color swatch + tape alert, and a top-right Wallet & Transaction Toast.
- **Custom Rigged Jade Prospector Player Model (`Player_Character.fbx`) & Double-Avatar Fix**:
  - Modeled a slim, youthful faceted low-poly Jade Prospector in Blender 5.3 (`S:\KPI\4курс\gamedev\Player_Character.blend` → `Assets/Models/Characters/Player_Character/Player_Character.fbx`, `2,777` polys, 46 Humanoid bones, `1.78m` height) harmonized with Master Chen's art style: wide-brimmed straw hat with chin strap, faceted hair cap, indigo mandarin-collar tunic with double diagonal golden lapel stripes/cuffs/hem, burlap backpack with twin emerald jade pockets & over-shoulder straps, crossbody leather satchel overflowing with jade nuggets, green hip canteen, and khaki explorer boots.
  - Configured Unity Humanoid `Player_CharacterAvatar` (`ValidHumanoid = True`), extracted 17 calibrated URP Lit materials, and replaced both overlapping legacy avatars (`AvatarVisuals` cube-man + Blink `ThirdPersonAvatar`) in `Assets/Player.prefab` with a single clean `ThirdPersonAvatar` + indigo-matched first-person sleeves.
  - Modeled custom faceted first-person hands (`Assets/Models/Characters/Player_Character/FPHands_Prospector.fbx`) with indigo sleeves, antique gold cuffs, 5-finger hands, and a brass-and-iron gemological flashlight; set `FPHands` inactive by default in `Assets/Player.prefab` (and `ShadowCastingMode.Off` in `PlayerVisuals.cs`) so they render exclusively in first-person for the local owner and never clutter Prefab Preview or remote players.
  - Fixed `PlayerAnimatorController.controller` so `Idle`, `Run`, and `Mining` reference real animation clips (skipping `tpose` sub-clips), and added `SeekingForJade/Setup Rigged Player Avatar` in `SceneSetupHelper.cs`.
- **Compiler & Runtime Fixes**: Removed duplicate `var keyboard` declaration in `Assets/PlayerMovement.cs` (`CS0128`) and added `IsSpawned` guard in `PlayerInteraction.LateUpdate()` to eliminate pre-spawn `NetworkObjectReference` exceptions.

### [2026-10-17] - Multiplayer Disconnect & Cursor Toggle QoL
- **NetworkUI**: Added a `Disconnect` button for active Host/Client sessions (`NetworkManager.Singleton.Shutdown()`) and dynamic connected player count display.
- **Cursor State Management**: Added `[Esc]` key cursor toggle in `PlayerMovement.cs` allowing players to unlock and relock mouse cursor for UI interaction, and implemented `OnNetworkDespawn()` cursor cleanup.
- **Input Guarding**: Protected rock throwing and dropping interactions in `PlayerInteraction.cs` so mouse clicks do not inadvertently throw rocks while interacting with UI.

### [2026-09-11] - Network Synchronization Phase 2: Frame-0 Rock State Sync & Impact Shattering
**Branch**: `feature/multiplayer_debug`
- **Frame-0 Rock Sync**: Fixed Netcode warnings by eliminating unspawned `NetState.Value` writes. Host and Client now render 100% identical procedural rock meshes from frame 0 with zero shape morphing.
- **Quarry Ejection & Elevation**: Elevated spawn origin to `1.5m` atop the quarry mound peak, preventing mound mesh intersections and popping mined rocks out cleanly for both Host and Client.
- **Reliable Impact Shattering**: Lowered impact threshold to `1.5f` and added breaker state reset logic on throw, ensuring all thrown rocks shatter into synchronized network shards.
- **Free Instant Mining**: Refactored `MiningPile.cs` to allow continuous instant quarry mining (`IsReady => true`) via `RequestMineRockServerRpc`.
- **Netcode & Exception Protections**: Added mesh readability checks, explicit `Vector3` struct serialization, and `NetworkObject` lifecycle safety across `MeshSlicer.cs` and `ProceduralRock.cs`.

### [2026-09-11] - Network Synchronization Phase 1: ProceduralRock NetworkBehaviour & Network Prefab
**Branch**: `feature/multiplayer-rock-sync`
- **NetworkBehaviour Conversion**: Refactored `ProceduralRock.cs` from `MonoBehaviour` to `NetworkBehaviour`, adding `[RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]`.
- **Procedural State Synchronization**: Implemented `RockNetworkState` struct (`INetworkSerializable`) and `NetworkVariable<RockNetworkState> NetState` to synchronize rock seed, weight, jade quality, colors, translucency, tape wrapping, and market display status from server to clients.
- **Deterministic Client Reconstruction**: When remote clients spawn a rock, `OnNetworkSpawn` decodes `NetState` and deterministically reconstructs identical mesh geometry and materials locally, ensuring zero desync without sending heavy mesh data across the wire.
- **Procedural Rock Network Prefab**: Created `ProceduralRockNetwork.prefab` with `NetworkObject` and `NetworkTransform` and registered it in `DefaultNetworkPrefabs.asset`.
- **Dynamic Spawning & Name Lookup**: Updated `ProceduralRockGenerator.cs` to instantiate `ProceduralRockNetwork.prefab` and look up `RockData` by name across network peers.
- **Editor Automation Tools**: Added `[MenuItem("SeekingForJade/Networking/Create Rock Network Prefab")]` and `[MenuItem("SeekingForJade/Networking/Add Network Components to Scene Rocks")]` in `SceneSetupHelper.cs`.

### [2026-09-11] - Store Assets & VFX Integration (Nature, Town, Props, Rocks, Campfire & Animations)
**Branch**: `feature/rock-cutting-improvements`
- **Universal Render Pipeline Material Conversion**: Built `MaterialURPConverter.cs` to batch-upgrade all imported store assets from legacy Built-in Standard shaders (`fileID: 46`) to `Universal Render Pipeline/Lit` and `Universal Render Pipeline/Particles/Unlit`, preserving diffuse albedos, normal maps, tints, smoothness, and emissions with zero magenta/pink rendering.
- **VFX Particle Systems**:
  - **Campfire Hearth & Smoke**: Integrated `FX_Fire_01.prefab` with firewood and stone hearth near the workshop, casting warm flickering light and drifting smoke/ember particles.
  - **Saw Coolant Water Mist & Stone Slurry**: Added dynamic high-velocity coolant spray and stone dust particle emitter to `CuttingSawStation.cs` via `RockVFXManager.cs`, activating whenever the spinning blade cleaves into a boulder.
  - **Smash Impact Dust & Pebble Burst**: Connected `RockVFXManager.SpawnSmashImpactVFX` to `RockImpactBreaker.cs`, generating a concussive shockwave, dust cloud, and flying stone fragments upon high-impact collisions.
  - **Quarry Mining Dust FX**: Spawns impact dust and rock burst particles upon successfully mining a stone from `MiningPile.cs`.
- **Environment & Nature Dressing (`SimpleNaturePack`)**:
  - Replaced primitive cylinder trees with `SimpleNaturePack` stylized low-poly conifer and broadleaf trees (`Tree_01` to `Tree_05`).
  - Enriched ground glades with wild bushes (`Bush_01`-`Bush_03`), flower clusters (`Flowers_01`, `Flowers_02`), forest mushrooms (`Mushroom_01`, `Mushroom_02`), tree stumps, and fallen branches.
- **Medieval Town & Market Architecture (`FantasyMedievalTown_LITE`)**:
  - Hung illuminated medieval brass lanterns (`Lantern_01_LITE`) with warm point lights over the cutting workbench shelter and Master Chen's stall.
  - Added wooden perimeter fences (`Fence_01_LITE`) and town barrels (`Barrel_01_LITE`) and flower boxes (`FlowerPot_03_LITE`).
- **Medieval Workshop & Market Props (`LowPolyMedievalPropsLite`)**:
  - Dressed Master Chen's counter table with stacks of minted gold/bronze coins (`Coin_01`-`Coin_03`), merchant ceramic jugs, wooden cups, and lockboxes (`Box_01`).
  - Dressed workshop with stone coolant water buckets (`Bucket_01`), toolboxes (`Box_01`), hand axes (`Axe_01`), and stacked timber planks.
- **Faceted Rock Variety (`BrokenVector/LowPolyRockPack`)**:
  - Integrated 24 faceted rock meshes (`Rock Type1` through `Type6`) into `ProceduralRockGenerator.cs` and perimeter scenery, normalized to handheld boulder scale and fully sliceable/shatterable.
- **Rigged Character & Animations (`Blink/FREE_HumanLowPoly`)**:
  - Integrated `HumanMale_Character_FREE` as the third-person multiplayer avatar with `PlayerAnimatorController.controller`.
  - Wired `Idle`, `RunForward`, and `MiningLoop` animation clips driven dynamically by player velocity and mining interactions.

### [2026-09-11] - Master Chen Trader NPC Character Model & Dialogue System
**Branch**: `feature/rock-cutting-improvements`
- **Master Chen NPC 3D Model**: Implemented `LowPolyCharacterBuilder.BuildMerchantNPC` generating an authentic 3D merchant character model standing proudly behind his counter table at `(X = 3.8, Z = 2.5)` facing the customer approach path.
- **Visual Features**: Styled in the cozy *How to Fish* aesthetic with traditional dark emerald silk robes, golden sash, golden collar trim, merchant skullcap with green jade medallion, expressive eyes, dark mustache, goatee, and jeweler's golden monocle loupe.
- **Transform Hierarchy Fix**: Resolved Unity `SetParent` world rotation cancellation bug by using `SetParent(..., false)` and explicit local orientations, guaranteeing proper face alignment.
- **Dynamic Dialogue & Guidance**: Added dialogue advice system in `JadeTraderNPC.cs` featuring authentic stone gambling wisdom. Interacting with Master Chen (`[E]`) cycles through lapidary tips on water level, tape warnings, and saw vs smash valuation.
- **Unified Controls**: Supported both `[E]` and `[B]` for purchasing candidate display boulders and interacting with Master Chen.

### [2026-09-11] - Watertight Outcrop Fix, Roleplay Inspection Table & Multi-Part Smash Fracture System
**Branch**: `feature/rock-cutting-improvements`
- **Watertight Procedural Mesh Fix**: Completely resolved torn/disconnected mesh artifacts on the quarry bedrock outcrop and boulders. Refactored `AddFacetedSphere` in `LowPolyMeshGenerator.cs` to pre-deform shared base vertices before triangulating with flat normals, ensuring 100% closed, watertight polygonal topology. Implemented `GenerateQuarryRockOutcrop(seed)` creating a natural multi-mound bedrock formation.
- **Higher-Poly Rock Density**: Upgraded `ProceduralRockGenerator.cs` default subdivisions from 2 to 3 (320 triangles, ~960 flat-shaded vertices) with multi-octave Perlin noise displacement, delivering rich organic boulder silhouettes.
- **Interactive Roleplay Market Inspection Table**: Replaced blind abstract NPC buying menus with a physical 4-slot display table at Master Chen's stall (`JadeTraderNPC.cs`). Each boulder is physically presented on its own wooden coaster with price tags ($150 - $450). Players can walk right up to candidate rocks, shine their multi-spectrum flashlight on them to inspect translucency, color, and internal grain *before* choosing to buy. Interacting `[E]` directly purchases that specific stone. Includes automatic restock timer for purchased slots.
- **Subsurface Optical Light Halo**: Added `InspectWithLight(...)` to `ProceduralRock.cs`. When the flashlight beam strikes an inspectable rock crust, a real-time point light halo blooms from within the stone, matching the hidden jade rarity color and scaled by `Quality.translucency`. Retains 100% optical blockage on tape-wrapped rocks.
- **Multi-Part Smash Fracture & Valuation Discrepancy**: Upgraded `RockImpactBreaker.cs` from a simple 2-half split to a dynamic 3-piece violent shattering (two primary fracture chunks + small chipped shard `pieceC`) with scatter impulse vectors. Implemented explicit cut valuation differentiation in `JadeQuality.cs` and `ProceduralRock.cs`:
  - **Clean Precision Saw Cuts**: Preserves 100% market value (`cutEfficiency = 1.0f`, 0 crack penalty).
  - **Crude Smash Breaks**: Suffers a severe -60% value penalty (`cutEfficiency = 0.40f`) plus an additional `+0.45` internal fissure/crack penalty.
  - `JadeTraderNPC.cs` appraisal now explicitly reports whether slabs were cleanly saw-cut or crudely shattered, dynamically explaining the value difference to the player.

### [2026-09-11] - Host/Client Multiplayer Synchronization & Unity MCP Integration
**Branch**: `feature/multiplayer-sync`
- **Unity MCP Live Connection**: Connected and verified live Unity Editor MCP server (`unityMCP`) for automated scene queries, asset checks, and clean compilation monitoring.
- **Player Movement & Rock Collision Fix**: Eliminated player movement blocking while carrying rocks by disabling the rock's `Collider` (`col.enabled = false`) and setting `isKinematic = true` on pickup, restoring them cleanly on throw/drop via `SetRockColliderClientRpc`.
- **Remote Player Camera & HoldPoint Lifecycle**: Fixed camera deactivation in `PlayerMovement.OnNetworkSpawn()`. Instead of deactivating `playerCamera.gameObject` (which killed `HoldPoint` and broke network positioning on clients), now selectively disables only the `Camera` and `AudioListener` components, keeping the transform hierarchy and `HoldPoint` active.
- **Carried Rock NetworkTransform Deconfliction**: Disconnected `NetworkTransform` on carried rocks while held to eliminate packet snapping and network jitter with `LateUpdate`, re-enabling `NetworkTransform` and physics on throw/drop.
- **NGO Hierarchy & Parenting Cleanup**: Resolved `TestRocks` non-NetworkObject container parenting issues in `SampleScene.unity` and `SceneSetupHelper.cs`, ensuring all networked boulders exist at scene root.
- **Deterministic Procedural Rock Networking**: Added `[System.Serializable]` `RockNetworkState` struct and `NetworkVariable<RockNetworkState>` in `ProceduralRock.cs` for seed-based client reconstruction without serializing raw meshes over the wire.

### [2026-09-11] - Low-Poly Art Overhaul, Boulder Diversity & Tape-Wrapped Mystery Boulder
**Branch**: `feature/rock-cutting-improvements`
- **Low-Poly Art Overhaul**: Implemented `LowPolyMeshGenerator.cs` generating flat-shaded conifer pines (tiered cones with random needle offsets), deciduous trees (faceted icosphere clusters), rolling valley terrain with enclosed hill perimeter, and winding dirt paths inspired by *How to Fish*.
- **Workshop Timber Shelter**: Constructed rustic lean-to shelter with timber posts, header beams, sloped cedar plank roof, and hanging brass lantern with a warm point light over the cutting workbench.
- **Tape-Wrapped Mystery Rock**: Created `TapeWrappedMysteryBoulder.asset` and updated `ProceduralRock.cs` and `InspectionFlashlight.cs`. Yellow industrial packing tape (`M_Tape_Wrapped.mat`) completely blocks optical inspection beams with a dedicated GUI warning (`🔒 Opaque Tape: Flashlight inspection blocked!`). Slicing the rock cleanly exposes the internal jade core while preserving the outer tape shell.
- **Geological Boulder Varieties**: Implemented `MoShaBlackBoulder.asset` (charcoal black waxy rind, high-grade core probability) and `WhiteSaltBoulder.asset` (pale chalky white sand crust, ice jade core). Wired all 4 boulders into `JadeTraderNPC.cs` catalog with tiered pricing.
- **First-Person & Third-Person Character Visuals**: Implemented `LowPolyCharacterBuilder.cs` and `PlayerVisuals.cs` creating stylized first-person arms with rolled-up denim sleeves and held flashlight, and a multiplayer third-person artisan avatar with cap, visor, apron, tool belt, and boots. Automatically hides local avatar head from the camera while casting player shadows.
- **Scene Assembly**: Automated complete environment setup in `SceneSetupHelper.cs` via `SeekingForJade > Setup Prototype Scene`.

### [2026-09-11] - Visual Polish, Rock Physics & Slice Rendering Fixes
**Branch**: `feature/rock-cutting-improvements`
- **Saw Blade Orientation**: Corrected saw blade cylinder rotation (`Quaternion.Euler(0, 0, 90)`) to align the disc vertically in the Y-Z plane. Corrected spin axis to `Vector3.up` (cylinder axle) in local space. Added industrial `BladeGuard` hood and central `BladeHub` collar.
- **Solid Jade Cross-Section**: Fixed transparent cut faces by assigning `JadeInternalURP.shader` to `M_Jade_Internal.mat` with `Cull Off`, verifying outward cap triangle winding in `MeshSlicer.cs`, and isolating property blocks so outer crust remains natural stone while the cut cap face renders vibrant jade.
- **Dark Floor Material**: Created `M_Dark_Floor.mat` with dark slate charcoal tone (`#1E2129`), replacing the blinding white floor plane.
- **Rock Physics & Natural Resting**: Added linear (0.8) and angular (2.5) damping to rock Rigidbodies. Adjusted spawn heights to `Y = 1.15m` and clamped rock mount to `Y = 1.22m` so boulders rest naturally without clipping or rolling endlessly.
- **Multiplayer Starter Cube**: Relocated starter test cube away from the cutting workbench.
- **Audio Listener**: Ensured player camera prefab includes an `AudioListener` to eliminate missing listener warnings.

### [2026-09-11] - Economy, Mining & Slicing Systems
**Branch**: `feature/rock-cutting-improvements`
- **Tier 1 Throw & Smash**: Implemented `RockImpactBreaker.cs` and `PlayerInteraction.cs` left-click throwing with high-velocity collision slicing and crude break penalty (+0.35 crack severity, 50% price reduction).
- **Free Foraging Quarry**: Added `MiningPile.cs` with 15s cooldown to mine free boulders.
- **Trader & Appraisal Scale**: Added `JadeTraderNPC.cs` for scale selling and boulder purchasing, paired with `PlayerWallet.cs` HUD money tracker.
- **Precision Saw Station**: Built `CuttingSawStation.cs` with vice clamping, blade descent routine, and dynamic slicing.
- **Inspection Flashlight**: Built `InspectionFlashlight.cs` with Warm Yellow, Cool White, and UV Purple modes.
