# SeekingForJade — Technical Architecture

## 1. Technology Stack
- **Engine**: Unity 6 (`6000.6.0f1`)
- **Render Pipeline**: Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.7.0`)
- **Networking**: Unity Netcode for GameObjects (`com.unity.netcode.gameobjects` `2.13.2`) + `UnityTransport`
- **Input**: Unity New Input System (`com.unity.inputsystem` `1.20.0`)
- **AI & Navigation**: Unity AI Navigation (`com.unity.ai.navigation` `2.0.14`)
- **UI**: uGUI (`com.unity.ugui` `2.6.0`) + TextMeshPro
- **Art Benchmark**: Cozy faceted low-poly style anchored on `Trader_Character.fbx` (see `.agents/skills/seeking-for-jade-art-style/SKILL.md`)

---

## 2. Project Folder Structure
```text
Assets/
├── Audio/                      # Generated stylized WAV SFX and ambient loops
├── Data/Rocks/                 # ScriptableObject presets
├── Materials/                  # Calibrated URP Lit, Jade Internal, and Tape materials
├── Models/Characters/          # Rigged Blender FBX models (Trader_Character, Player_Character, FPHands)
├── Prefabs / Root Assets/      # Player.prefab, ProceduralRockNetwork.prefab, DefaultNetworkPrefabs.asset
├── Scenes/                     # SampleScene.unity
├── Scripts/
│   ├── Audio/                  # BazaarSoundscape.cs, ProximityVoiceManager.cs
│   ├── Core/                   # GameSettingsManager.cs, SaveSlotManager.cs
│   ├── Economy/                # JadeTraderNPC.cs, MasterChenAnimator.cs, PlayerWallet.cs, PlayerProgression.cs, WorkshopUpgradeStation.cs, VipAuctionHouse.cs, QuestManager.cs, TrophyShowcaseStation.cs, JadeCompendiumManager.cs, CuriositiesShop.cs
│   ├── Editor/                 # SceneSetupHelper.cs, VisualImprovementsSetup.cs, LapidaryStationsSetup.cs, Milestone5Setup.cs, Milestone6AnimationSetup.cs, Milestone7Setup.cs, Milestone8Setup.cs, Milestone9Setup.cs, Milestone10Setup.cs, AudioAssetGenerator.cs, MaterialURPConverter.cs
│   ├── Environment/            # LowPolyMeshGenerator.cs, MiningPile.cs, MiningHotspotManager.cs, ValleyZoneManager.cs, ValleyZoneGate.cs, ValleyHazardRespawn.cs, DayNightCycleManager.cs, BazaarHandcart.cs, LobbyCameraController.cs
│   ├── Jade/                   # ProceduralRock.cs, ProceduralRockGenerator.cs, RockData.cs, JadeQuality.cs, RockImpactBreaker.cs, LapidaryMeshGenerator.cs
│   ├── Player/                 # PlayerInteraction.cs, PlayerVisuals.cs, PlayerToysController.cs, ShopCameraController.cs, LowPolyCharacterBuilder.cs
│   ├── Slicing/                # MeshSlicer.cs
│   ├── Tools/                  # InspectionFlashlight.cs
│   ├── UI/                     # GameHUD.cs, GameMenuController.cs
│   ├── VFX/                    # RockVFXManager.cs, JadeFireworkLauncher.cs
│   └── Workstations/           # CuttingSawStation.cs, WindowGrindingStation.cs, CoreDrillingStation.cs, CarvingLatheStation.cs, BuffingWheelStation.cs
├── Settings/                   # RockData assets, AnimatorControllers, URP Volume Profile
├── Shaders/                    # JadeInternalURP.shader
└── Textures/Stylized/          # Stylized low-poly URP textures & cookies
```
Root-level player/network scripts (`PlayerMovement.cs`, `ClientNetworkTransform.cs`, `NetworkUI.cs`) reside directly under `Assets/`.

---

## 3. Multiplayer-First Architecture (NGO 2.13.2)

### 3.1 Authority & Prefab Registry
- `Assets/DefaultNetworkPrefabs.asset` registers `Assets/Player.prefab` and `Assets/ProceduralRockNetwork.prefab`.
- Scene stations (`CuttingWorkbench`, `TraderStall`, `MiningQuarry`) are in-scene `NetworkObject`s so clients can invoke `[ServerRpc(RequireOwnership = false)]` directly on them.
- `Player.prefab` uses `ClientNetworkTransform` for responsive owner movement while keeping `PlayerInteraction` rock carrying, throwing, clamping, and handoffs server-authoritative.

### 3.2 Deterministic Rock Synchronization (`ProceduralRock`)
Instead of serializing vertex/triangle arrays over the network, `ProceduralRock` replicates a compact `RockNetworkState` struct (`INetworkSerializable`) via `NetworkVariable<RockNetworkState> NetState`:
- Replicates `RockSeed`, `RockDataName`, `WeightKg`, `JadeQuality` fields, `IsSliced`, `IsTapeWrapped`, `CutMethod`, `CutEfficiency`, `IsMarketDisplay`, `MarketPrice`, and slice-plane data (`SliceLocalPoint`, `SliceLocalNormal`, `IsPositiveSide`).
- On `OnNetworkSpawn` / `OnValueChanged`, clients resolve `RockData` by name (`ProceduralRockGenerator.GetRockDataByName`), ensure `crustMaterial` is assigned, generate the identical procedural mesh from `RockSeed`, and—if `IsSliced`—re-run `MeshSlicer.SliceSingleSideLocal(...)` locally.

### 3.3 Networked Gameplay Loops
| System | Script | Authority Model | Sync Mechanism |
| :--- | :--- | :--- | :--- |
| **Quarry Mining** | `MiningPile` + `PlayerInteraction` | Server spawns & ejects | `RequestMineRockServerRpc` -> `NetworkObject.Spawn()` |
| **Impact Shattering** | `RockImpactBreaker` + `ProceduralRock` | Server detects impact & splits | `MeshSlicer.Slice` -> spawns `pieceB`/`pieceC` + `BroadcastSmashEffectClientRpc` (VFX + 3D audio) |
| **Drop Saw Station** | `CuttingSawStation` | Server state machine & slice | `NetworkVariable<SawState>`, `NetworkVariable<float> netArmProgress`, `ServerLoadRock`, `RequestStartCutServerRpc`, spawns `pieceB` |
| **Trader & Appraisal Counter** | `JadeTraderNPC` (`TraderStall` + `AppraisalSideCounter`) | Server spawns display & processes direct placements/trades | `RequestBuyDisplayRockServerRpc`, `RequestPlaceCarriedRockOnScaleServerRpc`, `RequestSellPlacedSlicesServerRpc` (`OverlapSphereNonAlloc`, `Despawn`), animated balance scale tilt |
| **Per-Player Wallet** | `PlayerWallet` (on `Player.prefab`) | Server owns balance | `NetworkVariable<int> netCash` + targeted owner `NotifyTransactionClientRpc` |
| **Rock Carrying & Handoff** | `PlayerInteraction` | Server owns `netCarriedRock` | `RequestPickUpServerRpc`, `RequestThrowServerRpc`, `RequestDropServerRpc`, `RequestClampRockToSawServerRpc`, `RequestHandOffRockServerRpc` |
| **Window Grinding (*Kāi Chuāng*)** | `WindowGrindingStation` | Server heat/progress simulation | `NetworkVariable` state/heat/progress/quality + `SetGrindingActiveServerRpc` + `KaiChuangWindow` child visual |
| **Core Drilling Press** | `CoreDrillingStation` | Server bore pressure simulation | `NetworkVariable` state/pressure/progress + spawns `CraftedForm.CylindricalCore` `ProceduralRock` |
| **Carving Lathe** | `CarvingLatheStation` | Server chisel pass evaluation | `NetworkVariable` recipe/passes/quality + `SubmitChiselPassServerRpc` -> morphs into `CarvedPendant`/`CarvedBangle` |
| **Diamond Buffing Wheel** | `BuffingWheelStation` | Server polish progression | `NetworkVariable` polish progress + incremental `ProceduralRock.ServerSetPolishLevel` (`_Smoothness`) |
| **Player Progression** | `PlayerProgression` (on `Player.prefab`) | Server tracks sales & crafts | `NetworkVariable<int>` earnings/sales/crafts + `NetworkVariable<LapidaryRank>` + `NotifyRankUpClientRpc` |
| **Tool Upgrades** | `WorkshopUpgradeStation` (`UpgradeBenchStation`) | Server validates rank/funds & unlocks | `NetworkVariable<bool>` flags (`UVTorch`, `LaserWireSaw`, `HydraulicClamps`) + `RequestPurchaseUpgradeServerRpc` |
| **VIP Auctions** | `VipAuctionHouse` (`VipAuctionPavilion`) | Server auction timer, NPC & peer bids | `NetworkVariable` state/bid/leader/countdown + `RequestStartAuctionServerRpc` / `RequestPlaceBidServerRpc` + `BroadcastAuctionEventClientRpc` |
| **Player Animations & Emotes** | `PlayerVisuals` + `PlayerMovement` | Owner writes locomotion/torch; server fans out actions/emotes | Owner-write `NetworkVariable`s (`netMoveX/Z`, `netSpeed`, `netIsGrounded`, `netIsSprinting`, `netIsCarrying`, `netIsWorking`, `netLookPitch`, `netTorchOn/Mode`) + `RequestPlayAction/EmoteServerRpc` -> `ClientRpc` |
| **Animated Trader NPC** | `MasterChenAnimator` + `JadeTraderNPC` | Server broadcasts trade/greet/haggle reactions; clients track look-at | `RequestGreetReactionServerRpc` / `RequestHaggleDisplayRockServerRpc` -> `PlayTraderReactionClientRpc` / `NotifyHaggleResultClientRpc` + client-side `0.25s` nearest-player neck/head tracking |
| **Interactive Shop Camera** | `ShopCameraController` | Local owner camera focus with live multiplayer lot validation | Client-side clamped counter-front close-up blend (`EnterTraderFocus` / `EnterUpgradeBenchFocus` / `EnterCuriositiesFocus`), `[L-Click]` local rotation preview, automatic adjacent-slot shift if remote claim mutates `ProceduralRock.IsMarketDisplay` |
| **Guild Quests & Co-op Orders** | `QuestManager` (`QuestBoardStation`) | Server tracks steps, rotates orders, and awards co-op cash | `NetworkVariable` exam flags (`netExamIndex`, `netExamStep0..2`), `CollectorOrderState` (`INetworkSerializable`), `RequestRefreshOrderServerRpc` + `BroadcastQuestEventClientRpc` |
| **Valley Zones & Hotspots** | `ValleyZoneManager` + `ValleyZoneGate` + `ValleyHazardRespawn` + `MiningHotspotManager` | Server evaluates exam/rank unlocks & rotates quarry veins; hazard triggers recover out-of-bounds falls | `NetworkVariable<bool>` zone flags + `ValleyBarrierStyle` obstacle clearing/bridge restoration + `NetworkVariable<MiningHotspotType>` per node + `BroadcastZoneUnlockedClientRpc` |
| **Trophy Showcase & Compendium** | `TrophyShowcaseStation` + `JadeCompendiumManager` | Server owns 3 showcase slots beside Master Chen & discovery bitmasks | 3x `NetworkVariable<RockNetworkState>` (`netSlot0..2`) + `[Rpc(SendTo.Server)]` mount/retrieve + bitmask `NetworkVariable<int>`s |
| **Day/Night Cycle & Paid Time Bell** | `DayNightCycleManager` (`TimeBellStation`) | Server owns time-of-day (`8m` cycle) & `$400` paid bell skip | `1 Hz` synced `NetworkVariable<float> netTimeOfDay01` + client atmospheric interpolation + `[Rpc(SendTo.Server)]` wallet-validated bell toggle |
| **Curiosities Shop & Fireworks** | `CuriositiesShop` + `JadeFireworkLauncher` | Server owns unlocked bitmask, firework charges & burst RNG | `NetworkVariable<int>` unlock mask & charges + `RequestPurchaseItemServerRpc` / `RequestLaunchFireworkServerRpc` -> `ClientRpc` bursts |
| **Elixirs, Costumes & Megaphone** | `PlayerToysController` + `ProximityVoiceManager` | Owner mutates equipped scale/costume/horn; Vivox shifts range | Owner-write `NetworkVariable`s (`netTargetScale`, `netEquippedCostume`, `netMegaphoneActive`) + bone attachments + `Channel3DProperties` range swap |
| **5-Boulder Bazaar Handcart** | `BazaarHandcart` (`NetworkTransform`) | Server drives push follow, 5 bed slots & shrunk passenger ID | `NetworkVariable<ulong>` pusher/passenger + 5x `NetworkVariable<RockNetworkState>` (`netRock0..4`) + server-auth `NetworkTransform` |

---

## 4. Core Subsystems

### 4.1 Runtime 3D Mesh Slicing (`MeshSlicer.cs`)
- `MeshSlicer.Slice(target, planePoint, planeNormal, capMaterial)` partitions triangles against a world-space plane converted to local space, interpolates edge intersections, generates planar-UV angularly sorted triangle-fan caps with verified outward normals, rebuilds convex `MeshCollider`s, and appends `M_Jade_Internal.mat` as submesh 1.
- `MeshSlicer.SliceSingleSideLocal(...)` reconstructs a single half deterministically on remote clients from `(SliceLocalPoint, SliceLocalNormal, IsPositiveSide)`.

### 4.2 Custom Jade Shader (`JadeInternalURP.shader`)
- URP shader supporting subsurface light wrap, procedural FBM vein noise, cotton inclusion masking, fracture crack lines, vitreous specular highlights, and `Cull Off` double-sided cut-cap rendering driven per-instance via `MaterialPropertyBlock`.

### 4.3 Optical Inspection & URP Lighting (`InspectionFlashlight.cs`)
- Uses calibrated spotlight intensities (`7.5–9.0`) with close-range `SmoothStep` distance attenuation (`0.25m–1.85m`) and radial cookie `T_Flashlight_Cookie` to prevent `1/d^2` blowout.
- `SampleSceneProfile.asset` applies ACES Tonemapping and clamped Bloom (`threshold = 1.15`, `intensity = 0.22`, `clamp = 3.5`).

### 4.4 Procedural Meshes, Art & Character Visuals
- `LowPolyMeshGenerator.cs`: Flat-shaded unshared-normal procedural meshes for terrain, dirt path ribbons, conifers, boulders, and watertight quarry outcrops.
- `LapidaryMeshGenerator.cs`: Watertight flat-shaded low-poly meshes for *Kāi Chuāng* peeking window discs, chamfered jade cores, octagonal heirloom pendants, and faceted torus jade bangles, replicated deterministically via `RockNetworkState.CraftedForm`.
- `PlayerVisuals.cs`: Manages local first-person viewmodel (`FPHands` with subtle bob, carry brace, and action kick, `ShadowCastingMode.Off`) vs local shadow caster (`ThirdPersonAvatar`, `ShadowCastingMode.ShadowsOnly`) and remote player full visibility (`ShadowCastingMode.On`). Drives `PlayerAnimatorController.controller` (Base Layer 2D locomotion BlendTree + Jump/Fall + AnyState action/emote triggers; Layer 1 `UpperBodyMask` Carrying & Working states), replicates third-person handheld torch beam (`ThirdPersonTorchSpot` + `TorchBeamCone`), and layers `LateUpdate` head/neck pitch plus Wave/Applaud emotes cleanly over Humanoid rigs.
- `MasterChenAnimator.cs`: Evaluates `TraderAnimatorController.controller` (`Idle`, `Greet`, `Appraise`, `Celebrate`) and applies smooth `LateUpdate` neck/head look-at tracking toward the nearest connected player.

### 4.5 UI (`GameHUD.cs`, `GameMenuController.cs`), Voice Chat (`ProximityVoiceManager.cs`) & Audio (`BazaarSoundscape.cs`)
- `GameHUD.cs` builds `GameHUDCanvas` (dynamic/animated panels: prompt bar, typewriter dialogue box with dynamic stacking above `ShopFocusPanel`, **Lapidary Mini-Game precision gauge**, **VIP Auction Live Ticker Banner**, **`[G]` Emote Wheel Bar**, **Shop Focus Action Bar**, **`ToysStatusPanel` (`[X]/[N]/[K]/[U]`)**, torch card with origin & UV Pro telemetry, transaction toast) and `GameHUDStaticCanvas` (persistent `CrosshairRing`, `WalletPanel`, `RankBadgePanel`, `TimeBadgePanel`, top-left `SessionBadge`, `VoiceStatusBadge`, and `[J]`-toggleable **`QuestTrackerPanel`**) in `Awake()` with zero per-frame allocations.
- `GameMenuController.cs` provides full-screen cozy uGUI screens (`MainMenu`, `NewGame`, scrollable `LoadGame`, `JoinMultiplayer`, two-column `Settings` with Vivox microphone device/mode/gain/output controls, `ControlsGuide`, `[C]` **`CompendiumPanel`**, and multiplayer-safe `[Esc]` `PauseMenu`) backed by `GameSettingsManager` (`PlayerPrefs`) and `SaveSlotManager` (JSON save slots under `Application.persistentDataPath/Saves`, persisting Host cash, progression stats, unlocked upgrades, active exam/collector-order quest state, unlocked valley zones, Day/Night clock, compendium records, mounted trophy pedestals, Curiosities unlocks/charges, equipped costume, handcart cargo, and procedural/crafted rocks).
- `ProximityVoiceManager.cs` (`NetworkBehaviour` on `VoiceChatManager`) manages UGS -> `AuthenticationService` -> `VivoxService` (`16.13.0`) initialization, server-synced 3D positional channels (`ConversationalDistance = 4m`, `AudibleDistance = 24m`, expanding dynamically to `18m / 85m` when `[N]` Brass Megaphone is active), 10 Hz spatial tracking via `Set3DPosition`, Open Mic `[M]` mute toggle, and optional Push-to-Talk `[V]`.
- `BazaarSoundscape.cs` plays 2D valley ambience scaled by `GameSettingsManager.AmbientVolume` while 3D spatial `AudioSource`s (`spatialBlend = 1.0`) sit on `CuttingWorkbench`, `WindowGrindingStation`, `CoreDrillingStation`, `CarvingLatheStation`, `BuffingWheelStation`, `UpgradeBenchStation`, `VipAuctionPavilion`, `QuestBoardStation`, `TrophyShowcaseStand`, `TimeBellStation`, `CuriositiesStall`, `BazaarHandcart`, `TraderStall`, `MiningQuarry*`, `Campfire_Hearth`, and `Player.prefab`.

### 4.6 Editor Automation
- `SceneSetupHelper.cs` (`SeekingForJade/Setup Prototype Scene`): One-click scene, prefab, workstation, quarry, trader, and test rock assembly.
- `VisualImprovementsSetup.cs` (`SeekingForJade/Apply Visual Improvements`): Bazaar canopy, dressing props, lighting, and HUD setup.
- `LapidaryStationsSetup.cs` (`SeekingForJade/Setup Milestone 4 Lapidary Stations`): Builds all 4 Milestone 4 lapidary courtyard stations and triggers audio wiring.
- `Milestone5Setup.cs` (`SeekingForJade/Setup Milestone 5 (Progression, Upgrades & VIP Auction)`): Configures specialized rock origin presets, updates `Player.prefab`, adds saw `LaserGuideBeam`, and constructs `UpgradeBenchStation` & `VipAuctionPavilion`.
- `Milestone6AnimationSetup.cs` (`SeekingForJade/Setup Milestone 6 (Multiplayer Animations & Master Chen)`): Generates `UpperBodyMask.mask`, multi-layer `PlayerAnimatorController` & `TraderAnimatorController`, builds `ThirdPersonTorch` (`M_TorchBeamCone.mat` + `TorchBeamConeMesh.asset`) on `Player.prefab`, and wires `MasterChenAnimator` in `SampleScene.unity`.
- `Milestone7Setup.cs` (`SeekingForJade/Setup Milestone 7 (Shop Camera & Quest Board)`): Wires `ShopCameraController` onto `Player.prefab`, creates `M_QuestParchment.mat`, and constructs the low-poly cozy `QuestBoardStation` with `QuestManager` in `SampleScene.unity`.
- `Milestone8Setup.cs` (`SeekingForJade/Setup Milestone 8 (Expanded Valley, Trophies & Day-Night)`): Generates `ExpandedValleyTerrain.asset` (`~144m x 144m` enclosed mountain ring + 3 canyon passes), builds the unobstructed `6.2m` ring road + 4 spokes around the Campfire hearth, relocates `TrophyShowcaseStand` beside Master Chen, wires `$400` `TimeBellStation` and `ValleyZoneManager`/`MiningHotspotManager`/`JadeCompendiumManager`/`ValleyHazardRespawn`, and constructs Zone 1–4 biomes with diegetic `BrokenBridge`, `Rockslide`, and `FloodedMineBlockade` barriers.
- `Milestone9Setup.cs` (`SeekingForJade/Setup Milestone 9 (Curiosities, Toys & Handcart)`): Wires `PlayerToysController` onto `Assets/Player.prefab`, builds `CuriositiesStall` (`CuriositiesShop` + `JadeFireworkLauncher`) and the 5-slot `BazaarHandcart` in `SampleScene.unity`, creates calibrated toy/costume URP materials, and runs `AudioAssetGenerator`.
- `Milestone10Setup.cs` (`SeekingForJade/Setup Milestone 10 (Valley QA, Biome Dressing & Appraisal Counter)`): Invokes `Milestone8Setup`, strips degenerate `BoxCollider`s, calibrates `M_Stylized_Lantern.mat`, separates the animated two-pan `AppraisalSideCounter` from `TraderStall`, builds thematic Zone 1–4 micro-dressing groups, and wires audio.
- `AudioAssetGenerator.cs` (`SeekingForJade/Audio/Generate & Wire Workshop Audio`): Synthesizes WAV clips, configures `AudioImporter` settings, and wires all scene/prefab audio references.
- `MaterialURPConverter.cs`: Batch-upgrades legacy Built-in materials to URP Lit / Particles Unlit.
