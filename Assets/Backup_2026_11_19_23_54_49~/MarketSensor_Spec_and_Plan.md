# Market sensor: PAW3220LU-TJDU in the PixArt PNSR-015 lens stack (approximation)

Updated 2026-11-18. Drawing: `Scenes/paw3220lu_market_stack_pnsr015.png` (to scale, two sections).

## 1. Where the numbers come from

The PNSR-015-**RB3** drawing is not public. Its sister setup is: the **PAW3204LU-TJDU** chip + **PNSR-015-RB1** lens. That datasheet (PixArt V1.0, Mar 2015) is public and has PixArt's to-scale assembly drawings (Fig. 4, 6, 7). It is the same family:

| Item | PAW3220LU-TJDU (ours) | PAW3204LU-TJDU (family) |
|---|---|---|
| Package height C / balls C1 / body C2 | 0.665 / 0.130 / 0.535 | 0.665 / 0.130 / 0.535 (identical) |
| Glass surface to wafer C3 | 0.405 | 0.405 (identical) |
| Balls | 8 (3 × 5), pitch 0.44 | 8 (3 × 5), pitch 0.44 (identical) |
| Body X × Y | 1.5366 × 1.8756 | 1.567 × 1.7518 (close) |
| Sensor array offset from body center | 0.328 | 0.148 |
| LED | LTE-C216-P-W | LTE-C216-P-W (identical) |
| Lens | PNSR-015-**RB3** | PNSR-015-**RB1** (same lens number, earlier revision) |

Assumption: the RB3 keeps the RB1 stack heights. It probably changes the pocket that holds the chip, because the PAW3220 body and array offset are different.

Tags: **[S]** datasheet value · **[D]** measured on PixArt's 3:1 vector drawing (±0.03 mm; from the 3-D figure ±0.2 mm) · **[C]** calculated · **[E]** estimate.

## 2. The stack: heights above the desk (mm)

| Height | What | Tag | Sim 30_0 today |
|---|---|---|---|
| 0.00 | desk | | 0.00 |
| 0.30 | base plate bottom (mouse feet 0.30) | D | (none) |
| **2.40** | **base plate top = lens reference plane** (Z, tolerance 2.3 to 2.5) | S | (none) |
| 2.53 | lens bottom apex | D | lens bottom 0.80 |
| 2.96 / 3.47 | lens flange bottom / top (flange 0.51 thick) | D | (none) |
| 3.81 | lens top apex | D | |
| **4.20** | **aperture stop Ø0.47** (bottom of the black cover) | D | pinhole Ø0.20 on the lens top |
| 4.83 | top of the aperture cone, Ø0.86 | D | |
| 4.75 | LED window, facing down (5.85 − 1.1) | S | LED window 1.0 |
| 5.185 | chip glass face (5.85 − 0.665) | S | 1.53 |
| **5.59** | **die = sensor plane** (+ glass 0.405) | S | 1.94 |
| **5.85** | **chip top = PCB bottom = lens body top** (Y1, 5.72 to 5.98) | S | 2.20 |
| 7.45 | PCB top (PCB 1.6) | S | (none) |
| 7.95 | tops of the lens posts | D | (none) |

Gaps in the style of `paw3220lu_stack_with_outer_cover.png` (our design → market):
- desk to lens: 0.80 → **2.53**
- lens: 0.226 → **1.28** thick
- lens top to stop: 0 → **0.39**
- pinhole floor: 0.20 → **0.635** (cone)
- air under the glass: 0.195 → **0.35**
- glass: 0.405 (same)
- above the wafer: 0.26 (same)
- PCB: "room 0.714" → **1.6**

## 3. Part sizes (mm). X = across the LED axis, Z = along it (+Z toward the LED)

| Part | Size | Tag |
|---|---|---|
| **Lens body** (one clear molded piece: lens, light guide, posts) | 7.45 (X) × 9.1 (Z) × 3.45 high, walls 1.0. Spans Z −2.3 to +6.8 from the sensing center (center about +2.2, toward the LED) | D |
| Lens posts (PCB holes) | Ø1.45 at (X ±2.7, Z −1.27); Ø1.45 at (X ±2.7, Z +5.73); Ø2.0 at (X ∓2.7, Z +5.73); ±0.065. Posts stick out 0.5 above the PCB | S / D |
| **Lens element** | center 1.28 thick; clear Ø2.12 (bottom face) and Ø2.42 (top face); edge sags 0.43 / 0.34; joined to a 0.51 flange plate that spans the 5.44 inside | D |
| **Cover** (black, separate part, under the PCB) | 5.44 (X) × about 7.6 (Z −1.8 to +5.8). Around the sensor from 5.75 down to 4.20 (1.55 thick); over the LED down to about 4.80 | D |
| Chip pocket in the cover | fits the package; air gap 0.35 below the glass, then the cone (0.635 long, Ø0.86 → Ø0.47) | D |
| Stop centering | on the chip body center, within 0.076 (RB1) | S |
| **Baffle pin** (cover) | about 0.4 wide at Z ≈ +1.7; bottom at 2.77. Blocks LED light from the lens side | D (3-D) |
| **Base plate** | 2.10 thick + 0.30 feet. Opening at the top about 5.43 (X) × 5.3 (Z −0.8 to +4.5), 45° chamfer to 9.67 at the bottom | D |
| PCB | 1.6 thick | S |
| **LED** LTE-C216-P-W | 3.2 × 1.6 × 1.1, on the PCB underside, window down. Center **3.2 ± 0.06** from the sensing center. 3.2 side across (X) | S |

## 4. Optics (calculated to fit the drawing and "Optical Lens 1:0.8")

The lens positions are from the drawing. Only the two face shapes were solved, so that the desk is sharp on the die at **M = 0.80** [S]. Material assumed **polycarbonate, n = 1.570 at 850 nm** [E].

| Value | Market | Sim 30_0 |
|---|---|---|
| Magnification | **0.80** | 1.00 |
| Focal length | **1.274** | ≈ 0.45 |
| Desk → front principal plane / rear principal plane → die (as felt in air) | 2.87 / 2.29 | 0.9 / 0.9 |
| Bottom face (toward the desk) | R +0.91, conic −2.75 | spherical |
| Top face (toward the chip) | R −1.76, conic −3.36 | spherical |
| Image side / desk side | F/2.7 (NA 0.18) / NA 0.15 | |
| **Field of view on the desk** | **0.995 × 0.995** (0.7956 / 0.8) | 0.796 |
| Desk distance per pixel (30 × 30) | 33.2 µm → about **766 cpi** native | 26.5 µm |
| Depth of field, blur ≤ 1 pixel | **±0.11** on the desk | |

Three checks:
- The depth of field (±0.11) matches PixArt's lens-to-desk tolerance Z = 2.4 ± 0.1.
- The ~766 cpi native matches the PAW3204LU default of 750 cpi. The PAW3220's 1800 cpi is then about 2.35× sub-pixel.
- The drawing's own curves, read as spheres, would focus at 8.2 mm, not 5.6. So the drawn curvature is schematic. The conics above keep the drawn edge sags.

With PMMA (n 1.483) the faces become R +0.79 / −1.42 (f 1.29). The positions don't change.

## 5. Light (estimate)

- The LED sits on the PCB (window 4.75 high, facing down) at Z +3.2.
- A light guide inside the lens body bends the light to the spot. Its shape is not published.
- The light can only leave the lens bottom (2.40) between the baffle pin (Z +1.9) and the far edge of the plate opening (Z +4.5). So it reaches the spot at **28° to 52°** above the desk.
- **Nominal: exit under the LED → 37°** [E].
- LED beam 100° (2θ½) [S]. Recommended optical power at the plate opening: 200 to 1000 µW [S, PAW3204LU].

## 6. Inspector values: what to type now (no code change)

| Field | Now | Market | What it fixes |
|---|---|---|---|
| Surface To Lens (a) | 0.9 | **2.727** | die at 5.59 and chip top at 5.85 (2a + 0.137 glass shift). Still 1:1 until code step 1 |
| Height Limit | 2.5 | **6.0** | the real chip top (5.85) passes |
| Mouse Height Limit | 3.0 | **8.0** | PCB top 7.45, posts 7.95 |
| Lens Diameter (= pinhole) | 0.20 | **0.47** | real stop size |
| Refractive Index | 1.5 | **1.57** | PC at 850 nm |
| Lens Edge Thickness | 0.05 | **0.51** | real flange |
| Housing Floor | 0.05 | **0.635** | real cone length |
| Housing Wall | 0.2 | **1.95** | cover outside 5.44 in X |
| Shield Bottom Height | 0.6 | **2.77** | baffle pin bottom |
| LED Window Height | 1.0 | **2.40** | light-guide exit |
| LED Angle | 15 | **20** now, **37** after code step 4 | the slider stops at 20; at 15 the LED lands 9 mm out, past the 17.5 mm mouse limit |
| Chip values, Sensor Offset | | keep | already PAW3220 Table 2. PixArt's RB1 layout puts the array on the side away from the LED; flip Z to −0.328 to match (low confidence) |

What these typed values can't fix yet:
- The current code puts the pinhole floor right on the lens top. So the stop sits at about 3.0, not 4.20, and the air under the glass is about 1.55, not 0.35.
- The magnification stays 1:1.

Code steps 1 and 2 fix both.

## 7. Code changes, in order

1. **General lens** replaces "1:1 from a". Inputs: bottom apex height (2.53), center thickness (1.28), radius + conic per face, Ø per face, index. The die height comes from the stack (5.85 − 0.665 + 0.405), not from 2a. Results: M, f, focus error at the die. Keep 30_0 as a preset.
2. **Separate the stop from the lens.** Stop Ø0.47 at 4.20, cone to Ø0.86 at 4.83 = cover bottom. Air gap of 0.39 to the lens. Holder = flange plate 2.96 to 3.47, not joined to the floor.
3. **Market parts.**
   - base plate (top 2.40, 2.10 thick, opening + 45° chamfer, opening offset toward the LED) and feet
   - PCB 5.85 to 7.45
   - clear lens-body walls (7.45 × 9.1)
   - cover (5.44 × 7.6)
   - baffle pin
4. **LED on the PCB** (window 4.75, Z +3.2), plus a light-guide exit source at the lens bottom aimed at the spot. LED angle range widened to 5 to 60.
5. **Check against the numbers above.**
   - field of view 0.995
   - 33.2 µm per pixel
   - sharp within ±0.11 of desk height
   - no clipping at the cone for the array corners
   - stray light with the baffle
   - Also: `spreadInPixels` must divide by the desk pixel (sensor pixel / M).

## 8. Assumptions still open

- RB3 = RB1 stack heights. RB3 is likely re-centered on the PAW3220 array: with the RB1's chip-centered stop, the PAW3220 array corners would clip at the cone.
- Lens material (PC assumed): changes the face shapes, not the positions.
- Light-guide shape and exit angle: estimated from the openings.
- 30 × 30 pixels (project value), consistent with 750 cpi at M = 0.8.
- The PAW3220 brief's "package size 5.2 × 3.0 × 1.88" still conflicts with its own Table 2. Table 2 is used.

## 9. Sources

- PAW3204LU-TJDU datasheet V1.0 (PixArt), Fig. 4, 6, 7, 22 and Sec. 4.2, 10: https://bit-trade-one.co.jp/forUser/paw3204spec.pdf
- PAW3220LU-TJDU product brief v1.0, Table 2 and Fig. 3 (filed as PNSR-015-RB3): https://www.alldatasheet.com/datasheet-pdf/pdf/897861/PIXART/PNSR-015-RB3.html
- PAW3220LU-TJDU datasheet R1.7: https://www.epsglobal.com/Media-Library/EPSGlobal/Products/files/pixart/PAW3220LU-TJDU.pdf?ext=.pdf
- PixArt PAW3220LU-TJDU product page: https://www.pixart.com/products-detail/19/PAW3220LU-TJDU
