# Physical look (32_0): Unity validation checklist

What changed (in the code, not yet run in Unity):
- `Compu_SimulationSensor_31_0.compute`: new kernel `CSLook` (the physical look of the main view). `CSMain` and the sensor kernels are unchanged, except that the DIP chip body and pins now use their own IDs (20 and 19) that `CSMain` draws as the housing (same look).
- `Main_SimulationSensor_31_0.cs`: new Inspector group **Physical Look (main view, 32_0)**. **Look Mode = Physical** switches the main view to `CSLook`. **Original** returns to the validated picture.

Rollback: `Assets/Backup_2026_11_19_11_12_41~` holds the exact files from before this change.

## Before you start
1. Press Ctrl+S in Unity after the scripts recompile. The new fields are saved with the scene.
2. Open the Console and clear it.

## Step 1: compile
- Pass: no errors in the Console for `Compu_SimulationSensor_31_0` or `Main_SimulationSensor_31_0`.
- Pass: the component's Look Mode shows **Physical** (default for the new field).
- Fail: a shader error names `CSLook`. Send the first error line.

## Step 2: Original is unchanged
- Set Look Mode = **Original**. Compare with the last screenshot from before this change.
- Pass: same colors and shadows. The DIP body and pins look like the black housing, as before.

## Step 3: physical look appears
- Set Look Mode = **Physical**. Let the picture converge (about 2 to 5 s with the default 64 samples per frame; depends on the GPU).
- Pass, in the main view:
  - the paper spot is lit red with soft edges, not flat;
  - the housing and the chip body show soft red highlights from the LED;
  - the pins look metallic (bright, with red highlights);
  - the lens shows a faint studio reflection and a slight yellow tint;
  - the background is dim studio blue-grey, not pure black;
  - the LED window glows red.
- Fail: black or white speckles that do not fade after about 200 frames; black squares; highlights clipped to flat white.

## Step 4: exposure
- Adjust **Exposure EV** (default +1.5). Each +1 doubles the brightness.
- Pass: the paper spot is mid to bright red, not white. The LED window is bright but still shows some color.

## Step 5: lighting is real, not painted on
- Set **Env Intensity** to 0. Only the LED lights the scene now.
- Pass: the housing walls and the chip body cast darker shadows on the paper, with a soft edge. Turning the environment back on fills the shadows slightly.

## Step 6: sensor unchanged
- Compare the sensor image and the Lens and Dip Fit status lines with the last run.
- Pass: the sensor values are the same as before. The sensor kernels were not edited.

## Step 7: cost
- Compare frame time with Look Mode = Original and = Physical.
- If Physical is too slow, reduce **Main View Bounces** from 3 to 2.

## Known open items (flagged, not changed)
- **LED beam:** the sim's LED beam is 100 degrees (cos^1.57). The PAW3212DB datasheet gives 30 degrees (2 theta_half, cos^20). Changing it changes the validated sensor image as well, so it needs your decision. See `paw3212db_look_validation.png`, panel A.
- **Material values** (Inspector: Look Materials) are estimates. Tune them after step 3.
- **The picture is RGB.** The LED is shown in its display color (red). The 850 nm physics stays in the sensor path.
