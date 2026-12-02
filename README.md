# SeekingForJade (赌石 - Stone Gambling Simulator)

> **A 3D Multiplayer Lapidary Simulation & High-Stakes Stone Gambling Game**  
> Built with **Unity 6 (6000.6.0f1)**, **Universal Render Pipeline (URP 17.7.0)**, and **Unity Netcode for GameObjects (NGO 2.13.2)**.

---

## 💎 Game Overview & Core Concept

**SeekingForJade** is inspired by the legendary real-world phenomenon of **Dǔshí** (赌石 - *"Stone Gambling"*), centered around the gemstone markets of Myanmar (Hpakant) and China (Ruili, Tengchong, Guangdong).

In stone gambling, raw jadeite boulders extracted from ancient alluvial riverbeds are encrusted with an opaque, weathered outer crust (*pí*, 皮). Looking from the outside, a multi-million-dollar imperial green boulder looks identical to an ordinary gravel river rock. Buyers must rely on geological clues, weight, skin texture, and specialized gemological flashlights to peer into the crust before placing their bets. 

Once purchased, the moment of truth arrives: the rock is cut open. One cut can make you an overnight millionaire, or leave you holding worthless gravel (*"One knife poor, one knife rich, one knife wearing linen cloth, one knife wearing silk"*).

### Core Pillars
1. **Authentic Stone Gambling Loop**: Forage or buy rough stones, inspect internal translucency with optical flashlights, decide whether to risk cutting, and appraise the exposed jade slabs.
2. **Physical Mesh Slicing**: Every cut is a true dynamic 3D plane slice. Rocks physically cleave in two, exposing unique, procedurally generated internal crystal structures, veins, and flaws.
3. **Multiplayer Bazaar & Social Tension**: Players gather in a shared workshop and open-air market, watching each other cut stones live, reacting to epic drops, trading slabs, and placing bets.
4. **Graduated Equipment Progression**: From desperate "throw-and-smash" starter cuts that damage stones, to manual hand saws, precision workshop drop saws, and industrial diamond wire rigs.

---

## 🎮 Gameplay Mechanics & Systems

### 1. Rock Sourcing
- **Mining Quarry (Free Foraging)**:
  - An alluvial rock mound located near the workshop.
  - Players can mine free raw boulders on a short cooldown (15s prototype).
  - Ensures players can never go bankrupt and can always rebuild their bankroll through foraging.
- **Trader Stall & Bazaar NPC (Master Chen) - Physical Inspection Display**:
  - Rather than blind menu purchases, Master Chen displays **4 physical candidate boulders** on wooden coasters across his counter table.
  - Players can walk up to each stone and shine their gemological flashlight directly into the crust to check the subsurface light halo, internal color tint, and grain flaws *before* risking their money.
  - Pressing `[E]` on any candidate boulder purchases that exact rock off the coaster.
  - Automatically restocks sold slots with new procedural stones on a countdown.
  - Sells graded varieties: Hpakant River Cobble ($150), White Salt Boulder ($300), Mo-Sha Black Boulder ($450), and Mystery Tape-Wrapped Boulder ($250).

### 2. Gemological Inspection (Flashlight System)
Specialized lapidary torches shine through the rock crust to reveal optical clues before cutting:
- **Subsurface Optical Light Halo**:
  - When the torch is pressed against the crust, an internal point light blooms from beneath the outer rind.
  - The halo's radius and intensity scale with the stone's hidden `translucency` (*water level* / 水头).
  - The emitted light tints dynamically with the core jade color (emerald green, imperial glass, lavender, or murky brick grey).
  - **Tape-Wrapped Boulders**: Completely block the halo with an in-game warning notification.
- **Warm Yellow Beam (3000K)**:
  - Penetrates deep into the stone body.
  - Highlights internal translucency, color saturation, and light absorption.
- **Cool White Beam (6500K)**:
  - High-contrast inspection for surface crystal grain, sand texture (*shā lí*, 沙粒), and outer crust fissures.
- **UV Purple Beam (365nm)**:
  - Fluorescent detection for synthetic resin fills, glue-injection scams (*B+C goods*), and fracture dyes.
- **Window Grinding (*Kāi Chuāng*, 开窗 - Planned)**:
  - Use a small diamond burr tool to polish off a coin-sized patch of crust, creating a "peeking window" to increase the rock's resale value without a full cut.

### 3. Slicing & Cutting Progression
Cutting determines how much market value is preserved from the raw gemstone:

| Tier | Cutting Method | Description | Value Retention | Fracture Behavior & Risk |
| :--- | :--- | :--- | :--- | :--- |
| **Tier 1** | **Throw & Smash** | Pick up and violently hurl stone at hard floor/walls | **40% Value (-60% penalty)** | **Violent Multi-Chunk Shatter**: Splits into 3 irregular pieces (two main halves + chipped shard `pieceC`) with dynamic scatter impulse. Adds `+0.45` internal crack severity. |
| **Tier 2** | **Hand Saw / Portable** | Slow manual hand saw for small cobbles | **75% Value** | **Moderate**: Rough hand cut surface, slight unevenness. |
| **Tier 3** | **Workshop Drop Saw** | Heavy motorized circular diamond blade with coolant | **100% Value** | **Clean Precision Cut**: Flawless planar slice exposing mirror-like internal jade cross-sections. Zero flaw penalty. |
| **Tier 4** | **Wire / Gang Saw (Future)** | Industrial diamond wire for massive boulders | **115% Value** | **Masterclass Yield**: Ultra-thin kerf, multi-slab yield with pristine polish. |

### 4. Procedural Jade Generation & Valuation Formula
Every rock has unique internal attributes generated from its seed:
- **Rarity Categories**:
  1. **Brick Stone (砖头料)**: Worthless limestone/calcite chalk, ash grey or dirty white ($5/kg).
  2. **Bean Green (豆青)**: Common, slightly opaque pale pea green ($80/kg).
  3. **Apple Green (苹果绿)**: Rare, vibrant, fresh emerald green ($450/kg).
  4. **Lavender (春色 / 紫罗兰)**: Epic, soft violet-purple hues ($900/kg).
  5. **Imperial Glass (玻璃种帝王绿)**: Legendary, hyper-translucent glowing deep emerald ($3,500/kg).
- **Quality Attributes**:
  - `Translucency` (0.0 to 1.0): How deep light travels through the stone (Chao/Water level).
  - `Purity` (0.0 to 1.0): Freedom from dark impurities, cotton spots, and mineral flecks.
  - `Crack Severity` (0.0 to 1.0): Natural fissures and impact fractures that dramatically discount value.
- **Valuation Formula**:
  $$\text{Value} = \text{Weight}_{\text{kg}} \times \text{BasePrice} \times \text{PurityMult} \times \text{TranslucencyMult} \times (1 - \text{CrackPenalty}) \times \text{CutEfficiency}$$

---

### 5. Boulder Varieties & Authentic Stone Gambling Types
Different geological origins produce radically different crust rinds (*pí*, 皮) and internal risks:

| Variety | Crust Description | Characteristics | Flashlight Inspection | Base Price |
| :--- | :--- | :--- | :--- | :--- |
| **Hpakant River Boulder**<br>*(帕敢水石)* | Weathered golden-tan river cobble | Alluvial stone smoothed by ancient northern rivers. Well-rounded crust with balanced odds. | Full penetration (reveals translucency & water level). | $250 |
| **Tape-Wrapped Mystery Boulder**<br>*(胶带赌石)* | Completely wrapped in opaque yellow industrial packing tape | Wrapped by shrewd merchants to conceal fractures or mask lower grades. The ultimate high-stakes blind gamble! | **BLOCKED**: Opaque plastic blocks optical penetration. | $400 |
| **Mo-Sha Black Boulder**<br>*(莫西沙黑乌砂)* | Charcoal-black waxy rind with rough sand grains | World-famous Burmese black stone. Coveted for concealing ultra-pure glassy imperial jade, with high risk of hidden dark fissures. | Moderate penetration (requires high-power beam). | $600 |
| **White Salt Boulder**<br>*(白盐沙)* | Chalky pale white sand crust | Ancient dry river deposit crust. Famous for yielding pristine, flawless icy glass jade cores. | High penetration (light easily scatters through white rind). | $500 |

### 6. Low-Poly Cozy Aesthetic (*How to Fish* Inspired)
- **Faceted Flat-Shaded Rendering**: Every model (trees, boulders, terrain, buildings) is constructed with unshared vertex normals to create sharp, stylized, tactile polygonal facets.
- **Enclosed Valley Clearing**: Rolling green hills encircle the workshop clearing, isolating players in a tranquil mountain gemstone sanctuary.
- **Winding Dirt Trails**: Warm dirt path ribbons link the central cutting workbench with the free foraging quarry and Master Chen's trading counter.
- **Workshop Lean-To Shelter**: Rustic timber timber posts, crossbeams, and a sloped cedar plank roof protect the lapidary equipment, with a warm hanging brass lantern illuminating night cuts.
- **Character Visual Presence**:
  - **First-Person Hands**: Stylized rolled-up sleeve cuffs, forearms, and hands holding the gemological flashlight.
  - **Multiplayer Third-Person Avatar**: Craftsman avatar with an artisan flat cap, visor, work apron, belt, and boots, managed automatically via `PlayerVisuals.cs`.

---

## 🛠 Technical Architecture

- **Engine**: Unity 6 (`6000.6.0f1`)
- **Render Pipeline**: Universal Render Pipeline (URP `17.7.0`)
- **Multiplayer**: Unity Netcode for GameObjects (`2.13.2`)
- **Input System**: New Input System (`com.unity.inputsystem 1.20.0`)
- **Procedural Generators**:
  - `LowPolyMeshGenerator.cs`: Procedural flat-shaded conifer pines, deciduous trees, faceted terrain, boulders, and path ribbons.
  - `LowPolyCharacterBuilder.cs`: Procedural first-person arms/hands and multiplayer artisan character meshes.
- **Custom Shaders**:
  - `SeekingForJade/JadeInternalURP`: Subsurface light wrap, procedural FBM vein noise, cotton mask, crack lines, vitreous specular polish, and `Cull Off` double-sided cap rendering.
- **Mesh Slicing Engine**:
  - `MeshSlicer.cs`: Real-time geometric plane-mesh split, angular vertex sorting around centroid, outwards-oriented normal winding, convex mesh collider generation, and dynamic material array management.
- **Editor Automation**:
  - `SceneSetupHelper.cs`: Full one-click prototype workbench, quarry, trader stall, environment, and rock generation via menu item `SeekingForJade > Setup Prototype Scene`.

---

## 🗺 Implementation Plan & Roadmap

### Milestone 1: Core Physics & Cutting Prototype ✅
- [x] Procedural icosphere deformed rock generator with non-uniform silhouettes.
- [x] Dynamic runtime 3D mesh plane slicer (`MeshSlicer.cs`).
- [x] Custom URP Jade SSS internal shader with procedural grain and veins.
- [x] Multi-spectrum inspection flashlight (`InspectionFlashlight.cs`).
- [x] Tier 1 Throw & Smash mechanic with impact detection and crude break penalty (`RockImpactBreaker.cs`).
- [x] Tier 3 Workshop cutting drop saw station with blade animation and audio (`CuttingSawStation.cs`).
- [x] Free rock foraging quarry with cooldown (`MiningPile.cs`).
- [x] NPC trader with buy catalog and appraisal scale selling (`JadeTraderNPC.cs`, `PlayerWallet.cs`).
- [x] Visual overhaul: dark slate workshop floor, industrial blade guard/hub, stable rock placement.

### Milestone 2: Low-Poly Visual Overhaul & Rock Diversity ✅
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

### Milestone 3: Multiplayer Synchronization & Bazaar Atmosphere 🔄
- [x] Network synchronization for procedural rocks (seed, weight, quality attributes replicated via NGO).
- [x] Networked impact shattering: Server-authoritative mesh split & shard scatter replicated across peers.
- [ ] Networked cutting station: Server-authoritative saw slicing and blade movement (`CuttingSawStation.cs`).
- [ ] Networked trader & appraisal scale: Synchronized market display sales and scale weigh-ins (`JadeTraderNPC.cs`).
- [ ] Player-to-player rock handoff / trade interaction.
- [ ] Proximity voice chat (Vivox integration).
- [ ] Workshop soundscapes: diamond blade grinding, water coolant spray, rock impact thuds.

### Milestone 4: Lapidary Crafting & Processing Mini-Games ⏳
- [ ] Window grinding station (*Kāi Chuāng*): mini-game to expose coin-sized jade patches.
- [ ] Core drilling: drilling cylindrical jade cores out of cut slabs.
- [ ] Bangle & pendant carving lathe: turn rough slabs into finished jewelry pieces for 3x - 10x value multipliers.
- [ ] Diamond buffing wheel: polish cut faces to mirror glassy finishes.

### Milestone 5: Economy, Progression & Metagame ⏳
- [ ] Player progression: Apprentice -> Cutter -> Master Appraiser -> Jade Tycoon.
- [ ] High-stakes VIP auction room with live bidding wars.
- [ ] Specialized boulder origins (e.g., Old Mine *Lao Keng*, Mo Sha, River Gravel vs. Mountain Quarry).
- [ ] Tool upgrades: High-power UV torches, laser-guided wire saws, automated hydraulic clamps.

---

## 📜 Changelog & Update History

All changes made to the codebase are tracked here in chronological order:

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

---

## 🕹 Quick Start & Controls

1. Open Unity 6 and load scene `Assets/Scenes/SampleScene.unity`.
2. Press **Play** and click **Host** on the NetworkUI overlay.
> 📍 **Master Chen's Trader Stall Location**: Follow the dirt path branching to the right of the central workbench shelter (coordinates `X = 3.8, Z = 2.5`). Master Chen stands proudly behind his counter presenting 4 candidate boulders on wooden display coasters with a brass appraisal scale on the left.

3. **Controls**:
   - **`[W] [A] [S] [D]`**: Move
   - **`[Space]`**: Jump / **`[Shift]`**: Sprint
   - **`[E]`**: Primary Interact:
     - Look at **Display Boulder**: Buy that specific boulder ($150 - $450)
     - Look at **Master Chen**: Talk / Ask for gemological stone gambling advice
     - Look at **Appraisal Scale Plate**: Sell sliced jade pieces resting on the scale
     - Look at **Saw Workstation**: Clamp carried rock or start precision cut
     - Look at **Mining Quarry**: Forage free rough boulder
     - Look at **Free Rock on ground**: Pick up rock
   - **`[B]`**: Quick Buy Boulder:
     - Look at **Display Boulder**: Buy that boulder
     - Look at **Master Chen**: Buy nearest available candidate boulder
   - **`[F]`**: Toggle Lapidary Inspection Flashlight on/off (shine directly on table rocks to inspect internal translucency and color before buying!)
   - **`[T]`**: Cycle flashlight optical spectrum (Warm Yellow 3000K -> Cool White 6500K -> UV Purple 365nm)
   - **`[Left Click]`**: Throw held rock (smash cut against hard surface, 3 fragments, -60% value penalty)
   - **`[Q]`** or **`[Right Click]`**: Drop held rock gently
   - **`[Esc]`**: Toggle mouse cursor lock / unlock (to interact with UI or Disconnect button)
