---
name: seeking-for-jade-art-style
description: Visual art direction, 3D modeling, texturing, PBR/URP shading, and Blender-to-Unity rigging standard for SeekingForJade, anchored on Master Chen (Trader_Character) as the canonical quality benchmark. Use whenever creating, importing, texturing, lighting, or dressing 3D characters, props, workstations, buildings, or environment assets for SeekingForJade.
---

# SeekingForJade — Art Direction & 3D Asset Standard

## 1. Canonical Visual Benchmark: `Trader_Character` (Master Chen)
All new characters, workstations, props, and environment pieces MUST harmonize visually with **Master Chen** (`Assets/Models/Characters/Trader_Character/Trader_Character.fbx`), alongside our curated store packs (`LowPolyMedievalPropsLite`, `FantasyMedievalTown_LITE`, `SimpleNaturePack`, `BrokenVector/LowPolyRockPack`).

### Core Aesthetic Pillars ("Cozy Mountain Jade Bazaar")
- **Faceted Low-Poly Clarity**: Clean, bold silhouettes with deliberate bevels, chamfered trims, and flat-shaded / crisp-edged faces (`mesh_smooth_type='FACE'` or weighted hard normals). Never mix hyper-realistic noisy meshes with our faceted world.
- **Chunky, Readable Proportions**: Slightly stylized, sturdy shapes (thick table planks, prominent gold hat bands/cuffs/buckles, chunky boots, expressive geometric eyebrows/beard, oversized gemstone boulders) that read clearly from 3–10 meters away.
- **Calm, Tactile Surfaces**: Prefer solid color-swatch materials or soft, subtle stylized textures (hand-painted wood grain, plank seams, hammered brass, packed dirt) over busy photorealistic textures.
- **Warm-vs-Jade Color Contrast**: Earthy warm timber, terracotta/cedar roofs, brass lanterns, and sunlit valley grass frame the focal **emerald jade** & **antique gold** accents of the lapidary trade.

---

## 2. Canonical Color & URP PBR Palette

All materials MUST use **`Universal Render Pipeline/Lit`** (or custom URP shaders like `SeekingForJade/JadeInternalURP`).

> **CRITICAL PBR ALBEDO RULE**: Never author pure white (`#FFFFFF` / luminance > 0.85) or pure black (`#000000` / luminance < 0.03) diffuse albedos on environment or stone materials. Keeping diffuse luminance within **`0.04 – 0.82`** prevents URP linear lighting and close-range flashlight blowout.

| Material Role | Reference Asset | Base Color (sRGB Hex) | Smoothness | Metallic | Usage |
| :--- | :--- | :--- | :---: | :---: | :--- |
| **Merchant Emerald Cloth** | `Mat_green_cloth` | `#105912` (`#1A4A36` stall) | `0.25–0.28` | `0.00` | Trader coat, bazaar awning, jade cloth |
| **Antique Gold Trim** | `Mat_gold_cloth` | `#8B7607` / `#C9A438` | `0.55–0.65` | `0.35–0.75` | Hat bands, cuffs, buckles, scale brass, UI borders |
| **Dark Leather / Boots** | `Mat_brown_leather` | `#3C280A` | `0.18–0.25` | `0.00` | Boots, belts, straps, leather pouches |
| **Charcoal Cloth / Iron** | `Mat_black_cloth` | `#323232` | `0.16–0.22` | `0.00–0.15` | Pants, dark bindings, wrought-iron brackets |
| **Warm Skin** | `Mat_skin` | `#8C7C69` / `#D6A888` | `0.30–0.35` | `0.00` | Character faces & hands |
| **Hair / Beard** | `Mat_hair` | `#3C2604` | `0.25–0.30` | `0.00` | Hair, mustache, goatee |
| **Jade / Monocle Glass** | `Mat_glass` | `#91E7DF` | `0.85` | `0.00` | Loupes, monocle lens, glass vials |
| **Warm Workshop Timber** | `M_Stylized_Wood` | `#6B472E` (with plank texture) | `0.18–0.25` | `0.00` | Counters, workbench, shelter posts, crates |
| **Cedar / Terracotta Roof** | `M_Stylized_Roof` | `#854229` | `0.20` | `0.00` | Roof shingles, lean-to shelter |
| **Forged Steel / Saw** | `M_Stylized_Metal` | `#474D52` | `0.55–0.65` | `0.80` | Saw blade, clamp bed, iron fixtures |
| **Valley Meadow Grass** | `M_Stylized_Grass` | `#528A47` | `0.12–0.15` | `0.00` | Terrain grass |
| **Packed Bazaar Dirt** | `M_Stylized_DirtPath` | `#8C7052` | `0.10–0.12` | `0.00` | Paths, quarry mound |

---

## 3. Polygon Budgets & Modeling Rules (Blender `bpy` or Manual)

| Asset Category | Target Triangles | Shading / Normals | Texture Approach |
| :--- | :---: | :--- | :--- |
| **Hero NPC / Player** | `1,500 – 4,000` | Flat / crisp edges (`Auto Smooth` ~45°–60°) | Multi-material URP Lit swatches or color atlas |
| **Workstation / Stall** | `400 – 1,500` | Flat / beveled edges | Stylized tileable wood/metal textures + trim materials |
| **Small Props** | `100 – 500` | Flat-shaded low-poly | Palette atlas or solid URP Lit |
| **Interactive Boulders** | `200 – 600` (watertight!) | Flat-shaded unshared normals | Procedural crust + `JadeInternalURP` internal cap |

### Geometry Quality Checklist
- Every interactive rock or solid prop MUST be **watertight** (closed manifold, consistent outward normals).
- Add **structural framing** instead of bare cubes: beveled tabletops, corner posts, cross-braces, edge trims, coasters, rugs, and ground flagstones.
- Group materials logically per mesh part (e.g., `Mat_wood`, `Mat_gold_trim`, `Mat_cloth`) so lighting and roughness read cleanly across silhouettes.

---

## 4. Blender → Unity Export & Rigging Checklist

When authoring or exporting models from Blender (`S:\Steam\steamapps\common\Blender\blender.exe`) into `Assets/Models/<Category>/<AssetName>/`:

1. **Units & Transforms**:
   - Scene units: **Meters (`scale_length = 1.0`)**.
   - Apply all transforms (`Location`, `Rotation`, `Scale`) so exported root objects have `scale = (1, 1, 1)` and `rotation = (0, 0, 0)`.
   - Pivot placed cleanly at the **ground contact center** (`Z = 0` in Blender → `Y = 0` in Unity).
   - Character facing **`-Y` in Blender** so it imports facing **`+Z` forward in Unity** (export with `axis_forward='-Z'`, `axis_up='Y'`, `apply_unit_scale=True`, `apply_scale_options='FBX_SCALE_ALL'`, `add_leaf_bones=False`).
2. **Character Height & Proportions**:
   - Standard eye level in SeekingForJade: **`1.60m – 1.82m`** (player camera eye height is `1.60m`; counters are `0.90m` high). Account for tall hats/headgear separately from eye level!
3. **Humanoid Rigging Standard**:
   - Single root bone **`Hips`** (both `LeftUpperLeg` and `RightUpperLeg` parented to `Hips` with `use_connect=False`).
   - Standard Unity Humanoid bone names (`Hips`, `Spine`, `Chest`, `Neck`, `Head`, `Left/RightUpperArm`, `Left/RightLowerArm`, `Left/RightHand`, `Left/RightUpperLeg`, `Left/RightLowerLeg`, `Left/RightFoot`, fingers parented to respective `Hand`).
   - Import in Unity with `animationType = Human`, `avatarSetup = CreateFromThisModel`, `Animator.applyRootMotion = false` for stationary NPCs.
   - Verify `Avatar.isValid && Avatar.isHuman` and visually test with an active animation clip (skipping `tpose` sub-clips!).
4. **URP Materials**:
   - Extract embedded FBX materials into `<ModelFolder>/Materials/` as editable `.mat` assets on `Universal Render Pipeline/Lit`, converting Blender `Roughness` to Unity `Smoothness = 1 - Roughness`.

---

## 5. Lighting & UI Cohesion Rules
- **Lighting**: Use **ACES Tonemapping** and **clamped Bloom** (`threshold >= 1.1`, `clamp <= 4.0`). Keep close-range lights (lanterns, candles, flashlight) in physically calibrated URP intensity ranges (`1.5 – 10.0`), never raw values > 100.
- **Cozy Bazaar UI (uGUI + TextMeshPro)**:
  - High-contrast dark emerald-charcoal panels (`#16221D` @ ~90% alpha) with warm antique-gold borders (`#D4AF4C`) and warm parchment-cream text (`#FBF0D9`).
  - Always enable word wrapping, generous padding, and `CanvasScaler` (`Scale With Screen Size`, `1920x1080`, `match = 0.5`). Never overlap dialogue boxes with the center crosshair.
