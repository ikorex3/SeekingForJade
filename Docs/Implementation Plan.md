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

## Milestone 8: Expanding Valley Locations, Trophy Showcase & Day/Night Bazaar ⏳
> **Goal**: Seamlessly expand the single-scene valley as players earn higher ranks, let players curate their greatest jade masterpieces, and introduce an atmospheric Day/Night cycle tailored for subsurface torch play.

- [ ] **Seamless Single-Scene Valley Expansion (Rank-Gated Zones)**:
  - Expand `SampleScene.unity` seamlessly without loading screens so NGO peers retain full movement freedom and uninterrupted 3D Vivox proximity voice across zones; physical barriers (locked wooden bridge, cliff quarry gate, ancient mine seal) unlock server-authoritatively for the workshop upon completing Promotion Quests and persist in `SaveSlotManager.cs`:
    - **Hpakant Riverbed** (*Cutter* exam unlock): Shallow river bend for foraging/panning smooth alluvial `RiverGravel` cobbles.
    - **Highland Mountain Quarry** (*Master Appraiser* exam unlock): Elevated terraced cliffside yielding heavy high-weight `MountainQuarry` boulders with winch/cart drop-offs.
    - **Old Mine *Lao Keng* Vault** (*Jade Tycoon* exam unlock): Secluded ancient seam outcrop and exclusive high-roller collector chamber.
- [ ] **Masterpiece Trophy Showcase & Collector's Jade Compendium**:
  - Add velvet Trophy Pedestals in the workshop where players can permanently mount favorite carved bangles, pendants, or legendary cut slabs (synchronized over NGO, saved in JSON saves, visible to visiting players, and granting a small passive prestige bonus to Master Chen's appraisals).
  - Add a Collector's Jade Compendium panel accessible from the workshop / Pause Menu recording discovered `BoulderOrigin` types, `JadeRarity` tiers, `CraftedForm`s, and all-time highest single sale.
- [ ] **Dynamic Day/Night Cycle & Night Lantern Shadow Market**:
  - Smooth directional sun/moon lighting, sky tint, and automatic courtyard paper-lantern activation in dusk/night so flashlight subsurface jade translucency reads dramatically during evening inspections.
  - Periodically host a time-limited **Night Lantern Shadow Auction** at `VipAuctionPavilion` with heightened rare/mystery lot frequency.

## Milestone 9: Bazaar Toys, Cosmetics & Co-op Fun (Gold Sinks) ⏳
> **Goal**: Give high-rank players joyful, social ways to spend surplus currency in multiplayer co-op sessions.

- [ ] **Curiosities & Novelty Stall (`CuriositiesShop`)**:
  - New bazaar vendor / stall offering purchasable co-op gadgets, consumables, and cosmetics synchronized across NGO peers.
- [ ] **Size Elixirs (Shrink & Giant Pills)**:
  - Consumable/toggle pills mutating a synced `NetworkVariable<float>` player scale (`0.45x` tiny artisan / `1.65x` towering tycoon), adjusting camera eye-height, footstep pitch/stride speed, and collider clearance cleanly.
- [ ] **Vivox Proximity Megaphone (`ProximityVoiceManager.cs` Integration)**:
  - Equipable brass bullhorn that broadcasts audio click/resonance and temporarily expands Vivox 3D audible range (`24m -> 80m+`) so players can call out rare finds or hype live VIP auctions across the entire valley.
- [ ] **Synchronized Artisan Costumes & Headwear (`PlayerVisuals.cs`)**:
  - Persistent unlockable hats & outfits rendered on `ThirdPersonAvatar` for all peers (Jade Merchant silk cap, Miner's headlamp helmet, Master Appraiser loupe visor, Jade Tycoon embroidered robe).
- [ ] **Celebration Jade Fireworks & Multi-Boulder Handcart**:
  - Launchable courtyard fireworks (`ParticleSystem` burst + spatial boom) to celebrate *Imperial Glass* discoveries or auction victories.
  - Pushable low-poly wooden handcart capable of hauling `4–5` boulders back from the Riverbed or Highland Quarry in one trip (and giving shrunken teammates a ride).
