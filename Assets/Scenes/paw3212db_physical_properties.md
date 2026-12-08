# PAW3212DB-TJDT market sensor: physical properties and build sheet (MarketDIP)

Object: the 8-pin iDIP optical sensor, its 1:1 lens, the board cut-out it sits in, and the base-plate seat the lens stands on. This is the object the simulation's **MarketDIP** preset models.

Units: mm. Heights are measured above the desk (tracking surface, z = 0).

Drawings (to scale, same numbers):
- `paw3212db_full_stack_sections.png`: sections across Z and across X, plan view, stack table.
- `paw3212db_iso_views.png`: 3D views (assembled, exploded, underside).
- Earlier sheets still valid: `paw3212db_chip_blueprint.png`, `paw3212db_lens_v3_assembly.png`, `paw3212db_datasheet_package_figures.png`, `paw3212db_datasheet_assembly_figures.png`.

## 0. Tags and sources

| Tag | Meaning |
|---|---|
| **S** | Printed in the datasheet. Main source: PAW3212DB-TJDT datasheet R1.2 (19 Nov 2014). Sister sources are named where used. |
| **D** | Measured on the datasheet's vector drawing (PyMuPDF `get_drawings`, about +-0.05 mm). |
| **C** | Calculated from S/D values (paraxial optics, fit arithmetic). |
| **E** | Estimate: a family part, or an assumption. Not printed for this chip. |

Sources used:
- **PAW3212DB-TJDT R1.2:** §2 pin table, Fig. 3 (2D assembly), Fig. 4 (lens reference plane), Fig. 6 (package outline), Fig. 7 (PCB cut-outs), §15 (LED angle, optical power), register notes (Frame_Avg: 324 pixels; CPI: 38 counts per step at x1 lens magnification, default 27 = 1026 CPI).
- **PAW3515DB V1.0** (sister, 8-pin): same 9.9 × 9.1 × 3.18 body, same LED angle 2θ½ 24/30/36°, optical power 3000 to 5500 µW (DC mode). Its pin span is 12.60 +-0.3.
- **PMW3389DM** (sister, LM19-LSI lens): lens magnification 1:1, lens outline Fig. 7, section Fig. 8, base-plate opening Fig. 9, assembly steps.
- **PMW3320DB-TYDU** (sister): die 2.74 above the lid face, Section A-A, Fig. 3.
- **ADNS-3080** (sister): 900 pixels, i.e. a 30 × 30 array. This is where the simulation's 30-pixel array comes from.

## 1. Stack, desk to top (mm)

| Height | What | Tag |
|---:|---|:---:|
| 0.00 | desk, tracking surface | |
| 0.30 | base-plate feet / plate bottom | E |
| **2.40** | **base-plate top = lens reference plane (lens seat)**. Datasheet: Z = 2.4 +-0.1 | **S** |
| 2.93 | lens flange top (2.40 + 0.53) | E |
| 3.685 | lens element bottom apex | C |
| 4.054 / 4.716 | element edge: web bottom / web top | C |
| 5.085 | lens element top apex (thickness 1.40) | C |
| 5.85 | board bottom (board 1.60 thick) | E |
| 5.98 | lens pocket floor (lid face - 0.05) | E |
| **6.03** | **lid face, aperture dia 0.80** (lid 1.42 high) | **S** |
| 7.40 | lens tower top (board top - 0.05) | E |
| **7.45** | **board top = chip seat** (Fig. 3: 7.45 +-0.14) | **S** |
| 8.77 | **die / sensor plane** = lid face + 2.74 | **D** |
| 9.63 | pin top (1.0 below the chip top) | S |
| **10.63** | **chip top** = seat + 3.18 (Fig. 3 prints 10.65 +-0.17) | **S** |
| 4.48 | pin tip (pin top - 5.15) | S |

Optics check (C): the element is biconvex, R = 2.137 on both faces, thickness 1.40, n = 1.58. Focal length f = 2.094. Principal planes H1 = 4.189 and H2 = 4.581. Desk distance s = 4.189 and die distance s' = 4.189, so |M| = 1.00 and the desk is sharp on the die. Thin-lens check: 1/s + 1/s' = 0.47749 against 1/f = 0.47755 (script output).

## 2. Chip: PAW3212DB-TJDT, iDIP-8

| Property | Value | Tag | Note |
|---|---|:---:|---|
| Body (X × Z × height) | 9.9 × 9.1 × 3.18 | S | Fig. 6 |
| Body bottom | on the board top, 7.45 | S | |
| Optical axis | 4.45 from the -X end; body centre +0.50 in X; centred in Z | S | |
| Lid (boss) height | 1.42 | S | Fig. 6 |
| Lid base diameter | 5.57 at the body | D | Fig. 6 also prints Ø5.0. The sim uses 5.57: it is the wider reading, so the lens-pocket check is the strict one. |
| Lid chamfer | 0.51 at 45°, from base to face | D | |
| Lid flat-face diameter | 4.55 | S | printed in Fig. 6 (an earlier note tagged it D; it is printed) |
| Aperture | dia 0.80 through the lid face | S | |
| Aperture plate thickness | 0.15 | E | |
| Die / sensor plane | 8.77 (lid face + 2.74) | D | PMW3320 Section A-A, sister package |
| Array | **18 × 18 = 324 pixels** | S | Frame_Avg register text |
| Pixel pitch on the desk (1:1) | 26.5 µm | E | family value, used by the sim. Alternative 24.8 µm (if the default 1026 CPI means one count per pixel). |
| Array size on the desk | 18 × 26.5 µm = **0.477 mm** (0.446 mm at 24.8 µm) | C/E | |
| Pins | 8 pins, 0.46 wide × 0.25 thick | S | |
| Pin pitch / row stagger | 2.0 / 1.0 | S | Fig. 6 (1.01 printed) |
| Pin top / length | 1.0 below the chip top (9.63) / 5.15 long (tip 4.48) | S | |
| Pin tip span | 12.60 +-0.2 outside | S | leg centre line at +-6.175 (C: 6.30 minus half the 0.25 thickness) |
| Package tolerance | +-0.10 mm, max flash 0.2, angle +-3° | S | notes, Fig. 6 |
| Chip-top tolerance | 10.65 +-0.17 | S | Fig. 3 |

**Pin map (§2):** 1 NCS, 2 MOTION, 3 SDIO, 4 SCLK, 5 LED, 6 VSS, 7 VDD, 8 VDDA.

**Pin positions (X from the optical axis, Z of the leg centre):**
- Pins 1–4 at X = -2, 0, +2, +4, on the -Z row (Z = -6.175).
- Pins 5–8 at X = +3, +1, -1, -3, on the +Z row (Z = +6.175). Pin 5 is the one at X = +3, pin 8 at X = -3.
- Layout from Fig. 6 (S pitch, stagger; D positions). Confirm the orientation against PixArt Fig. 2 if the sensor is rotated in the mouse.

## 3. Board (PCB) with the cut-out

| Property | Value | Tag |
|---|---|:---:|
| Board top | 7.45 | S |
| Board thickness | 1.60 | E |
| Board bottom | 5.85 | E |
| Cut-out along X | -11.05 to +16.95 (28.00 long), optical centre at 0 | S (Fig. 7) |
| Cut-out across Z | +-4.242 (8.484 wide) | S (Fig. 7) |
| Pin holes | dia 0.711, centre line Z = +-6.172, at the pin X positions | S (Fig. 7) |
| Board outline | not published | — |

The lens tower (8.0 × 8.0) passes through the 8.48 cut-out with 0.24 mm clearance on each side across Z (C).

## 4. Lens (no published PAW3212DB lens drawing; LM19-LSI family numbers)

| Property | Value | Tag | Note |
|---|---|:---:|---|
| Magnification | 1:1 | S | "x1 lens magnification" (PAW3212DB, CPI notes); PMW3389 lists 1:1 |
| Material | polycarbonate (PC), index 1.58 | E | family value |
| Element | biconvex, both faces spherical, R = 2.137 | C | solved for 1:1 with the die at 8.77 |
| Element thickness | 1.40 | C | |
| Element bottom apex | 3.685 | C | = die/2 - thickness/2 (the code sets this automatically) |
| Element clear dia | 2.40 | E | |
| Web (element edge ring) | 4.054 to 4.716 | C | |
| Flange | 18.0 × 14.0 × 0.53, sits on the seat (2.40 to 2.93) | E | LM19 family outline |
| Tower | 8.0 × 8.0, top 7.40 | E | goes through the 8.48 cut-out |
| Pocket | dia 5.70, floor 5.98 | E | clears the lid base (5.57) by 0.065 mm a side; the floor is 0.05 below the lid face |
| Bore | dia 3.0 | E | |
| Guide posts | not published for PAW3212DB | — | PMW3389 says the chip self-aligns to the lens by guide posts. The sim has none. |

## 5. Base plate and light path

| Property | Value | Tag | Note |
|---|---|:---:|---|
| Base-plate top (seat) | 2.40 | S | Fig. 4 |
| Base-plate thickness | 2.10 | E | family (PAW3220 spec); 0.30 feet below |
| Opening at the top | 5.43 × 5.30 | E | family; the bottom is 45° chamfered out to about 9.6 |
| LED viewing angle 2θ½ | 30 typical (24 to 36) | S | §15 (PAW3515DB gives the same) |
| LED optical power | 1600 µW minimum, through the base-plate opening, continuous mode | S | §15; no maximum printed |
| LED part, wavelength, position | not published (red LED) | E | the sim's LED is a stand-in |

## 6. Materials and finish (E unless marked)

- Chip body: black moulded plastic.
- Lid: black, matte.
- Pins: tin-plated copper.
- Board: green FR-4, 1.60 thick.
- Lens: clear PC, n = 1.58 at the LED wavelength; transmission not published.
- Base plate: plastic, grey in the drawings.
- Desk: the tracking surface, sim surface profile.

## 7. Build sequence (PMW3389 family, steps 4 to 7)

1. Place the lens on the base plate. Keep the optical surfaces clean.
2. Remove the protective tape from the chip apertures just before assembly.
3. Insert the PCB assembly over the lens. In the model, the lens tower goes through the board cut-out. PMW3389 says the chip self-aligns to the lens.
4. Optionally heat-stake the lens to the chip (PMW3389 step 7).
5. Keep the chip facing down through the whole assembly.

Mouse feet go around the base-plate opening to hold the surface in the field of view (PMW3389 step 9).

## 8. Simulation (MarketDIP) against the real object

Values: "scene" = saved in `SampleScene.unity` (last saved 04:39). Unsaved Inspector edits are not on disk.

| Item | Real (tag) | Unity field | Code default | Scene | Status |
|---|---|---|---|---|---|
| Body X × Z × height | 9.9 × 9.1 × 3.18 (S) | dipBodySizeMM, dipBodyHeightMM | 9.9 × 9.1, 3.18 | 9.9 × 9.1, 3.18 | match |
| Body bottom | 7.45 (S) | dipBodyBottomMM | 7.45 | 7.45 | match |
| Body offset | optical axis 4.45 from the -X end, +0.50 in X (S) | dipBodyOffsetMM | (0.50, 0) | (0.50, 0) | match |
| Lid base dia | 5.57 (D) | dipLidDiameterMM | 5.57 | **5.0** | scene stale: run Apply |
| Lid face dia | 4.55 (S) | dipBossFaceDiameterMM | 4.55 | not saved (default) | match |
| Lid height | 1.42 (S) | dipLidHeightMM | 1.42 | **1.4** | scene stale |
| Aperture dia | 0.80 (S) | dipApertureDiameterMM | 0.80 | 0.8 | match |
| Aperture plate | 0.15 (E) | dipAperturePlateMM | 0.15 | 0.15 | match (E) |
| Die / sensor plane | 8.77 (D) | dipDieHeightMM | 8.77 | **8.79** | scene stale |
| Element bottom apex | 3.685 (C) | dipLensBottomApexMM (set by the code) | 3.685 | 3.695 | scene stale; the code sets it from the die height |
| Element thickness | 1.40 (C) | dipLensThicknessMM | 1.40 | 1.4 | match |
| Element radii | 2.137, both faces (C) | dipLensBottomRadiusMM, dipLensTopRadiusMM | 2.137, 2.137 | **2.1431, 2.1431** | scene stale |
| Element clear dia | 2.40 (E) | dipLensDiameterMM | 2.4 | 2.4 | match (E) |
| Index | 1.58 (E) | dipLensIndex | 1.58 | 1.58 | match (E) |
| Flange 18 × 14 × 0.53 | (E) | dipLensFlangeSizeMM, dipLensFlangeThicknessMM | 18 × 14, 0.53 | default (not saved) | match (E) |
| Seat / reference plane | 2.40 (S) | lensRefPlaneMM | 2.40 | 2.4 | match |
| Tower 8 × 8, top 7.40 | (E) | dipLensTowerSizeMM, dipLensTopGapMM | 8 × 8, 0.05 | default | match (E) |
| Pocket dia 5.70, floor 5.98 | (E) | dipLensPocketDiameterMM, dipLensPocketGapMM | 5.70, 0.05 | default | match (E) |
| Bore dia 3.0 | (E) | dipLensBoreDiameterMM | 3.0 | default | match (E) |
| Cut-out width (Z) | 8.484 (S) | dipBoardCutoutWidthMM | 8.48 | default 8.48 | match |
| Cut-out length (X) | 28.00 (S) | not a field | — | — | **not modelled** |
| Board top | 7.45 (S) | dipBodyBottomMM | 7.45 | 7.45 | match |
| Board thickness / bottom | 1.60 / 5.85 (E) | pcbThicknessMM, pcbBottomMM | 1.6 / 5.85 | 1.6 / 5.85 | match (E) |
| Pin size | 0.46 × 0.25 (S) | shader: half width 0.023, half thickness 0.0125 scene units | 0.46 × 0.25 | (code) | match |
| Pin leg centre (Z) | **±6.175** (C) | Main, pins array (lines 1301 to 1302) | **±6.30** | (code) | **differs: 0.125 mm too far out** |
| Pin top / tip | 9.63 / 4.48 (S) | _DipPinY from body and pin constants | 9.63 / 4.48 | (code) | match |
| Pin X positions | -2, 0, 2, 4 (-Z row); 3, 1, -1, -3 (+Z row) (S/D) | Main, pins array | same | (code) | match |
| Array | **18 × 18 = 324 px** (S) | pixelSizeMM = sensorSize / 30 (Main lines 758, 948) | **30** | 30 (fixed in code) | **differs: change to 18** |
| Desk pixel | 26.5 µm (E) | sensorSize → desktopPixelUm | 0.7956 → 26.52 | 0.7956 → 26.52 | match (E) |
| Field of view | 0.477 mm (C/E) | sensorSize | 0.796 | 0.796 | **differs** (follows the array) |
| Magnification | 1:1 (S) | magnificationResult (solved) | 1.0 | 1.0 | match |
| Focus | sharp at 2.40 ±0.1 (S) | lens solve | OK | OK | match |
| LED beam 2θ½ | 30° typical (S) | no field (ledAngleDeg is the aim tilt) | 15 | 15 | not comparable |
| LED position | not published (E) | ledWindowHeightMM, ledWindowRadiusMM | 1.0, 0.5 | 1.0, 0.5 | unknown |
| LED optical power | ≥1600 µW at the base-plate opening (S) | not modelled | — | — | **missing** |
| Base plate | top 2.40 (S); thickness 2.10, opening 5.43 × 5.30 (E) | not modelled in MarketDIP | — | — | **missing** |

Notes:
- The lens is placed from the die height (Main lines 898 to 900: apex = die/2 - thickness/2). "Surface To Lens" (0.9 in the scene) does not set the DIP lens position.
- Where the scene's serialized values differ from the code defaults, Unity keeps the scene values until someone runs the component's **Apply Datasheet DIP Values** menu item and saves the scene.
- The scene still holds `dipLidWallMM` (0.5) and `dipLensBodySizeMM` (8.48). Neither field is used in the current code.

## 9. Changes that would make the Unity object match (not made yet)

1. Run **Apply Datasheet DIP Values (PAW3212DB stack)** on the MarketDIP component and save the scene. This clears the stale lid, die, and radius values in the table above.
2. Pin leg centre: change ±6.30 to ±6.175 in the pins array (Main lines 1301 to 1302). The tip span stays 12.60 outside.
3. Array: 30 → 18 pixels. Change `pixelSizeMM = sensorSize / 30` (Main lines 758 and 948) to `/ 18`, and set sensorSize = 18 × pixel pitch (0.477 mm at 26.52 µm). The shader's sample grid also needs checking for the 30-pixel assumption; I have not checked it.
4. Base plate (optional, E): add the 2.10 plate with the 5.43 × 5.30 opening and the 0.30 feet.
5. LED (needs a decision): the datasheet gives a 30° beam and 1600 µW minimum, but no placement. Pick a placement as an estimate and tag it E.

## 10. Open items (no published data)

- **Pixel pitch:** 26.5 µm (family, used) or 24.8 µm (from the default 1026 CPI). This moves the field of view between 0.477 and 0.446 mm.
- **PAW3212DB lens shape:** only the LM19-LSI family numbers are used. The real drawing is under NDA.
- **Guide posts and heat-staking:** the family lens has posts that go into the board. Their positions for this chip are unknown.
- **Die size and offset:** assumed centred on the optical axis. The die is not dimensioned in the datasheet.
- **Spring 13.88 ±0.2** (Fig. 3): not part of the sensor. Not modelled.
- **Colours and finish:** estimates, for the 3D view only.
