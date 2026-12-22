# Art two: ships, wrecks and the Quay

Models for Chapters 2 to 4. Built by `Art/make_models.py`, placed by `Assets/Aetherdrift/Editor/ArtTwo.cs`.

## Changed since the last version

Copy everything again. All 74 existing `.bin` files changed (full and light together, so do not mix old and new), and 16 are new.

- `ArtTwo.cs`: the copies in `w_main` and `w_game` are this file plus one fix to the engine plume's position. That fix is now in here too, so this version can replace theirs. It adds:
  - `Gantry`, `Slips`, `WreckLiner`, `WreckBow` and `WreckEngine` in `Parts`, and the looks `WreckLiner` and `WreckHull`
  - `ArtTwo.PlaceInGap` and `ArtTwo.GapRadius`
- `ArtTwoPreview.cs`: new stages `QuayGantry` and `QuaySlips`.
- New generators: `yard.py` (Gantry, Slips) and `wrecks.py` (the three Outer Wrecks).
- Changed generators: `kit2.py`, `cinder.py`, `choir.py`, `kiln.py`, `quay.py`, `harbour.py`.
- Unchanged source: `refinery.py`, `modules.py`, `make_textures2.py`, `look.py`, the textures and the `make_models.py` patch. The Refinery and module models still changed, because `kit2.py` did.

If you have an older copy than those two, it also gets: `"-QuayEnd"` mirrored instead of upside down, meshes that keep their asset ids when rebuilt, and darker, rougher Choir cloth and hull.

## Copy into the project

All paths are relative to `w_art2/`. None of these exist in the project as it stood at the last check, so nothing there is overwritten.

- `Art/kit2.py`, `Art/cinder.py`, `Art/choir.py`, `Art/kiln.py`, `Art/refinery.py`, `Art/quay.py`, `Art/harbour.py`, `Art/modules.py`, `Art/yard.py`, `Art/wrecks.py`
- `Art/make_textures2.py`, `Art/look.py` (a Blender previewer, development only), `Art/ART_TWO.md`
- `Assets/Aetherdrift/Editor/ArtTwo.cs` and `.meta`
- `Assets/Aetherdrift/Editor/ArtTwoPreview.cs` and `.meta` (development only)
- `Assets/Aetherdrift/Textures/QuayNormal.png` and its `.meta`
- `Assets/Aetherdrift/Textures/QuayMask.png` and its `.meta`
- `Assets/Aetherdrift/Textures/RecordNormal.png` and its `.meta`
- `Assets/Aetherdrift/Textures/RecordMask.png` and its `.meta`
- `Assets/Aetherdrift/Textures/ClothNormal.png` and its `.meta`
- `Assets/Aetherdrift/Textures/ClothMask.png` and its `.meta`
- 90 files in `Art/Models/`: `ChoirReed.bin`, `ChoirReed_Lite.bin`, `ChoirReed_b.bin`, `ChoirReed_b_Lite.bin`, `ChoirRopes.bin`, `ChoirRopes_Lite.bin`, `ChoirTaper.bin`, `ChoirTaper_Lite.bin`, `ChoirTaper_b.bin`, `ChoirTaper_b_Lite.bin`, `ChoirVeil.bin`, `ChoirVeil_Lite.bin`, `ChoirVeil_b.bin`, `ChoirVeil_b_Lite.bin`, `CinderCrow.bin`, `CinderCrow_Lite.bin`, `CinderCrow_b.bin`, `CinderCrow_b_Lite.bin`, `CinderCrow_c.bin`, `CinderCrow_c_Lite.bin`, `CinderCrucible.bin`, `CinderCrucible_Lite.bin`, `CinderCrucible_b.bin`, `CinderCrucible_b_Lite.bin`, `CinderMaul.bin`, `CinderMaul_Lite.bin`, `CinderMaul_b.bin`, `CinderMaul_b_Lite.bin`, `CinderMaul_c.bin`, `CinderMaul_c_Lite.bin`, `Gantry.bin`, `Gantry_Lite.bin`, `Gantry_w.bin`, `Gantry_w_Lite.bin`, `Kiln.bin`, `Kiln_Lite.bin`, `Kiln_c.bin`, `Kiln_c_Lite.bin`, `LanternBroken.bin`, `LanternBroken_Lite.bin`, `LanternBroken_d.bin`, `LanternBroken_d_Lite.bin`, `LanternHeart.bin`, `LanternHeart_Lite.bin`, `ModuleApex.bin`, `ModuleApex_Lite.bin`, `ModuleBroker.bin`, `ModuleBroker_Lite.bin`, `ModuleGhost.bin`, `ModuleGhost_Lite.bin`, `ModuleGhost_b.bin`, `ModuleGhost_b_Lite.bin`, `ModuleJudas.bin`, `ModuleJudas_Lite.bin`, `OtherArk.bin`, `OtherArk_Lite.bin`, `QuayBerths.bin`, `QuayBerths_Lite.bin`, `QuayBerths_w.bin`, `QuayBerths_w_Lite.bin`, `QuayBroken.bin`, `QuayBroken_Lite.bin`, `QuayBroken_w.bin`, `QuayBroken_w_Lite.bin`, `QuayEnd.bin`, `QuayEnd_Lite.bin`, `QuayEnd_w.bin`, `QuayEnd_w_Lite.bin`, `QuayRecordHall.bin`, `QuayRecordHall_Lite.bin`, `QuayRecordHall_w.bin`, `QuayRecordHall_w_Lite.bin`, `Refinery.bin`, `Refinery_Lite.bin`, `Refinery_b.bin`, `Refinery_b_Lite.bin`, `Refinery_r.bin`, `Refinery_r_Lite.bin`, `Slips.bin`, `Slips_Lite.bin`, `Slips_w.bin`, `Slips_w_Lite.bin`, `WreckBow.bin`, `WreckBow_Lite.bin`, `WreckEngine.bin`, `WreckEngine_Lite.bin`, `WreckLiner.bin`, `WreckLiner_Lite.bin`, `WreckLiner_b.bin`, `WreckLiner_b_Lite.bin`

Do not copy anything from `Assets/Aetherdrift/Generated/` in the clone. `ArtTwo.Place` writes those meshes and materials itself, and `PlanetRing.mat` there differs by accident.

## Patch

`Art/make_models.py`, line 13. The new names are optional arguments; the default build is unchanged.

```diff
-    for name in [a for a in args if a not in ('lite', 'draft')] or ALL: getattr(__import__(name), name)()
+    for name in [a for a in args if a not in ('lite', 'draft', 'census')] or ALL: f, _, one = name.partition('.'); getattr(__import__(f), one or f)()          # cinder, or cinder.maul for one of a family
```

`ArtTools.cs` and `ProjectBuilder.cs` need no patch. The scene builder calls these:

- `ArtTwo.ImportTextures()` once, before anything is placed.
- `ArtTwo.Place(parent, "CinderMaul")` for any name in `ArtTwo.Parts`. It sets up LOD, light-mesh shadows and lamps. `lights: false` leaves a ship dark.
- `ArtTwo.PlaceStill(parent)`: eleven Choir hulls and their ropes.
- `ArtTwo.PlaceQuay(parent, startDegrees, "-QuayEnd", "QuayBerths", "QuayBroken", "QuayRecordHall", "QuayEnd")`: a minus closes the other end; an empty string leaves a gap.
- `ArtTwo.PlaceModule(vesperModel, "ModuleApex")`: parented to the Vesper's model at identity, no offset. The seat is z -0.40 to 1.70, deck y 0.86, x 0.
- Refinery: place `RefineryBody` once, then show `RefineryBanked` or `RefineryRunning`.
- Broken Lantern: `LanternBroken` + `LanternDeadHalf`, with `LanternHeart` at the origin, scale 0.34, yaw 150.

Rebuild: `make_models.py cinder choir kiln refinery quay harbour modules yard wrecks`, then again with `lite` first.

## Triangles (read from the shipped files)

| Asset | Full | Lite | Cap |
|---|---|---|---|
| CinderMaul | 126,140 | 59,663 | 120k  over by 5% |
| CinderCrow | 97,713 | 43,519 | 120k |
| CinderCrucible | 138,677 | 67,218 | 120k  over by 16% |
| ChoirTaper | 63,532 | 16,640 | 80k |
| ChoirVeil | 74,887 | 26,729 | 80k |
| ChoirReed | 88,988 | 27,424 | 80k  over by 11% |
| ChoirRopes | 42,328 | 12,932 | 150k |
| Kiln | 167,309 | 80,406 | 150k  over by 12% |
| Refinery banked (Body + Banked) | 81,453 | 29,362 | 150k |
| Refinery running (Body + Running) | 99,015 | 38,958 | 150k |
| QuayBerths | 128,200 | 19,498 | 200k |
| QuayBroken | 200,496 | 47,328 | 200k  over by 1% |
| QuayEnd | 126,299 | 25,677 | 200k |
| QuayRecordHall | 82,990 | 14,704 | 200k |
| **Gantry** (new) | 147,799 | 59,343 | 150k |
| **Slips** (new) | 149,636 | 65,788 | 150k |
| **WreckLiner** (new) | 80,626 | 27,916 | 150k |
| **WreckBow** (new) | 49,614 | 17,034 | 150k |
| **WreckEngine** (new) | 32,062 | 14,818 | 150k |
| Broken Lantern (LanternBroken + LanternDeadHalf) | 163,860 | 89,052 | 150k  over by 9% |
| LanternHeart | 31,872 | 8,856 | 150k |
| ModuleGhost, Phase Baffle Core | 53,412 | 16,404 | 150k |
| ModuleApex, Deterrence Array | 31,036 | 18,164 | 150k |
| ModuleBroker, Nebula Mesh Spire | 39,732 | 15,348 | 150k |
| ModuleJudas, Judas Relay | 22,870 | 12,408 | 150k |
| OtherArk | 152,389 | 96,181 | 150k  over by 2% |

## Placing notes

- Scale: 1 unit is about 12 m. The Quay is a ring of radius 48 about its own origin; segments are 10 degrees.
- The pipeline's shadow distance is 60. Keep the camera within about 40 units of the Quay's face, or raise the distance for that scene, or its shadows stop part way along the arc.
- Hard shadows drew stair-stepped edges on the Quay. Soft shadows still read as hard at this size; use them.
- `Gantry` and `Slips` each need **two** empty Quay slots side by side; one slot is only 8.4 units wide. Leave two empty strings and call the helper:

  ```csharp
  var quay = ArtTwo.PlaceQuay(parent, -25f, "-QuayEnd", "QuayBerths", "", "", "QuayBerths", "QuayEnd");
  ArtTwo.PlaceInGap(quay.transform, -25f, 2, "Gantry");   // same start angle; 2 = index of the first empty string
  ```

  It sets radius 47, height 0 and +z facing the harbour. At that radius neither place crosses into its neighbours.
- `Gantry` is 12 units wide; its feed arms reach 5.5 units out on +z, and the split tank is the one at +x. `Slips` is 13 wide, 15 with its drifting pieces; from -x to +x the hulls are keel and ribs, half plated, nearly done.
- Light both from the side. Lit from behind, the Gantry's front goes black.
- The Outer Wrecks are separate parts with no lamps, sockets or glow: `WreckLiner` is about 6 units long, `WreckBow` 5.5, `WreckEngine` 3.3. Scatter them at any angle; show `WreckLiner` from an open end.
- The previews use stand-in lights for each chapter. Check exposure again in the real scenes; pale stone and frost are the first to blow out.

## Checked

- Final Unity previews use the real pipeline at 4x MSAA, with the project's current steel shading. C# compiled with no errors.
- Saving as assets: every model was placed, saved, rebuilt and reopened. 110 meshes, no asset id moved, 245 renderers, none with a missing mesh or material.
- Full against light meshes, sampled over the surface: the worst is ModuleGhost, with 1.7% of the full mesh more than 0.15 units from the light one. Everything else is under 1%.
- `Gantry` and `Slips` in a two-slot gap: measured, and seen from the front and from above. No overlap.
- Shimmer, eight frames of a slow turn, share of lit pixels that flicker: Vesper 0.86% (baseline), WreckLiner 0.81%, ModuleBroker 1.01%, CinderMaul 1.09%, Slips 3.15%, Gantry 3.31%, Quay arc 3.42%, the Still 4.18%. The last four are bright shapes on black, so more of their lit pixels are edges. Do not add fine detail to them.
- `RimShip.shadergraph` in the project is the same file these were previewed with.

Not checked:

- A real iPhone. The phone sheet is the mobile quality level on this Mac, and frame time was not measured.
- The new places inside the chapter scenes. They were only seen under preview lights.
- Noise 0 and 1 were looked at on CinderMaul only.

## Contact sheets

- `w_art2_shots/sheet_1_cinder_kiln.png`
- `w_art2_shots/sheet_2_choir_refinery.png`
- `w_art2_shots/sheet_3_quay.png`
- `w_art2_shots/sheet_4_modules_lantern_ark.png`
- `w_art2_shots/sheet_5_phone.png`
- `w_art2_shots/sheet_6_gantry_slips.png`
- `w_art2_shots/sheet_7_outer_wrecks.png`

Full-size frames are in `w_art2_shots/final/`.

## Weakest first

1. Refinery running: the centre column is a plain turned shape, and the petals' inner faces are sparse.
2. ChoirReed: still over its cap, and the wraps are simple up close.
3. Gantry: the two whole tanks are the same tank twice. Close up, the inside of the split one is mostly dark.
4. The Still, the Quay arc, the Gantry and the Slips from far away: the most flicker of the set.
5. QuayBroken: some mid-sized rubble is still a little gem-like.
6. WreckLiner: end-on it is superb, but the closed side is a long run of similar frames.
7. Broken Lantern: strong whole; the snapped spoke ends are simple at close range.
8. Kiln: the cut end is the best thing here; the bow is plainer.
9. ModuleJudas and ModuleBroker: clean, with room for more small detail.
10. OtherArk, WreckEngine, CinderCrow, CinderMaul, CinderCrucible.
11. Slips, WreckBow, ModuleApex, ModuleGhost, QuayBerths, QuayRecordHall: strongest.
