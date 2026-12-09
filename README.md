# SeekingForJade (赌石 - Stone Gambling Simulator)

> **A 3D Multiplayer Lapidary Simulation & High-Stakes Stone Gambling Game**  
> Built with **Unity 6 (`6000.6.0f1`)**, **Universal Render Pipeline (`URP 17.7.0`)**, and **Unity Netcode for GameObjects (`NGO 2.13.2`)**.

---

## 💎 Game Overview

**SeekingForJade** is inspired by the real-world phenomenon of **Dǔshí** (赌石 — *"Stone Gambling"*). Raw jadeite boulders are encased in a weathered, opaque outer crust (*pí*, 皮) that hides whether a stone holds worthless ash-grey limestone or multi-million-dollar Imperial Glass jade. Players inspect boulders with multi-spectrum gemological flashlights, weigh risks at Master Chen's bazaar stall, slice stones open in 3D, and cash out on the appraisal scale.

### Core Pillars
1. **Authentic Stone Gambling Loop**: Forage free river stones or inspect candidate market boulders with optical torches before risking cash.
2. **Physical 3D Mesh Slicing**: Real-time planar mesh slicing (`MeshSlicer`) cleaves boulders into halves or multi-chunk shards with procedural internal jade veins and flaws.
3. **Multiplayer Bazaar & Social Tension**: Server-authoritative NGO workshop and bazaar where players cut stones live, hand off/swap boulders, and appraise slabs together.
4. **Graduated Cutting Progression**: Crude Throw & Smash (`40%` value) -> Workshop Drop Saw (`100%`) -> Laser-Guided Wire Saw (`115%` value retention).

---

## 📚 Documentation

| Document | Description |
| :--- | :--- |
| **[Software Requirements Specification](Docs/SRS.md)** | Functional & non-functional requirements, gameplay rules, valuation formula, and boulder varieties. |
| **[Technical Architecture](Docs/Architecture.md)** | NGO multiplayer authority model, deterministic rock sync, mesh slicing, URP shader/lighting, UI, and audio architecture. |
| **[Implementation Plan & Roadmap](Docs/Implementation%20Plan.md)** | Milestone checklist across Core Prototype, Low-Poly Overhaul, Multiplayer Synchronization, Crafting, and Metagame. |
| **[Changelog & Update History](Docs/Changelog.md)** | Chronological log of all codebase, art, networking, and scene updates. |

---

## 🗺 Roadmap Overview

| Milestone | Status | Focus |
| :--- | :--- | :--- |
| **Milestone 1** | ✅ Complete | Core Physics, Dynamic 3D Mesh Slicing & Cutting Prototype |
| **Milestone 2** | ✅ Complete | Cozy Low-Poly Visual Overhaul, Bazaar Dressing & Boulder Diversity |
| **Milestone 3** | ✅ Complete | Multiplayer Synchronization (Saw, Trader, Wallets, Handoff), Vivox 3D Proximity Voice & Workshop Soundscapes |
| **Milestone 4** | ✅ Complete | Lapidary Crafting & Processing Mini-Games (*Kāi Chuāng*, Core Drilling, Carving, Polishing) |
| **Milestone 5** | ✅ Complete | Economy Progression Ranks, VIP Auction Pavilion, Specialized Origins & Tool Upgrades |
| **Milestone 6** | ✅ Complete | Multiplayer-Synced Character & NPC Animations, Visible Torch Beams & `[G]` Co-op Emotes |
| **Milestone 7** | ✅ Complete | Cinematic Shop Focus Camera, Haggle System & Two-Tier Quests / Co-op Orders |
| **Milestone 8** | ✅ Complete | Seamless Valley Expansion (Impassable Mountains, Diegetic Barriers & 4 Stylized Biomes), Clear Ring Road Paths, Hotspots, Trophy Showcase Beside Master Chen & `$400` Paid Day/Night Time Bell |
| **Milestone 9** | ✅ Complete | Bazaar Toys, Cosmetics & Co-op Gold Sinks: `CuriositiesStall`, Size Elixirs (`0.45x`/`1.65x`), `85m` Vivox Megaphone, Artisan Costumes, Jade Fireworks & 5-Boulder Handcart |
| **Milestone 10** | ✅ Complete | Valley QA (Trimmed Z2/Z3 Bridges, `33/33` Tree Colliders, `0` Bad Colliders & Calibrated Lanterns), 4-Biome Micro-Dressing & Dedicated Animated `AppraisalSideCounter` |
| **Milestone 11** | ✅ Complete | Expanded 6-Form Carving Workshop (+ Flawed Failure), Stackable Jade Modifiers, 8 Rarities, 6 Origins & Relics of the Jade Deity (Trophy Auras) |
| **Milestone 12** | ✅ Complete | Rare Tiered/Timed Hotspots, Temporary Motherlodes, Elemental World Events & Charm/Night-Auction Gold Sinks |
| **Milestone 13** | ✅ Complete | Exam-Only Zone Unlocks, 1–3 Shared Contracts + `[J]` Journal, Photo Compendium Book, Mirror, Stone Basketball & Benches |
| **Milestone 14** | ⏳ Planned | Performance Audit: Static Mesh Batching, Shadow/Light Culling, Zero-GC Loops & NGO Bandwidth Tuning |

---

## 🕹 Quick Start & Controls

1. Open **Unity 6 (`6000.6.0f1`)** and load `Assets/Scenes/SampleScene.unity`.
2. Press **Play** to enter the **Main Menu**: click **New Game** (or **Continue** / **Load Game** to resume a saved workshop), **Join Multiplayer** to connect to a host IP/port, or **Settings** / **Controls & Guide**.
3. Explore **Central Jade Valley** along the unobstructed `6.2m` Courtyard Ring Road and 4 radial spokes: visit **Master Chen's Market Plaza** on the East side (`TraderStall` with adjacent `TrophyShowcaseStand`, `UpgradeBenchStation`, `QuestBoardStation`, and the `$400` `TimeBellStation`), or forage stones across the **3 Starter Quarry outcrops** to the South-West (following glowing Hotspot crystals) — then unlock the canyon passes into **Hpakant Riverbed Archipelago** (West via restored river bridge), **Snowy Highland Peaks** (North past cleared rockslide & suspension bridges), and **Old Mine *Lao Keng*** (East inside the drained underground cavern).
4. Process stones at the **5 Lapidary Stations** grouped along the North-West Craft Hub (`BuffingWheelStation`, `WindowGrindingStation`, `CuttingWorkbench`, `CoreDrillingStation`, `CarvingLatheStation`), bid at the standalone South **VIP Auction Terrace**, and showcase masterpieces on **`TrophyShowcaseStand`**.

| Input | Action |
| :--- | :--- |
| **`[W] [A] [S] [D]`** | Move |
| **`[Space]` / `[Shift]`** | Jump / Sprint |
| **`[E]` / `[Hold E]`** | Interact / Open Close-Up Shop Camera (Stall & Upgrade Bench) / Open **Guild Contract Board** / Sit on **Campfire Benches** / Reset **Basketball Scoreboard** / Mount & Collect at Stations / **Hold `[E]`** to Grind, Drill, or Buff / Bid in VIP Auction / **Hand Off or Swap rock with another player** |
| **`[A]`/`[D]` / `[L-Click]` / `[Q]`** | Inside Close-Up Shop Focus: Switch Lot (`[A]`/`[D]`/Scroll), Rotate Boulder `360°` (`[L-Click]` drag), Haggle Price (`[H]`), Buy Boulder (`[B]`), Exit Focus (`[Q]`/`[R-Click]`/`[Esc]`) |
| **`[R]`** (or **`[Space]`** on Lathe) | Talk to Master Chen (`[R]`) / Strike Carving Lathe chisel pass (`[Space]`) / Cycle 6 Carving Lathe blueprints (`[R]`) / **Cycle Upgrade Catalogue or Refresh Contract Board (`[R]`)** |
| **`[H]` / `[J]`** | **Haggle** with Master Chen in Close-Up Shop Focus (`[H]`) / Open **Co-op Quest Journal Window** (`[J]`) |
| **`[G]` / `[1–4]` / `[C]`** | Open Co-op Emote Bar (`[G]`) and trigger Wave, Point, Applaud, or Celebrate / **Open Illustrated Compendium Book (`[C]`)** |
| **`[X]` / `[N]` / `[K]` / `[U]`** | **Curiosities Toys & Cosmetics**: Cycle Size Elixirs (`[X]`), Toggle `85m` Vivox Megaphone (`[N]`), Launch Jade Firework (`[K]`), Cycle Artisan Costume (`[U]`) |
| **`[E]` / `[R]` / `[B]` (Handcart)** | Load Boulder / Push Cart (`[E]`), Unload Top Boulder (`[R]`), Hop In/Out when Shrunken `0.45x` (`[B]`) |
| **`[M]`** | Mute / Unmute Vivox microphone (Open Mic default) |
| **`[V]`** | Hold to transmit in Push-to-Talk voice mode (when enabled in Settings or Inspector) |
| **`[B]`** | Quick Buy at Master Chen's stall / **Place Jump Bid at VIP Auction Pavilion** |
| **`[F]`** | Toggle Gemological Inspection Flashlight (shine on table boulders before buying) |
| **`[T]`** | Cycle optical spectrum (`Warm 3000K` -> `Cool 6500K` -> `UV 365nm`) |
| **`[Left Click]`** | Throw held rock (Throw & Smash: 3 jagged fragments, `-60%` value penalty) |
| **`[Q]` / `[Right Click]`** | Drop held rock gently / Eject or collect piece early from lapidary stations |
| **`[Esc]`** | Open Pause Menu (Resume, Save Game, Settings, Controls & Guide, Main Menu, Quit) |
| **`[F9]`** | Log HUD diagnostic snapshot & auto-recover static HUD canvas |
