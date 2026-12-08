# SeekingForJade — Software Requirements Specification (SRS)

## 1. Introduction

### 1.1 Purpose
This Software Requirements Specification (SRS) defines the functional and non-functional requirements for **SeekingForJade** (赌石 — *Stone Gambling Simulator*), a 3D multiplayer lapidary simulation and stone gambling game built with **Unity 6 (6000.6.0f1)**, **URP 17.7.0**, and **Unity Netcode for GameObjects (NGO 2.13.2)**.

### 1.2 Scope & Core Pillars
Inspired by the gemstone markets of Myanmar (Hpakant) and China (Ruili, Tengchong, Guangdong), players inspect rough, crust-covered (*pí*, 皮) boulders, weigh geological and optical clues, purchase or forage stones, cleave them physically in 3D, and appraise/sell exposed jade slabs in a shared workshop and open-air bazaar.

Core design pillars:
1. **Authentic Stone Gambling Loop**: Forage or buy rough stones, inspect internal translucency with multi-spectrum optical flashlights, decide whether to risk cutting, and appraise exposed jade slabs.
2. **Physical Mesh Slicing**: Dynamic runtime 3D plane slicing cleaves boulders into physical halves or multi-chunk shards, exposing procedurally generated internal crystal structures, veins, and flaws.
3. **Multiplayer Bazaar & Social Tension**: Server-authoritative shared workshop and market stall where players watch live cuts, react to drops, trade/hand off stones, and cash out on a shared appraisal scale.
4. **Graduated Equipment Progression**: From crude throw-and-smash breaks (`40%` value) to manual saws (`75%`), precision workshop drop saws (`100%`), and industrial diamond wire rigs (`115%`).

---

## 2. User Roles & Actors
| Actor | Description | Authority |
| :--- | :--- | :--- |
| **Host / Server** | Player running the authoritative NGO server + local client | Spawns/despawns rocks, runs physics shattering, saw slicing, market restocks, wallets, and handoffs |
| **Client Prospector** | Remote player connected to the bazaar session | Controls local movement/camera/torch, sends `[ServerRpc]` requests for mining, buying, clamping, cutting, selling, and handoff |
| **Master Chen (NPC)** | Bazaar jade merchant (`JadeTraderNPC`) | Presents 4 physical candidate boulders on coasters, gives gemological advice, and appraises/buys sliced jade placed on the brass scale |

---

## 3. Functional Requirements

### FR-1: Rock Sourcing & Quarry
- **FR-1.1 Free Foraging Quarry (`MiningPile`)**:
  - Located near the workshop clearing (`X = -3.8, Z = 2.5`).
  - Players interact with `[E]` to mine a free `Hpakant River Boulder` (`RequestMineRockServerRpc` / `TryMineRock`).
  - Prevents bankruptcy by ensuring players can always forage raw stones.
- **FR-1.2 Trader Physical Inspection Display (`JadeTraderNPC`)**:
  - Master Chen displays **4 physical candidate boulders** on wooden coasters (`MarketSlot_0`..`3`) across his counter table.
  - Players can inspect each candidate with their flashlight before buying.
  - Pressing `[E]` or `[B]` on a display boulder (or `[B]` at the stall for quick buy) purchases that exact boulder into the player's hands, deducting cash from their server-authoritative `PlayerWallet`.
  - Purchased display slots automatically restock on the server after a `12s` countdown (`RESTOCK_DELAY`).

### FR-2: Optical Gemological Inspection (`InspectionFlashlight`)
- **FR-2.1 Controls**: `[F]` toggles flashlight power; `[T]` cycles optical spectrum mode.
- **FR-2.2 Spectrum Modes**:
  - **Warm Yellow (3000K)**: Penetrates deep into the crust; highlights internal translucency (*water level* / 水头) and color saturation.
  - **Cool White (6500K)**: High-contrast inspection for surface crystal grain (*shā lí*, 沙粒) and outer crust fissures.
  - **UV Purple (365nm)**: Fluorescent scan for synthetic polymer resin fills and fracture dyes (`Type-A` check).
- **FR-2.3 Subsurface Optical Light Halo (`ProceduralRock.InspectWithLight`)**:
  - Casts a calibrated subsurface point light (`intensity 0.22–1.15`, `range 0.35–0.95m`) tinted toward the hidden core jade color and scaled by `translucency`.
- **FR-2.4 Tape-Wrapped Blocking**:
  - Boulders flagged `isTapeWrapped` completely block the subsurface optical halo and display an opaque tape warning on the HUD Torch Inspection Card.

### FR-3: Cutting & Slicing Progression
| Tier | Cutting Method | Description | Value Retention | Fracture Behavior & Risk |
| :--- | :--- | :--- | :--- | :--- |
| **Tier 1** | **Throw & Smash** | `[L-Click]` hurls held stone at hard floor/walls (`RockImpactBreaker`) | **40% Value (-60% penalty)** | Violent 3-piece multi-chunk shatter (2 halves + chipped shard `pieceC`), `+0.45` crack severity. |
| **Tier 2** | **Hand Saw / Portable** *(Planned)* | Slow manual hand saw for small cobbles | **75% Value** | Rough hand-cut surface, slight unevenness. |
| **Tier 3** | **Workshop Drop Saw** (`CuttingSawStation`) | Motorized circular diamond blade with coolant (`[E]` clamp -> `[E]` start -> `[E]` reset) | **100% Value** | Clean planar slice (`MeshSlicer`) exposing internal jade cross-sections. Zero flaw penalty. |
| **Tier 4** | **Wire / Gang Saw** *(Future)* | Industrial diamond wire for massive boulders | **115% Value** | Ultra-thin kerf, multi-slab yield with pristine polish. |

### FR-4: Procedural Jade Generation & Valuation Formula
- **FR-4.1 Rarity Tiers (`JadeRarity`)**:
  1. **Brick Stone (砖头料)**: Ash grey/chalk (`$5/kg`, translucency `0.02–0.10`)
  2. **Bean Green (豆青)**: Muted pea green (`$80/kg`, translucency `0.15–0.35`)
  3. **Apple Green (苹果绿)**: Vibrant emerald green (`$450/kg`, translucency `0.40–0.70`)
  4. **Lavender (春色 / 紫罗兰)**: Soft violet-purple (`$900/kg`, translucency `0.50–0.80`)
  5. **Imperial Glass (玻璃种帝王绿)**: Glowing hyper-translucent emerald (`$3,500/kg`, translucency `0.85–1.00`)
- **FR-4.2 Quality Attributes (`JadeQuality`)**: `translucency` (`0..1`), `purity` (`0..1`), `crackSeverity` (`0..1`).
- **FR-4.3 Valuation Formula**:
  $$\text{Value} = \max\left(5, \text{round}\left(\text{Weight}_{\text{kg}} \times \text{BasePrice} \times \text{PurityMult} \times \text{TranslucencyMult} \times \text{CrackPenalty} \times \text{ExposedRatio} \times \text{CutEfficiency}\right)\right)$$
  where `PurityMult = lerp(0.3, 1.5, purity)`, `TranslucencyMult = lerp(0.5, 2.0, translucency)`, `CrackPenalty = lerp(1.0, 0.2, crackSeverity)`.

### FR-5: Boulder Varieties
| Variety | Crust Description | Characteristics | Flashlight Inspection | Stall Price |
| :--- | :--- | :--- | :--- | :--- |
| **Hpakant River Boulder** *(帕敢水石)* | Weathered golden-tan river cobble | Balanced odds, smoothed alluvial rind | Full penetration | `$150` |
| **White Salt Boulder** *(白盐沙)* | Chalky pale white sand crust | Pristine icy/glass jade potential | High penetration | `$300` |
| **Mo-Sha Black Boulder** *(莫西沙黑乌砂)* | Charcoal-black waxy rind | Coveted for glassy imperial green; fissure risk | Moderate penetration | `$450` |
| **Tape-Wrapped Mystery Boulder** *(胶带赌石)* | Opaque yellow industrial packing tape | High-stakes blind gamble (`UV 365nm Pro` partial peek) | **BLOCKED** | `$250` |
| **Mountain Quarry Boulder** *(山石)* | High-altitude grey slate crust | Heavy high-weight boulders; elevated purity & fissure variance (`+15%` origin multiplier) | Moderate penetration | `$220` |
| **Old Mine Lao Keng Boulder** *(老坑料)* | Ancient mossy weathered bronze rind | Finest translucent glass-water seams; low cracks (`+35%` origin multiplier, VIP Auction lot) | Deep clear glow | `$520` (VIP) |

### FR-6: Multiplayer Bazaar, Scale Appraisal & Player Handoff
- **FR-6.1 Per-Player Economy**: Each spawned player owns a networked `PlayerWallet` (starting cash `$150`) synchronized via `NetworkVariable<int>`.
- **FR-6.2 Shared Appraisal Scale**: Players place sliced jade pieces onto `AppraisalScalePlate` and press `[E]` to sell; the server evaluates all unique sliced rocks within `scaleCheckRadius`, despawns them, credits the seller's wallet, plays coin SFX, and displays Master Chen's appraisal line.
- **FR-6.3 Player-to-Player Handoff & Swap**: While carrying a rock and aiming at another player within reach, pressing `[E]` hands the rock over (or swaps rocks if both players are carrying one), updating both players' `netCarriedRock` and displaying toast feedback.

### FR-7: Cozy Low-Poly Visuals, uGUI HUD & Soundscapes
- **FR-7.1 HUD (`GameHUD`)**: Responsive uGUI + TextMeshPro overlay (`1920x1080` reference) displaying crosshair, gold-badged interaction prompts, Master Chen typewriter dialogue box, Lapidary Mini-Game precision gauge, Torch Inspection Card, and Wallet + transaction toast.
- **FR-7.2 Workshop & Bazaar Audio**: 3D spatialized SFX for saw cutting, window grinding, core drilling, lathe chiseling, diamond buffing, slice chime, rock smash, pickup/clamp/handoff, mining, coins, and flashlight clicks, plus looping 3D campfire crackle and 2D valley breeze ambience.

### FR-8: Lapidary Crafting & Processing Mini-Games
- **FR-8.1 Window Grinding (*Kāi Chuāng*, `WindowGrindingStation`)**: Accepts uncut boulders; holding `[E]` grinds a coin-sized jade peeking window onto the crust (`45%–80%` exposed value multiplier) and strips tape wrapping while keeping heat inside the sweet spot (`0.32–0.76`).
- **FR-8.2 Core Drilling Press (`CoreDrillingStation`)**: Accepts saw-cut slabs; holding `[E]` within the pressure sweet spot (`0.30–0.75`) extracts a new networked cylindrical jade core (`1.8x–2.6x` multiplier) while marking the source slab as drilled (`60%` remaining weight).
- **FR-8.3 Bangle & Pendant Carving Lathe (`CarvingLatheStation`)**: Accepts cut slabs or drilled cores; `[R]` switches between **Pendant** (`3` passes, `3.0x–5.5x` multiplier) and **Bangle** (`4` passes, `6.0x–10.0x` multiplier), and `[E]`/`[Space]` strikes oscillating chisel passes to morph the stone into faceted jewelry.
- **FR-8.4 Diamond Buffing Wheel (`BuffingWheelStation`)**: Accepts any exposed jade piece (`PolishLevel < 0.99`); holding `[E]` polishes surface smoothness from `0.45` up to `0.98` (`+35%` Mirror Polish valuation bonus).

### FR-9: Economy Progression, Boulder Origins, VIP Auctions & Workshop Upgrades
- **FR-9.1 Player Progression Ranks (`PlayerProgression`)**: Tracks per-player lifetime earnings, pieces sold, and crafted items via NGO `NetworkVariable`s across four ranks:
  - **Apprentice** (`$0`, `0%` bonus) -> **Cutter** (`$1,200`, `+5%` appraisal bonus) -> **Master Appraiser** (`$4,500`, `+12%` appraisal bonus) -> **Jade Tycoon** (`$12,000`, `+20%` appraisal bonus).
  - Rank progress bar displays below `WalletPanel` in `GameHUD`, and promotions trigger a server-verified `ClientRpc` toast.
- **FR-9.2 Specialized Boulder Origins (`BoulderOrigin`)**: `RockData` and `RockNetworkState` embed geological origin metadata (`RiverGravel`, `MountainQuarry`, `MoSha`, `OldMineLaoKeng`) with translucency, purity, crack-risk, and value multipliers (`MountainQuarryBoulder.asset` `1.15x`, `OldMineLaoKengBoulder.asset` `1.35x` with elevated Apple/Lavender/Imperial odds).
- **FR-9.3 VIP Auction Pavilion (`VipAuctionHouse`)**: Live server-authoritative auction house featuring rotating certified boulders (`OldMineLaoKeng`, `MoSha`, `MountainQuarry`), `[E]` Start / Bid and `[B]` Jump Bid inputs, anti-snipe timer extensions (`7s`), dynamic NPC rival bidders (*Baron Wu*, *Lady Lin*, *Collector Zhao*, *Merchant Song*), NGO peer bidding, gavel payout/delivery, and a top-center `VipAuctionBanner` HUD ticker.
- **FR-9.4 Workshop Tool Upgrades (`WorkshopUpgradeStation`)**: Server-authoritative shared workshop upgrades cycleable with `[R]` and purchasable with `[E]` at `UpgradeBenchStation`:
  - **High-Power 365nm UV Torch** (`$450`, Apprentice+): extends inspection range (`3.0m -> 4.5m`), adds `UV 365NM PRO` deep clarity/crack telemetry, and partially penetrates tape wrapping.
  - **Laser-Guided Wire Saw** (`$950`, Cutter+): faster cutting (`2.5s -> 1.35s`), `115%` precision cut value retention (`cutEfficiency = 1.15f`), and live crimson saw laser guide (`LaserGuideBeam`).
  - **Automated Hydraulic Clamps** (`$1,400`, Cutter+): auto-starts & auto-retracts `CuttingSawStation` on clamp and grants `+25%` processing speed + wider sweet spots (`±0.06`) across all Milestone 4 lapidary stations.

### FR-10: Multiplayer Character Animations, Third-Person Torch Beam, Emotes & NPC Life
- **FR-10.1 Networked Locomotion & Posture (`PlayerVisuals`, `PlayerMovement`, `UpperBodyMask`)**: Remote peers animate continuously via owner-synced 2D directional locomotion (`MoveX`, `MoveZ`, `Speed`, `IsGrounded`, `IsSprinting`), `IsCarrying` / `IsWorking` UpperBody layer overrides, head/neck look-pitch tracking, and one-shot `Mining`, `Throw`, and `Interact` triggers.
- **FR-10.2 Visible Third-Person Torch Beam**: Non-owner peers display a calibrated handheld flashlight beam (`ThirdPersonTorchSpot` + translucent `TorchBeamCone`) tinted to the active inspection mode (`Warm 3000K`, `Cool 6500K`, `UV 365nm`) and oriented along their aim direction.
- **FR-10.3 Expressive Co-op Emotes (`[G]` / `[1–4]`)**: Players toggle the bottom Emote Bar (`[G]`) and trigger synchronized social emotes (**Wave**, **Point**, **Applaud**, **Celebrate**) with procedural/keyframed motion, HUD toast notifications, and spatialized SFX (`SFX_EmoteClap`, `SFX_EmoteCheer`).
- **FR-10.4 Animated Master Chen NPC (`MasterChenAnimator`)**: Master Chen tracks approaching players within `7m` using clamped head/neck look-at rotation and plays synced reactions (`Greet`, `Appraise`, `Celebrate`) during dialogue, boulder purchases, and high-tier scale appraisals (`>= Lavender` or `$800+`).

### FR-11: Interactive Shop Focus Camera, Merchant Bargaining & Networked Quest System
- **FR-11.1 Cinematic Shop Focus Camera (`ShopCameraController`)**: Interacting (`[E]`) with Master Chen's display boulders or `UpgradeBenchStation` transitions the player's camera into a close-up inspection view anchored to the courtyard customer arc without pausing live multiplayer. Supports `[A]`/`[D]`/scroll lot switching, `[L-Click]` drag `360°` boulder rotation, `[F]`/`[T]` direct torch inspection, `[E]`/`[B]` purchase, and automatic lot shifting if a remote peer claims the viewed boulder mid-browsing.
- **FR-11.2 Rank-Scaled Merchant Bargaining (`[H]`, `JadeTraderNPC`)**: Players may haggle once per display rock (`RequestHaggleDisplayRockServerRpc`) for a `-10%` to `-15%` price reduction (`Apprentice 45%/10%`, `Cutter 60%/12%`, `Master Appraiser 75%/14%`, `Jade Tycoon 85%/15%`) with server-authoritative tracking (`haggledRocksServer`), synced `MarketPrice`, Master Chen reaction animations, and stacked HUD dialogue feedback.
- **FR-11.3 Two-Tier Guild Quest Board (`QuestManager`, `QuestBoardStation`)**:
  - **Anti-RNG Promotion Exams**: Three sequential skill/process exams (**Exam I: Cutter `+$250`**, **Exam II: Master Appraiser `+$600`**, **Exam III: Jade Tycoon `+$1,500`**) tracking grinding, saw cuts, scale sales, cores, mirror polish, upgrades, VIP auction bids, and carved jewelry across the workshop.
  - **Shared Co-op Collector Orders**: Deterministic room-wide buyer contracts (*Baron Wu*, *Lady Lin*, *Collector Zhao*, etc.) granting `+30%–50%` sale value + flat bonus cash upon matching scale delivery, manually refreshable (`[R]` at board, `12s` cooldown) and persisted in `SaveSlotManager`.
- **FR-11.4 Quest Tracker HUD (`[J]`)**: Toggleable top-left `QuestTrackerPanel` on `GameHUD` showing active Promotion Exam steps, current Co-op Collector Order terms, and completion celebrations.

### FR-12: Expanded Valley Locations, Mining Hotspots, Trophy Showcase & Day/Night Bazaar
- **FR-12.1 Unobstructed Courtyard, Impassable Mountains & Stylized Biomes (`ValleyZoneManager`, `ValleyZoneGate`, `ValleyHazardRespawn`, `Milestone8Setup`)**:
  - Single-scene `~144m x 144m` enclosed Jade Valley surrounded by steep `>70°` impassable mountain cliffs so NGO movement and 3D Vivox proximity voice stay continuous while preventing gate-skipping; an unobstructed `6.2m` Courtyard Ring Road + 4 clear radial spokes around the central Campfire hearth separate NW Craft Hub, East Market Plaza (`TraderStall`, adjacent `TrophyShowcaseStand`, `UpgradeBenchStation`, `QuestBoardStation`, `TimeBellStation`), standalone South VIP Auction Terrace, and SW 3 Starter Quarries.
  - Three canyon mouths use wall-to-wall diegetic barriers unlocking permanently upon completing the corresponding Promotion Exam OR reaching the matching `LapidaryRank` (`Cutter` / `MasterAppraiser` / `JadeTycoon`), persisted in `SaveSlotManager`:
    - **Hpakant Riverbed Archipelago** (*BrokenBridge* -> restored timber bridge, 3 alluvial islands with footbridges, lily pads, lotus blossoms, vines, and `ValleyHazardRespawn` river floor).
    - **Snowy Highland Peaks** (*Rockslide* -> cleared rockslide leading to 3 snow-dusted rocky peaks connected by hanging rope suspension bridges over a `ValleyHazardRespawn` chasm).
    - **Subterranean Old Mine *Lao Keng*** (*FloodedMineBlockade* -> drained/unboarded tunnel into a `100%` enclosed dark cavern with timber arches, warm lanterns, mine rails, ore minecarts, pickaxes, hardhats, and emerald veins).
- **FR-12.2 Multi-Node Quarry Hotspots (`MiningHotspotManager`, `MiningPile`)**: Three outcrops per zone rotate glowing `ValueSurge (+35% Value)` and `LuckyVein (+1 Rarity Tier)` bonuses after 2 extractions or `55s`.
- **FR-12.3 Masterpiece Trophy Showcase & Compendium (`TrophyShowcaseStation`, `JadeCompendiumManager`, `[C]`)**: Players mount/retrieve up to `3` exposed or crafted jade pieces on `TrophyShowcaseStand` right beside Master Chen's stall (synchronized `3D` spinning previews, `+2%–4%` per pedestal up to `+12%` Master Chen appraisal bonus). `[C]` / Pause Menu opens the Collector's Jade Compendium tracking discovered origins, rarities, forms, and highest single sale.
- **FR-12.4 Dynamic Day/Night Cycle, Paid Time Bell ($400) & Night Shadow Auctions (`DayNightCycleManager`, `VipAuctionHouse`)**: Continuous `8`-minute cycle (`5m` day / `3m` dusk+night) modulating directional lighting, sky/ambient color, courtyard lanterns, `TimeBadgePanel` HUD clock, server-authoritative paid courtyard `TimeBellStation` (`[E] — $400` skip), and boosted `OldMineLaoKeng`/`MoSha` Night Shadow Auctions.

### FR-13: Bazaar Curiosities Stall, Toys, Costumes & Co-op Fun
- **FR-13.1 Curiosities & Novelty Stall (`CuriositiesShop`, `ShopCameraController`, `Milestone9Setup`)**: Server-authoritative gold-sink stall (`CuriositiesStall`) with close-up Shop Focus Camera browsing (`EnterCuriositiesFocus`: `[E]` inspect, `[A]`/`[D]`/scroll browse exhibits, `[E]`/`[B]` buy/equip, `[Q]`/`[Esc]` exit) offering `ShrinkElixir` (`$350`), `GiantElixir` (`$550`), `BrassMegaphone` (`$650`), repeatable `JadeFireworkPack` (`$200` / `+5` charges, max `99`), `HandcartUnlock` (`$450`), and `4` Artisan Costumes (`SilkCap`, `MinerHelmet`, `AppraiserLoupe`, `TycoonRobe`), persisted across saves in `SaveSlotManager`.
- **FR-13.2 Size Elixirs & Synchronized Costumes (`PlayerToysController`, `PlayerMovement`, `PlayerVisuals`, `GameHUD`)**:
  - `[X]` toggles unlocked `0.45x` / `1.65x` scale with foot-anchored `CharacterController` resizing, proportional camera eye-height, stride speed/jump scaling, and pitch-shifted footstep/emote audio; `[U]` cycles unlocked bone-attached hats & garments (including `MinerHelmet` cave headlamp).
  - Compact bottom-left `ToysStatusPanel` displays active hotkeys/states without per-frame allocations.
- **FR-13.3 Vivox Proximity Megaphone (`ProximityVoiceManager`)**: `[N]` equips a visible brass horn that boosts input volume (`+6 dB`) and widens 3D Vivox proximity attenuation from `24m` (`4m` conv) to `85m` (`18m` conv), surfaced on the top-left voice status badge.
- **FR-13.4 Celebration Jade Fireworks & 5-Boulder Handcart (`JadeFireworkLauncher`, `BazaarHandcart`)**:
  - `[K]` fires server-validated sky rockets detonating into glowing low-poly URP `ParticleSystem` bursts (`Imperial Emerald`, `Lavender`, `Golden Dragon`), decaying flash lights, and spatial whistle/boom SFX.
  - `BazaarHandcart` stores up to `5` `RockNetworkState` boulders/slabs (`[E]` load/push, `[R]` unload), replicates smooth terrain-hugging movement via `NetworkTransform`, auto-recovers via `ValleyHazardRespawn`, and lets shrunken (`0.45x`) teammates hop in (`[B]`) to ride.

### FR-14: Dedicated Appraisal Counter, Valley Geometry QA & Biome Micro-Dressing
- **FR-14.1 Dedicated Appraisal Side-Counter (`JadeTraderNPC`, `PlayerInteraction`, `Milestone10Setup`)**: Separate `AppraisalSideCounter` at `(9.45, 0, 7.85)` featuring a velvet weighing tray, desk lamp, and animated two-pan brass balance scale (`ScaleBeamPivot` tilting proportionally to weighed kg using zero-GC `OverlapSphereNonAlloc`). Carrying exposed/crafted jade and pressing `[E]` places it directly onto the velvet mat (`RequestPlaceCarriedRockOnScaleServerRpc`); empty-handed `[E]` appraises and sells without overlapping Master Chen's boulder shop counter.
- **FR-14.2 Geometry, Collider & Material QA (`Milestone8Setup`, `Milestone10Setup`)**: Shore-to-shore Zone 2 and rim-to-rim Zone 3 bridges clear all island/peak centers; trunk `CapsuleCollider`s grounded on all `33` valley trees; zero degenerate `BoxCollider`s; calibrated URP material luminance (`M_Stylized_Lantern` `0.59`); rich thematic micro-dressing across Zones 1–4.

---

## 4. Non-Functional Requirements
- **NFR-1 Multiplayer-First Authority**: All gameplay state mutations (rock spawning, shattering, saw slicing, market purchases, scale sales, wallets, rock handoffs) run server-authoritatively under NGO `NetworkBehaviour`.
- **NFR-2 Deterministic Bandwidth Efficiency**: Procedural rocks replicate via compact `RockNetworkState` (seed + slice plane + metadata) rather than streaming raw vertex buffers.
- **NFR-3 Rendering & Art Direction**: URP Lit materials calibrated to `0.04–0.82` diffuse luminance, ACES Tonemapping + clamped Bloom, following the Master Chen (`Trader_Character.fbx`) benchmark in `.agents/skills/seeking-for-jade-art-style/SKILL.md`.
- **NFR-4 Input System**: All player input uses `UnityEngine.InputSystem` (`Keyboard.current` / `Mouse.current` / `InputSystem_Actions.inputactions`).
- **NFR-5 Performance**: Zero per-frame GC allocations in `Update()`/`LateUpdate()`; audio assets configured with `forceToMono` on 3D sources and appropriate `AudioClipLoadType` (`DecompressOnLoad` / `CompressedInMemory` / `Streaming`).
