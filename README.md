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
| **Milestone 8** | ✅ Complete | Seamless Valley Expansion (Riverbed, Quarry, Lao Keng Vault), Spacious Courtyard, Mining Hotspots, Trophy Showcase & Day/Night Market |
| **Milestone 9** | ⏳ Planned | Co-op Gold Sinks: Size Pills, Vivox Megaphone, Artisan Costumes, Fireworks & Handcart |

---

## 🕹 Quick Start & Controls

1. Open **Unity 6 (`6000.6.0f1`)** and load `Assets/Scenes/SampleScene.unity`.
2. Press **Play** to enter the **Main Menu**: click **New Game** (or **Continue** / **Load Game** to resume a saved workshop), **Join Multiplayer** to connect to a host IP/port, or **Settings** / **Controls & Guide**.
3. Visit **Master Chen's Market Plaza** on the East side of the spacious courtyard (`X = 8.4, Z = 1.4` beside `UpgradeBenchStation`, `QuestBoardStation`, and `TimeBellStation`) or forage stones across the **3 Starter Quarry outcrops** on the West edge (following glowing Hotspot crystals) — then unlock **Hpakant Riverbed** (West), **Highland Mountain Quarry** (North), and **Old Mine *Lao Keng* Vault** (East).
4. Process stones at the **5 Lapidary Stations** along the North Craft Arc (`BuffingWheelStation`, `WindowGrindingStation`, `CuttingWorkbench`, `CoreDrillingStation`, `CarvingLatheStation`) and showcase masterpieces on **`TrophyShowcaseStand`**.

| Input | Action |
| :--- | :--- |
| **`[W] [A] [S] [D]`** | Move |
| **`[Space]` / `[Shift]`** | Jump / Sprint |
| **`[E]` / `[Hold E]`** | Interact / Open Close-Up Shop Camera (Stall & Upgrade Bench) / Mount & Collect at Stations / **Hold `[E]`** to Grind, Drill, or Buff / Bid in VIP Auction / **Hand Off or Swap rock with another player** |
| **`[A]`/`[D]` / `[L-Click]` / `[Q]`** | Inside Close-Up Shop Focus: Switch Lot (`[A]`/`[D]`/Scroll), Rotate Boulder `360°` (`[L-Click]` drag), Haggle Price (`[H]`), Buy Boulder (`[B]`), Exit Focus (`[Q]`/`[R-Click]`/`[Esc]`) |
| **`[R]`** (or **`[Space]`** on Lathe) | Talk to Master Chen (`[R]`) / Strike Carving Lathe chisel pass (`[Space]`) / Switch Bangle vs Pendant recipe (`[R]`) / **Cycle Upgrade Catalogue or Refresh Quest Board Contract (`[R]`)** |
| **`[H]` / `[J]`** | **Haggle** with Master Chen in Close-Up Shop Focus (`[H]`) / Toggle **Quest & Co-op Order Tracker** (`[J]`) |
| **`[G]` / `[1–4]` / `[C]`** | Open Co-op Emote Bar (`[G]`) and trigger Wave, Point, Applaud, or Celebrate / **Open Collector's Jade Compendium (`[C]`)** |
| **`[M]`** | Mute / Unmute Vivox microphone (Open Mic default) |
| **`[V]`** | Hold to transmit in Push-to-Talk voice mode (when enabled in Settings or Inspector) |
| **`[B]`** | Quick Buy at Master Chen's stall / **Place Jump Bid at VIP Auction Pavilion** |
| **`[F]`** | Toggle Gemological Inspection Flashlight (shine on table boulders before buying) |
| **`[T]`** | Cycle optical spectrum (`Warm 3000K` -> `Cool 6500K` -> `UV 365nm`) |
| **`[Left Click]`** | Throw held rock (Throw & Smash: 3 jagged fragments, `-60%` value penalty) |
| **`[Q]` / `[Right Click]`** | Drop held rock gently / Eject or collect piece early from lapidary stations |
| **`[Esc]`** | Open Pause Menu (Resume, Save Game, Settings, Controls & Guide, Main Menu, Quit) |
| **`[F9]`** | Log HUD diagnostic snapshot & auto-recover static HUD canvas |
