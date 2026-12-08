using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class Main_SimulationSensor_31_0 : MonoBehaviour
{
    public enum MouseMotion { Static, Linear, Circular }

    [Header("Dependencies")]
    [SerializeField] private ComputeShader hybridShader;

    // 16_0: the LED is placed from its angle and height, on the +Z side, aimed at the paper spot under the lens.
    // It moves with the mouse. Light model: point light at the window center, beam pattern cos^m, shadow rays.
    [Header("LED (Lite-On LTE-C216-P-W, datasheet pages 2 and 4)")]
    [Tooltip("Angle between the paper and the line from the LED window to the paper spot under the lens. HP mouse patents (US20050231483, US7808485): 5 to 20 degrees.")]
    [SerializeField, Range(5.0f, 20.0f)] private float ledAngleDeg = 15.0f;
    [Tooltip("Height of the LED window center above the paper. ESTIMATE.")]
    [SerializeField, Min(0.05f)] private float ledWindowHeightMM = 1.0f;
    [Tooltip("Viewing angle 2 x theta-half (datasheet page 4): 100 degrees. The light is at half strength 50 degrees away from the aim.")]
    [SerializeField, Range(10.0f, 170.0f)] private float ledBeamAngleDeg = 100.0f;
    [Tooltip("Body length x width x height (datasheet page 2). The length lies sideways (along X). The height runs along the aim, with the window on the front face.")]
    [SerializeField] private Vector3 ledBodySizeMM = new Vector3(3.20f, 1.60f, 1.10f);
    [Tooltip("LED base (its own small board), at the back of the body (datasheet page 2). The clear top is the rest of the height.")]
    [SerializeField, Min(0.0f)] private float ledBaseMM = 0.60f;
    [Tooltip("Radius of the round window in the clear top (datasheet page 2: R0.50).")]
    [SerializeField, Min(0.01f)] private float ledWindowRadiusMM = 0.50f;
    [Tooltip("Glow of the LED window in the main view only. Does not change the sensor image.")]
    [SerializeField] private float lightIntensity = 150000.0f;

    [Header("Light Shield (mm)")]
    [Tooltip("The housing walls reach down to this height above the paper. It must be above the useful light and below the direct LED-to-lens light (see LED Results). Chosen value.")]
    [SerializeField, Min(0.0f)] private float shieldBottomHeightMM = 0.6f;

    [Header("Mouse Size Limit (mm)")]
    [Tooltip("Whole mouse, width (X) x depth (Z), centered on the sensor axis. Set by the project.")]
    [SerializeField] private Vector2 mouseSizeLimitMM = new Vector2(17.5f, 17.5f);
    [Tooltip("Whole mouse height above the paper. Set by the project.")]
    [SerializeField, Min(0.1f)] private float mouseHeightLimitMM = 3.0f;

    // 31_0 (stage 1): which optics to build. OurDesign30 = the 30_0 design (1:1 lens from one value a).
    // Market = PAW3220LU-TJDU in the PixArt PNSR-015 lens stack (see MarketSensor_Spec_and_Plan.md): every height comes
    // from the real stack, the lens has two conic faces, magnification 0.8.
    public enum Preset { OurDesign30 = 0, Market = 1, MarketDIP = 2 }
    [Header("Preset (31_0)")]
    [Tooltip("OurDesign30: the 30_0 design (1:1, everything from Surface To Lens a). Market: PAW3220LU-TJDU (8-ball chip under the board, " +
             "PNSR-015 lens, M 0.8). MarketDIP: PAW3212DB-TJDT (8-pin iDIP on top of the board, 1:1 lens).")]
    [SerializeField] private Preset preset = Preset.MarketDIP;

    // 31_0: PAW3212DB-TJDT datasheet R1.2 (Fig. 3, 4, 6, 7). Heights above the surface.
    [Header("Housing Box - direct size (31_0, mm)")]
    [Tooltip("ON: the black housing box is exactly the size below (outside X, outside Z, height from its floor up). " +
             "OFF: the size is calculated from the chip as before.")]
    [SerializeField] private bool useDirectHousingSize = true;
    [Tooltip("Outside length (X) and width (Z) of the black box.")]
    [SerializeField] private Vector2 housingBoxSizeMM = new Vector2(9.9f, 9.1f);
    [Tooltip("Height of the black box, from its floor (the plate with the hole) up.")]
    [SerializeField, Min(0.01f)] private float housingBoxHeightMM = 3.18f;

    [Header("Market DIP Chip (31_0, PAW3212DB-TJDT, mm)")]
    [Tooltip("Black body: X along the pin rows 9.9, Z across the rows 9.1 (Fig. 6).")]
    [SerializeField] private Vector2 dipBodySizeMM = new Vector2(9.9f, 9.1f);
    [Tooltip("Body height 3.18 (Fig. 6).")]
    [SerializeField, Min(0.1f)] private float dipBodyHeightMM = 3.18f;
    [Tooltip("Body bottom = board top: 7.45 ± 0.14 (Fig. 3). Body top = 10.63 (datasheet 10.65 ± 0.17).")]
    [SerializeField, Min(0.5f)] private float dipBodyBottomMM = 7.45f;
    [Tooltip("Body center minus optical axis, X and Z. The axis is 4.45 from one end of the 9.9 body: +0.50 in X (Fig. 6).")]
    [SerializeField] private Vector2 dipBodyOffsetMM = new Vector2(0.50f, 0.0f);
    [Tooltip("Boss (round lid under the body) diameter where it meets the body: 5.57, measured on the vector drawings of " +
             "PAW3212DB Fig. 6 and PAW3515DB Fig. 9. Both also print 'Ø5.0'; the larger drawn size is used so the lens pocket " +
             "always clears the boss.")]
    [SerializeField, Min(0.5f)] private float dipLidDiameterMM = 5.57f;
    [Tooltip("Boss height below the body: 1.42, printed on PAW3212DB Fig. 6 (front view, '1.42 / 0.056'). " +
             "Boss face = 7.45 - 1.42 = 6.03. (PMW3320DB gives 1.40.)")]
    [SerializeField, Min(0.05f)] private float dipLidHeightMM = 1.42f;
    [Tooltip("Diameter of the boss's flat face: 4.55 (measured, Fig. 6 side and bottom views). From the face up to the 5.57 " +
             "base the boss has a 45° chamfer (0.51).")]
    [SerializeField, Min(0.05f)] private float dipBossFaceDiameterMM = 4.55f;
    [Tooltip("Cavity inside the boss, above the aperture plate, open up to the body: Ø3.0. ESTIMATE: wide enough for the " +
             "light cone from the aperture to the die corners (needs about Ø1.8 at the body).")]
    [SerializeField, Min(0.05f)] private float dipBossCavityDiameterMM = 3.0f;
    [Tooltip("Aperture hole in the boss face: Ø0.80 (Fig. 6; PAW3515DB prints Ø0.76).")]
    [SerializeField, Min(0.01f)] private float dipApertureDiameterMM = 0.80f;
    [Tooltip("Thickness of the plate around the aperture. ESTIMATE.")]
    [SerializeField, Min(0.005f)] private float dipAperturePlateMM = 0.15f;
    [Tooltip("Sensor plane (die) height: 8.77 = boss face (6.03) + 2.74. PMW3320DB Fig. 3 Section A-A prints 2.74 " +
             "(reference) from the boss face up to the die face. The die sits inside the black body, 1.32 above the board top.")]
    [SerializeField, Min(0.5f)] private float dipDieHeightMM = 8.77f;
    [Tooltip("Draw the 8 pins (0.46 × 0.25, pitch 2.0, rows staggered 1.0, tips at Z ±6.30 = 12.60 span). Drawing only.")]
    [SerializeField] private bool showDipPins = true;

    [Header("Market DIP Lens (31_0, blueprint v3: element 1:1, body fitted to the boss)")]
    [Tooltip("ON: the element is placed for 1:1 by itself: its center goes halfway between the surface and the die, so " +
             "Bottom Apex = die / 2 - thickness / 2 (3.685 for the default stack). OFF: Dip Lens Bottom Apex is used as typed.")]
    [SerializeField] private bool dipLensAutoPlace = true;
    [Tooltip("Bottom apex height of the imaging element: 3.685 (center 4.385 = half of the die height 8.77). Written by " +
             "Auto Place when it is on. The lens body flange sits on the seat at 2.40 (Z, all PixArt datasheets).")]
    [SerializeField, Min(0.05f)] private float dipLensBottomApexMM = 3.685f;
    [Tooltip("Lens thickness on the axis: 1.40. PAW3212DB Fig. 4 shows a thick element right under the package lid " +
             "(about 0.58 x Z there). ESTIMATE.")]
    [SerializeField, Min(0.05f)] private float dipLensThicknessMM = 1.4f;
    [Tooltip("Clear diameter of both faces: 2.4. ESTIMATE (fits under the Ø5.0 lid, passes the Ø0.80 aperture cone).")]
    [SerializeField, Min(0.05f)] private float dipLensDiameterMM = 2.4f;
    [Tooltip("Index of the lens at the red LED (about 630 nm): polycarbonate 1.58. PMW3320DB datasheet: lens material is " +
             "polycarbonate or polystyrene HH30.")]
    [SerializeField, Range(1.3f, 2.0f)] private float dipLensIndex = 1.58f;
    [Tooltip("Lens body flange footprint, X × Z: 18.0 × 14.0. ESTIMATE following the PixArt LM19-LSI lens " +
             "(PMW3389DM Fig. 7). The flange bottom sits on the seat (Lens Ref Plane, 2.40).")]
    [SerializeField] private Vector2 dipLensFlangeSizeMM = new Vector2(18.0f, 14.0f);
    [Tooltip("Flange thickness: 0.53 (LM19-LSI, PMW3389DM Fig. 7). Flange top = 2.40 + 0.53 = 2.93.")]
    [SerializeField, Min(0.05f)] private float dipLensFlangeThicknessMM = 0.53f;
    [Tooltip("Tower footprint, X × Z: 8.0 × 8.0. ESTIMATE. It rises through the board cut-out (8.48 across, Fig. 7).")]
    [SerializeField] private Vector2 dipLensTowerSizeMM = new Vector2(8.0f, 8.0f);
    [Tooltip("Gap between the tower top and the chip body: 0.05. Tower top = 7.45 - 0.05 = 7.40.")]
    [SerializeField, Min(0.0f)] private float dipLensTopGapMM = 0.05f;
    [Tooltip("Pocket in the tower top that takes the boss: Ø5.70 (clears the Ø5.57 boss base by 0.065 per side).")]
    [SerializeField, Min(0.1f)] private float dipLensPocketDiameterMM = 5.70f;
    [Tooltip("Gap between the boss face and the pocket floor: 0.05. Pocket floor = 6.03 - 0.05 = 5.98.")]
    [SerializeField, Min(0.0f)] private float dipLensPocketGapMM = 0.05f;
    [Tooltip("Air bore on the axis, from the seat up to the pocket floor: Ø3.0. ESTIMATE. The element hangs in it on a web.")]
    [SerializeField, Min(0.05f)] private float dipLensBoreDiameterMM = 3.0f;
    [Tooltip("Board cut-out width across the chip (Z) that the tower passes: 8.48 (PAW3212DB Fig. 7). For the fit check.")]
    [SerializeField, Min(0.1f)] private float dipBoardCutoutWidthMM = 8.48f;
    [Tooltip("Solved every change for 1:1 (calculated - edits are replaced). 2.137 for the default stack.")]
    [SerializeField] private float dipLensBottomRadiusMM = 2.137f;
    [SerializeField] private float dipLensTopRadiusMM = 2.137f;

    // 31_0: chip + lens fit, recomputed on every change. Every clearance must be >= 0; the status names the first clash.
    [Header("Market DIP Fit Results (31_0, calculated - edits are ignored)")]
    [SerializeField] private string dipFitStatus;
    [SerializeField] private float fitBossToPocketWallMM;       // per side
    [SerializeField] private float fitBossFaceToPocketFloorMM;
    [SerializeField] private float fitPocketWallThicknessMM;    // tower wall around the pocket
    [SerializeField] private float fitTowerTopToBodyMM;
    [SerializeField] private float fitTowerToCutoutMM;          // per side, across Z
    [SerializeField] private float fitElementToPocketFloorMM;
    [SerializeField] private float fitWebWidthMM;               // bore radius - element radius
    [SerializeField] private float fitPinTipsAboveFlangeMM;
    [SerializeField] private float lensBodyHeightMM;            // seat to tower top

    // 31_0: one click sets every DIP chip + lens value to the datasheet-based numbers. Unity keeps the values already saved
    // in the scene, so new defaults in code do not reach an existing component on their own.
    [ContextMenu("Apply Datasheet DIP Values (PAW3212DB stack)")]
    private void ApplyDatasheetDipValues()
    {
        preset = Preset.MarketDIP;
        useDirectHousingSize = true;
        housingBoxSizeMM = new Vector2(9.9f, 9.1f);
        housingBoxHeightMM = 3.18f;
        dipBodySizeMM = new Vector2(9.9f, 9.1f);
        dipBodyHeightMM = 3.18f;
        dipBodyBottomMM = 7.45f;
        dipBodyOffsetMM = new Vector2(0.50f, 0.0f);
        dipLidDiameterMM = 5.57f;           // boss, blueprint v3
        dipLidHeightMM = 1.42f;
        dipBossFaceDiameterMM = 4.55f;
        dipBossCavityDiameterMM = 3.0f;
        dipApertureDiameterMM = 0.80f;
        dipAperturePlateMM = 0.15f;
        dipDieHeightMM = 8.77f;
        dipLensAutoPlace = true;            // lens element, 1:1
        dipLensBottomApexMM = 3.685f;
        dipLensThicknessMM = 1.40f;
        dipLensDiameterMM = 2.4f;
        dipLensIndex = 1.58f;
        dipLensBottomRadiusMM = 2.137f;
        dipLensTopRadiusMM = 2.137f;
        dipLensFlangeSizeMM = new Vector2(18.0f, 14.0f);   // lens body v3
        dipLensFlangeThicknessMM = 0.53f;
        dipLensTowerSizeMM = new Vector2(8.0f, 8.0f);
        dipLensTopGapMM = 0.05f;
        dipLensPocketDiameterMM = 5.70f;
        dipLensPocketGapMM = 0.05f;
        dipLensBoreDiameterMM = 3.0f;
        dipBoardCutoutWidthMM = 8.48f;
        lensRefPlaneMM = 2.40f;
        OnValidate();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    [Header("Market Stack (31_0, mm above the surface)")]
    [Tooltip("PCB bottom = chip top = lens body top. PAW3204LU-TJDU datasheet Y1: 5.72 / 5.85 / 5.98.")]
    [SerializeField, Min(0.5f)] private float pcbBottomMM = 5.85f;
    [Tooltip("PCB thickness (datasheet Y2, recommended 1.6). Drawn in stage 4.")]
    [SerializeField, Min(0.1f)] private float pcbThicknessMM = 1.6f;
    [Tooltip("Lens reference plane = base-plate top (datasheet Z: 2.3 / 2.4 / 2.5). Drawn in stage 4.")]
    [SerializeField, Min(0.0f)] private float lensRefPlaneMM = 2.40f;

    [Header("Market Lens (31_0, PNSR-015 approximation)")]
    [Tooltip("Height of the bottom apex (face toward the surface). PixArt 3:1 drawing: 2.53.")]
    [SerializeField, Min(0.05f)] private float lensBottomApexMM = 2.531f;
    [Tooltip("Lens thickness on the axis, apex to apex. Drawing: 1.28.")]
    [SerializeField, Min(0.05f)] private float lensCenterThicknessMM = 1.281f;
    [Tooltip("Bottom face vertex radius (bulges toward the surface). Solved for 1:0.8 with PC: 0.91.")]
    [SerializeField, Min(0.05f)] private float lensBottomRadiusMM = 0.910f;
    [Tooltip("Bottom face conic constant (0 = sphere, < -1 = hyperbola). Keeps the drawn edge sag 0.43: -2.75.")]
    [SerializeField] private float lensBottomConic = -2.75f;
    [Tooltip("Bottom face clear diameter. Drawing: 2.12.")]
    [SerializeField, Min(0.05f)] private float lensBottomDiameterMM = 2.116f;
    [Tooltip("Top face vertex radius (bulges toward the chip). Solved for 1:0.8 with PC: 1.76.")]
    [SerializeField, Min(0.05f)] private float lensTopRadiusMM = 1.762f;
    [Tooltip("Top face conic constant. Keeps the drawn edge sag 0.34: -3.36.")]
    [SerializeField] private float lensTopConic = -3.36f;
    [Tooltip("Top face clear diameter. Drawing: 2.42.")]
    [SerializeField, Min(0.05f)] private float lensTopDiameterMM = 2.42f;
    [Tooltip("Lens material index at 850 nm. Polycarbonate 1.570 (assumed), PMMA 1.483, COP 1.522.")]
    [SerializeField, Range(1.3f, 2.0f)] private float marketLensIndex = 1.570f;
    [Tooltip("Flange (the plate the lens sits in): bottom and top heights. Drawing: 2.96 and 3.47.")]
    [SerializeField] private Vector2 flangeBottomTopMM = new Vector2(2.964f, 3.472f);
    [Tooltip("Aperture stop (hole in the black cover): height of its underside. Drawing: 4.20.")]
    [SerializeField, Min(0.1f)] private float stopHeightMM = 4.199f;
    [Tooltip("Aperture stop diameter. Drawing: 0.47. (Stage 3 adds the cone to 0.86.)")]
    [SerializeField, Min(0.01f)] private float stopDiameterMM = 0.466f;
    [Tooltip("Cover plate thickness at the stop (= cone length 0.635 in the drawing).")]
    [SerializeField, Min(0.005f)] private float stopPlateThicknessMM = 0.635f;
    [Tooltip("ON: the two vertex radii are solved every change so the surface is sharp on the die at Target Magnification (conics kept).")]
    [SerializeField] private bool autoSolveFaces = false;
    [Tooltip("Datasheet 'Optical Lens 1:0.8'.")]
    [SerializeField, Range(0.3f, 1.5f)] private float targetMagnification = 0.8f;

    [Header("Market Lens Results (31_0, calculated - edits are ignored)")]
    [SerializeField] private float marketFocalLengthMM;
    [SerializeField] private float frontPrincipalPlaneMM;     // above the surface
    [SerializeField] private float rearPrincipalPlaneMM;
    [SerializeField] private float marketMagnification;       // surface -> die (as felt in air)
    [SerializeField] private float focusErrorMM;              // sharp image plane minus the die (as felt), + = behind the die
    [SerializeField] private float surfaceInFocusMM;          // height of the plane that is sharp on the die (0 = the surface)
    [SerializeField] private float imageSideFNumber;          // stop to die / stop diameter
    [SerializeField] private float desktopPixelUm;            // one sensor pixel seen on the surface
    [SerializeField] private float nativeCpi;

    [Header("1:1 Optics - the input (mm)")]
    [Tooltip("a: from the surface (mean height of the rough patch) to the lens center. At 1:1 the lens center to the sensor is also a. The lens is calculated from this one value.")]
    [SerializeField, Min(0.1f)] private float surfaceToLensMM = 0.9f;

    [Header("Height Limit (mm)")]
    [Tooltip("Maximum height from the surface to the top of the chip.")]
    [SerializeField, Min(0.1f)] private float heightLimitMM = 2.5f;
    [Tooltip("PAW3220LU-TJDU package height (product brief, Table 2).")]
    [SerializeField, Min(0.0f)] private float chipHeightMM = 0.665f;
    [Tooltip("PAW3220LU-TJDU glass surface to wafer (product brief, Table 2). The wafer is the sensor plane.")]
    [SerializeField, Min(0.0f)] private float chipGlassToWaferMM = 0.405f;
    // 23_0 (stage 6.2): the chip glass bends the light. Glass thickness = Chip Glass To Wafer (0.405, Figure 3 C3).
    [Tooltip("23_0: index of the chip glass at 850 nm. REPRESENTATIVE: the PAW3220 glass type is not published. 1.51 = N-BK7 at 852 nm (Schott); D 263 cover glass is 1.523 at 589 nm (Schott datasheet), a little lower at 850 nm. Focus shift changes only 0.135-0.139 mm over 1.50-1.523.")]
    [SerializeField, Range(1.3f, 2.0f)] private float chipGlassIndex = 1.51f;
    [Tooltip("23_0: ON = the chip sits higher by the focus shift so the image stays sharp at 1:1 (lens, pinhole and lens-to-paper unchanged). OFF = the chip stays where it was: shows the blur the glass adds.")]
    [SerializeField] private bool refocusForGlass = true;
    [Tooltip("23_0: sensor array center minus chip center, X and Z (PAW3220 Figure 3: -3.09115, 328.20455 um). The chip body and its housing sit off the lens axis by this much; the lens stays centered on the sensor. If the chip is mounted mirrored, flip the sign.")]
    [SerializeField] private Vector2 sensorOffsetMM = new Vector2(-0.0031f, 0.3282f);

    [Header("Sensor Housing (mm, open top)")]
    [Tooltip("PAW3220LU-TJDU body size along X (product brief, Table 2).")]
    [SerializeField, Min(0.1f)] private float chipBodyWidthMM = 1.5366f;
    [Tooltip("PAW3220LU-TJDU body size along Z (product brief, Table 2).")]
    [SerializeField, Min(0.1f)] private float chipBodyDepthMM = 1.8756f;
    [Tooltip("Space between the chip and each side wall. 0 = walls touch the chip.")]
    [SerializeField, Min(0.0f)] private float chipToWallGapMM = 0.0f;
    [Tooltip("Thickness of the four side walls.")]
    [SerializeField, Min(0.01f)] private float housingWallMM = 0.2f;
    [Tooltip("Thickness of the floor = the plate the pinhole is cut through.")]
    [SerializeField, Min(0.005f)] private float housingFloorMM = 0.05f;

    [Header("Mouse Motion (mm, on the surface)")]
    [SerializeField] private MouseMotion motion = MouseMotion.Static;
    [SerializeField] private Vector2 mouseStartXZ = new Vector2(0.0f, 0.0f);
    [SerializeField] private Vector2 motionAmplitude = new Vector2(1.0f, 0.0f);
    [SerializeField] private float motionFrequencyHz = 0.25f;

    [Header("Lens Design")]
    // 18_0: largest diameter that keeps the image center sharp (blur under 1 pixel = 0.03 mm, also with the paper ±0.1 mm),
    // from a ray trace of this lens design at a = 0.9. 1.8x the light of 0.15. Made by two-photon 3D printing (fits easily: up to 3.5-4 mm).
    [Tooltip("18_0: 0.20 = largest size that keeps the image center sharp (ray trace, a = 0.9, spherical biconvex). Halfway out the blur is 0.035 (just over 1 pixel). Was 0.15 (estimate).")]
    [SerializeField, Min(0.01f)] private float lensDiameterMM = 0.20f;
    [Tooltip("ON: Full optical lens refraction. OFF: Renders lens as a simple 3D shaded object with basic lighting/shadow response.")]
    [SerializeField] private bool enableLensVisuals = true;

    [Header("Lens Material & Shape (biconvex)")]
    [SerializeField, Range(1.2f, 2.0f)] private float refractiveIndex = 1.5f;
    [SerializeField, Min(0.005f)] private float lensEdgeThicknessMM = 0.05f;
    [SerializeField] private bool useRealLens = true;

    [Header("Lens Results (calculated - edits are ignored)")]
    [SerializeField] private string lensStatus;
    [SerializeField] private float focalLengthMM;
    [SerializeField] private float curvatureRadiusMM;
    [SerializeField] private float centerThicknessMM;
    [SerializeField] private float principalPlaneOffsetMM;
    [SerializeField] private float lensCenterToSensorMM;  // = a at 1:1
    [SerializeField] private float gapMM;                 // lowest point of the lens to the surface
    [SerializeField] private float sensorToSurfaceMM;     // = 2a
    [SerializeField] private float surfaceToChipTopMM;    // 2a + (chip height - glass to wafer)

    [Header("Chip Glass Results (23_0, calculated - edits are ignored)")]
    [SerializeField] private float glassFeltThicknessMM;   // glass thickness / index: the air distance the light "feels"
    [SerializeField] private float focusShiftMM;           // glass thickness - felt thickness
    [SerializeField] private float dieHeightMM;            // sensor plane (die) above the surface
    [SerializeField] private float glassBottomHeightMM;    // chip face (glass bottom) above the surface
    [SerializeField] private float glassTransmissionPct;   // straight-in light through the glass face (Fresnel)
    [SerializeField] private float pixelSizeMM;            // sensor size / 30
    [SerializeField] private bool underHeightLimit;
    [SerializeField] private float magnificationResult;   // 1.0 at 1:1
    [SerializeField] private float fNumber;
    [SerializeField] private Vector2 fieldOfViewMM;

    [Header("Housing Results (calculated - edits are ignored)")]
    [SerializeField] private float pinholeDiameterMM;       // = lens diameter
    [SerializeField] private float floorAboveLensCenterMM;  // floor underside = lens top = half the lens thickness
    [SerializeField] private float floorUndersideHeightMM;  // above the surface
    [SerializeField] private float floorTopHeightMM;        // above the surface
    [SerializeField] private float housingHeightMM;         // floor underside to chip top
    [SerializeField] private Vector2 housingOutsideSizeMM;  // X, Z
    [SerializeField] private float floorToChipAirMM;        // floor top to the bottom (glass) of the chip

    // 17_0: lens holder plate. One clear piece with the lens (same material), it fills the inside of the walls
    // under the floor and is joined to the floor underside. Built only from values already typed above.
    [Header("Lens Holder Results (calculated - edits are ignored)")]
    [SerializeField] private Vector2 holderSizeMM;          // X, Z = chip body + 2 x Chip To Wall Gap (inside of the walls)
    [SerializeField] private float holderBottomHeightMM;    // = a - Lens Edge Thickness / 2 (bottom of the lens edge)
    [SerializeField] private float holderTopHeightMM;       // = floor underside (joined to the floor)
    [SerializeField] private float holderThicknessMM;       // top - bottom

    // 19_0 (stage 6.1): the pinhole floor clips the rays going to the outer pixels (vignetting).
    // Straight-line check from the sensor edge to the lens center plane through both floor faces (the image itself is fully traced).
    [Header("Vignetting Results (calculated - edits are ignored)")]
    [SerializeField] private float lightAtHalfwayPct;       // halfway from the center to the sensor edge, % of the center light
    [SerializeField] private float lightAtEdgePct;          // middle of the sensor edge (X), % of the center light
    [SerializeField] private float lightAtCornerPct;        // sensor corner, % of the center light

    [Header("LED Results (calculated - edits are ignored)")]
    [SerializeField] private string ledStatus;
    [SerializeField] private float ledDistanceFromAxisMM;   // window center, along Z
    [SerializeField] private float ledToSpotMM;             // window center to the paper spot
    [SerializeField] private float ledLowestPointMM;        // above the paper
    [SerializeField] private float ledHighestPointMM;       // above the paper
    [SerializeField] private float ledNearestZMM;           // closest body point to the sensor axis
    [SerializeField] private float ledFarthestZMM;          // farthest body point from the sensor axis
    [SerializeField] private float angleAtNearEdgeDeg;      // light angle at the patch edge nearest the LED
    [SerializeField] private float angleAtFarEdgeDeg;       // light angle at the far patch edge
    [SerializeField] private float beamPower;               // m in cos^m, from the beam angle
    [SerializeField] private float beamAtPatchCornersPct;   // beam strength at the patch corners, % of the aim
    [SerializeField] private float usefulLightAtShieldMM;   // highest LED-to-patch ray where it crosses the shield
    [SerializeField] private float fogLightAtShieldMM;      // lowest LED-to-lens ray where it crosses the shield
    [SerializeField] private bool shieldPassesUsefulLight;
    [SerializeField] private bool shieldBlocksFogLight;
    [SerializeField] private float mouseHighestPointMM;     // LED or chip, whichever is higher
    [SerializeField] private bool fitsInMouse;

    [Header("Sensor Plane (mm)")]
    [Tooltip("23_0: PAW3220 sensor array 795.6 x 795.6 um (Figure 3). 30 pixels (fixed) -> 26.5 um pixel. Was 0.9 (estimate).")]
    [SerializeField] private Vector2 sensorSize = new Vector2(0.7956f, 0.7956f);
    [SerializeField] private Color sensorColor = new Color(0.05f, 0.35f, 0.45f, 1.0f);
    public enum SubSamples { Grid4x4 = 4, Grid8x8 = 8, Grid16x16 = 16 }
    [Tooltip("22_0: rays per pixel in ONE frame = N x N grid inside the pixel, one GPU thread per ray. 8 x 8 = 64, 16 x 16 = 256.")]
    [SerializeField] private SubSamples subSamplesPerSide = SubSamples.Grid8x8;
    [Tooltip("22_0 result: rays traced for the sensor in one frame (30 x 30 x N x N).")]
    [SerializeField] private int raysPerFrame;   // calculated - edits are ignored
    [SerializeField] private float sensorExposure = 1.0f;
    [Tooltip("25_0: most bounces of a ray in the main 3D view (was 8). 3 keeps nearly the same look and is much faster. The sensor image is not affected.")]
    [SerializeField, Range(1, 8)] private int mainViewBounces = 3;

    // 24_0 (stage 6.3): light that reaches the sensor without the clean path paper -> lens -> pinhole -> glass -> die.
    // 27_0: each object of the main 3D view can be hidden. DRAWING ONLY: the sensor image always uses every object
    // (lens, pinhole, housing, glass, surface, marks), so hiding one never changes the physics.
    [Header("Main View Objects (27_0, drawing only)")]
    [SerializeField] private bool showSurface = true;
    [Tooltip("Hides the marks in the main view only. The sensor still sees them (see Marks Active).")]
    [SerializeField] private bool showMarks = true;
    [SerializeField] private bool showGroundPlane = true;
    [SerializeField] private bool showLedBody = true;
    [Tooltip("The red stand-in glow of the window. The LED keeps lighting the surface when hidden.")]
    [SerializeField] private bool showLedGlow = true;
    [SerializeField] private bool showLens = true;
    [SerializeField] private bool showLensHolder = true;
    [SerializeField] private bool showHousingFloor = true;
    [Tooltip("The four walls and the light shield below them.")]
    [SerializeField] private bool showHousingWalls = true;
    [SerializeField] private bool showChipGlass = true;
    [Tooltip("The dark chip body above the glass (the top cover). Hide it to see the sensor from above.")]
    [SerializeField] private bool showSiliconDie = true;
    [SerializeField] private bool showSensorPlane = true;
    [Tooltip("The 30 x 30 sensor picture drawn on the sensor plane.")]
    [SerializeField] private bool showSensorImage = true;
    [SerializeField] private bool showSensorGrid = true;
    [Tooltip("Chief-ray arrows from the lens up to the sensor pixels.")]
    [SerializeField] private bool showArrowsUp = true;
    [Tooltip("Chief-ray arrows from the lens down to the surface.")]
    [SerializeField] private bool showArrowsDown = true;
    [SerializeField] private bool showAxes = true;

    // 30_0 (stage 7): how light behaves inside the paper
    [Header("Surface Light (30_0, stage 7)")]
    [Tooltip("ON: light that enters the paper comes back out a little to the side, as in real paper. OFF: as in 29_0.")]
    [SerializeField] private bool useSpread = true;
    [Tooltip("Mean distance light travels inside the paper before coming back out (exponential). 0.07 mm = plain paper: Arney et al., J. Imaging Sci. Technol. 43(4) 1999, Table I, kp = 0.23-0.29 mm (wavelength independent), converted with d = kp x sqrt(3) / (2 pi). Paper value: set your own for other surfaces.")]
    [SerializeField, Range(0.0f, 0.5f)] private float spreadDistanceMM = 0.07f;
    [Tooltip("30_0 result: spread distance in sensor pixels.")]
    [SerializeField] private float spreadInPixels;   // calculated - edits are ignored

    [Header("Stray Light (24_0, stage 6.3)")]
    [Tooltip("Matte reflectance of the black housing at 850 nm. 0.04 = carbon black, near-infrared reflectance 0.04 (LBNL Cool Colors pigment database, lamp black; paints with carbon black: 4-5 % total solar reflectance). Only true for carbon-black plastic: black DYES can be bright or clear at 850 nm.")]
    [SerializeField, Range(0.0f, 1.0f)] private float housingIrReflectance = 0.04f;
    [Tooltip("Housing bounces followed for stray light. 0 = off (housing is pure black, as in 23_0).")]
    [SerializeField, Range(0, 2)] private int strayBounces = 1;
    [Tooltip("25_0: trace the stray ray every N frames, keep the last value in between. 1 = every frame (full fidelity). 2-4 = faster; the stray haze changes slowly, so it looks the same.")]
    [SerializeField, Range(1, 8)] private int strayEveryNFrames = 1;
    [Tooltip("ON: each lens face reflects or passes each ray at random (Fresnel), so reflections inside the lens reach the sensor as ghosts. OFF: the ray is only weakened (as in 23_0).")]
    [SerializeField] private bool lensGhosts = true;
    [Tooltip("ON: slanted rays bring less light to the outer pixels (cos^4 law). OFF: as in 23_0.")]
    [SerializeField] private bool naturalFalloff = true;
    public enum SensorView { AllLight = 0, CleanOnly = 1, StrayOnly = 2 }
    [Tooltip("What the sensor image shows. Stray Only is faint: raise Sensor Exposure to see it.")]
    [SerializeField] private SensorView sensorView = SensorView.AllLight;

    [Header("Stray Light Results (calculated - edits are ignored)")]
    [SerializeField] private float strayLightPct;            // stray / (clean + stray), whole sensor, measured on the sensor image
    [SerializeField] private float naturalFalloffEdgePct;    // cos^4 at the sensor edge, % of the center
    [SerializeField] private float naturalFalloffCornerPct;  // cos^4 at the sensor corner
    [SerializeField, Range(0.0f, 1.0f)] private float sensorOpacity = 0.35f;

    [Header("Sensor Grid")]
    [Tooltip("Fixed at 30 x 30 by the project. Do not change.")]
    [SerializeField] private Vector2Int gridCells = new Vector2Int(30, 30);
    [SerializeField, Range(0.0f, 0.5f)] private float gridLineWidth = 0.06f;
    [SerializeField] private Color gridLineColor = new Color(0.45f, 0.80f, 0.90f, 1.0f);
    [SerializeField, Range(0.0f, 0.5f)] private float borderWidth = 0.12f;
    [SerializeField] private Color borderColor = new Color(0.85f, 0.95f, 1.0f, 1.0f);

    [Header("Surface (drag a Mouse Surface file here)")]
    [Tooltip("Center of the surface. Its Y is the mean height of the surface.")]
    [SerializeField] private Vector3 patchCenter = new Vector3(0.0f, -1.0f, 0.0f);
    [SerializeField] private float patchSize = 10.0f;
    [Tooltip("The surface under the mouse. Create one with right-click in the Project panel > Create > Mouse Surface. Empty = white office paper with default values.")]
    [SerializeField] private Surface_SimulationSensor_Base_1_0 surface;

    // 20_0: test marks painted on top of ANY surface (flat ink: the height map is unchanged, only the reflectance).
    // They are placed inside the patch the sensor sees, around Mouse Start XZ, so they are all in view at the start.
    [Header("Surface Marks (20_0, works on every surface)")]
    [Tooltip("27_0: physics. OFF removes the marks from the surface for the sensor too. To only hide them in the main view, use Main View Objects > Show Marks.")]
    [SerializeField] private bool marksActive = true;
    [Tooltip("Number of marks. Shapes cycle: dot, cross, line, square, then random.")]
    [SerializeField, Range(1, 8)] private int markCount = 4;
    [Tooltip("1 = dot 0.12 mm, cross 0.18 mm, line 0.24 mm, square 0.15 mm (pixel = 0.03 mm).")]
    [SerializeField, Range(0.25f, 3.0f)] private float markSizeScale = 1.0f;
    [Tooltip("Line width of the cross, line and square (just over 1 pixel).")]
    [SerializeField, Range(0.008f, 0.2f)] private float markLineWidthMM = 0.04f;
    [Tooltip("21_0: groups of marks in each 4.096 mm tile, placed along the diagonal, Tile / Groups apart. Group 1 sits under the sensor at the start.")]
    [SerializeField, Range(1, 4)] private int groupsPerTile = 3;
    [Tooltip("Same seed = same positions and angles every run. Group g uses Seed + g.")]
    [SerializeField] private int markSeed = 3220;
    [Tooltip("ESTIMATE: reflectance of carbon-black toner at 850 nm (dark). Not yet from a published value.")]
    [SerializeField, Range(0.0f, 1.0f)] private float markReflectance = 0.05f;

    [Header("Surface Marks Results (calculated - edits are ignored)")]
    [SerializeField] private string[] markList;   // shape and center (X, Z in mm)

    [Header("Surface Results (calculated - edits are ignored)")]
    [SerializeField] private string surfaceInUse;
    [SerializeField] private float surfaceHeightMinMM;
    [SerializeField] private float surfaceHeightMaxMM;
    [SerializeField] private float surfaceRoughnessRmsMM;
    [SerializeField] private float surfaceReflectance;

    [Header("Chief-ray Vectors (mm)")]
    [SerializeField, Min(0.0f)] private float vectorThicknessMM = 0.003f;

    [Header("Performance Optimization")]
    [SerializeField] private float intensityClamp = 5000.0f;

    // Scale of the scene: 1 scene unit = 10 mm (1 cm).
    // Every value in the Inspector is in mm. It is converted to scene units once, when sent to the shader.
    private const float MmToUnit = 0.1f;

    private Camera _camera;
    private RenderTexture _targetBuffer;
    private RenderTexture _accumulationBuffer;
    private RenderTexture _sensorImage;
    private int _currentSample = 0;
    private int _sensorSample = 0;
    private Vector2 _lastMousePos;
    private bool _hasLastMousePos = false;
    private float _lensD, _lensH, _lensDelta;
    private float _so, _si;   // surface to front principal plane, rear principal plane to sensor (equal at 1:1)

    // 15_0 surface: the height map comes from the Surface file.
    private Surface_SimulationSensor_Base_1_0 _defaultSurface;   // used when the slot is empty
    private Surface_SimulationSensor_Base_1_0 _lastSurface;
    private int _lastSurfaceVersion = -1;
    private Texture2D _surfaceTex;
    private Texture2D _markTex;          // 20_0: mark coverage, 0 = surface, 1 = full ink (same tile as the height map)
    private bool _marksDirty = true;
    private bool _strayReadPending;      // 24_0
    private Vector4 _vigKeyA = new Vector4(-1, -1, -1, -1), _vigKeyB, _vigKeyC;   // 26_0: inputs of the last vignetting check
    private float _glassShift;           // 23_0: focus shift actually applied (0 when Refocus For Glass is off)

    // 31_0: heights above the surface used to build the scene, filled by either preset
    private float _lensCenterRel, _frontPPRel, _rearPPRel, _focusRel;
    private float _apexBotRel, _apexTopRel, _flangeBotRel, _flangeTopRel;
    private float _c1, _k1, _ap1, _c2, _k2, _ap2, _lensRadiusOut, _lensIndexUsed;
    private float _sampleRel, _sampleRadius, _floorThickUsed;
    private float _housingWallUsed = 0.2f;              // 31_0: wall thickness actually sent to the shader
    private bool _dipFitOk = true;                      // 31_0: blueprint v3 chip + lens fit
    private Vector2 _housingOffset;                     // 31_0: housing / holder center minus the optical axis (X, Z)

    // 16_0 LED frame, relative to the paper spot under the lens (mm)
    private Vector3 _ledWindowRel = new Vector3(0.0f, 1.0f, 3.73f);
    private Vector3 _ledAim = new Vector3(0.0f, -0.259f, -0.966f);
    private Vector3 _ledAxisL = Vector3.right;
    private Vector3 _ledAxisW = new Vector3(0.0f, -0.966f, 0.259f);

    // 32_0: physical look of the main view. The sensor and its validated physics are not affected.
    public enum LookMode { Original = 0, Physical = 1 }

    [System.Serializable]
    public class LookMaterial
    {
        public string name = "Material";
        [Tooltip("Diffuse color (reflectance, 0..1). For metal, the metal's own color.")]
        public Color albedo = new Color(0.5f, 0.5f, 0.5f);
        [Range(0.02f, 1.0f), Tooltip("Surface roughness: 0.02 mirror-smooth, 1 chalk.")]
        public float roughness = 0.5f;
        [Range(0.0f, 1.0f), Tooltip("Dielectric reflectance at normal incidence: 0.04 for plastic and PC, about 0.3 for silicon.")]
        public float specular = 0.04f;
        [Range(0.0f, 1.0f), Tooltip("1 = metal: colored reflection, no diffuse.")]
        public float metallic = 0.0f;
        [Range(0.0f, 0.02f), Tooltip("Procedural bump height in scene units (0.001 = 0.01 mm).")]
        public float bump = 0.0f;
    }

    [Header("Physical Look (main view, 32_0)")]
    [Tooltip("Original = the validated main view, unchanged. Physical = physically based materials, a soft LED light with shadows, a studio environment and a filmic tone map.")]
    [SerializeField] private LookMode lookMode = LookMode.Physical;
    [Tooltip("Exposure in stops (EV). +1 doubles the brightness.")]
    [SerializeField, Range(-4.0f, 6.0f)] private float lookExposureEV = 1.5f;
    [Tooltip("LED light color. Display stand-in: the real LED is 850 nm, which is invisible.")]
    [SerializeField] private Color lookLedColor = new Color(1.0f, 0.08f, 0.05f);
    [Tooltip("LED light strength. 1 = unit irradiance at the paper spot under the lens.")]
    [SerializeField, Min(0.0f)] private float lookLedPower = 1.0f;
    [Tooltip("Brightness of the LED window as the camera sees it.")]
    [SerializeField, Min(0.0f)] private float lookLedGlow = 1.0f;
    [Tooltip("Studio environment color: fill light and reflections.")]
    [SerializeField] private Color lookEnvColor = new Color(0.85f, 0.9f, 1.0f);
    [Tooltip("Environment radiance at the zenith. 0 = no room light.")]
    [SerializeField, Min(0.0f)] private float lookEnvIntensity = 0.08f;
    [Tooltip("Environment at the horizon, relative to the zenith.")]
    [SerializeField, Range(0.0f, 1.0f)] private float lookEnvHorizon = 0.6f;
    [Tooltip("Clear PC absorbance per mm (Beer-Lambert). Blue is absorbed most, so the lens reads slightly yellow.")]
    [SerializeField] private Color lookLensAbsorbPerMM = new Color(0.01f, 0.02f, 0.06f);
    [Tooltip("Paths traced per pixel in each frame of the Physical look. More = cleaner each frame, slower frames. Lower it if the Game view freezes.")]
    [SerializeField, Range(1, 256)] private int lookSamplesPerDispatch = 16;
    [Tooltip("Scale of the Physical look's render size. 1 = Game view size. 0.5 = a quarter of the pixels, upscaled on screen (softer, faster).")]
    [SerializeField, Range(0.25f, 1.0f)] private float lookRenderScale = 1.0f;
    [Tooltip("While nothing changes, the Physical look stops adding samples after this many frames (0 = never stop). Moving the view or a setting starts it again.")]
    [SerializeField, Min(0)] private int lookStopAfterFrames = 1024;
    [Tooltip("33_0: the measured radiation pattern of the LED (datasheet Figure 22, 30 deg half-power) for the look, instead of the cos power fit. Off = the earlier beam.")]
    [SerializeField] private bool lookMeasuredPattern = true;
    [Tooltip("33_0: multiple importance sampling between the LED light and the surface bounce: less noise on the LED light and on the glow it reflects. Off = light sampling only.")]
    [SerializeField] private bool lookMis = true;
    [Tooltip("33_0: energy compensation (multiple scattering) for rough surfaces, so rough metal and paint keep their light. Off = single scattering only.")]
    [SerializeField] private bool lookEnergyComp = true;
    [Tooltip("34_0: the LED's spectrum sets the light colour, and the reflectance of each look material under that light: a flat curve at the material's albedo (red channel), or a measured curve entered in the code (MeasuredCurves). Off = the RGB values as before.")]
    [SerializeField] private bool lookSpectral = true;
    [Tooltip("34_0: LED peak wavelength in nm. The datasheet says only red. 630 nm is the project's estimate (see the lens note). ESTIMATE.")]
    [SerializeField, Range(380.0f, 780.0f)] private float lookLedPeakNm = 630.0f;
    [Tooltip("34_0: LED spectral width, full width at half maximum in nm. ESTIMATE for a red LED.")]
    [SerializeField, Range(5.0f, 80.0f)] private float lookLedFwhmNm = 20.0f;
    [Tooltip("34_0: the metal parts (the pins) reflect by the Fresnel law of a conductor with the complex index below, not by their albedo.")]
    [SerializeField] private bool lookConductorMetals = true;
    [Tooltip("34_0: tin, real part n at 632.8 nm (KLA/Filmetrics refractive-index database, one typical sample, one wavelength only).")]
    [SerializeField, Min(0.0f)] private float lookPinsN = 2.384f;
    [Tooltip("34_0: tin, extinction k at 632.8 nm (same source).")]
    [SerializeField, Min(0.0f)] private float lookPinsK = 4.727f;
    private readonly double[] _ledRgb = new double[3];   // 34_0: LED display colour, recomputed every frame
    [Tooltip("Slots: 0 desk, 1 paper (its reflectance comes from the surface settings, so its albedo here is unused), 2 housing, 3 chip body, 4 pins (metal), 5 silicon die, 6 LED base, 7 LED top.")]
    [SerializeField] private LookMaterial[] lookMaterials = DefaultLookMaterials();

    [Tooltip("Read only: whether the Physical look is running, or why it is not.")]
    [SerializeField] private string lookStatus = "";
    private int _lookKernel = -2;   // 32_0: CSLook index; -2 = not looked up yet, -1 = missing

    // 33_0: measured LED radiation pattern, relative intensity at 0, 2.5, ..., 90 deg from the LED axis.
    // Digitized from datasheet Figure 22 (scratchpad out/led_pattern.json): half intensity at 14.98 deg,
    // so 2 theta half = 30 deg, the datasheet typical.
    private static readonly float[] LedPatternTable = new float[]
    {
        1.0000f, 0.9654f, 0.9087f, 0.8286f, 0.7233f, 0.6055f,
        0.4993f, 0.4052f, 0.3278f, 0.2631f, 0.2056f, 0.1658f,
        0.1374f, 0.1107f, 0.0922f, 0.0780f, 0.0657f, 0.0544f,
        0.0448f, 0.0365f, 0.0290f, 0.0234f, 0.0188f, 0.0133f,
        0.0113f, 0.0103f, 0.0094f, 0.0084f, 0.0075f, 0.0066f,
        0.0056f, 0.0047f, 0.0038f, 0.0028f, 0.0019f, 0.0009f,
        0.0000f,
    };
    private Vector4[] _ledPatVec;   // 33_0: tables for CSLook, built once by EnsureLookTables
    private Vector4[] _essVec;
    private Vector4[] _eavgVec;

    // 33_0: builds the tables of the look once: the LED pattern packed for float4 arrays, the GGX energy tables.
    private void EnsureLookTables()
    {
        if (_essVec != null) return;
        _ledPatVec = new Vector4[10];
        for (int k = 0; k < LedPatternTable.Length; k++) _ledPatVec[k >> 2][k & 3] = LedPatternTable[k];
        float[] ess = new float[256];
        float[] eavg = new float[16];
        BuildGgxEnergy(ess, eavg);
        _essVec = new Vector4[64];
        for (int k = 0; k < 256; k++) _essVec[k >> 2][k & 3] = ess[k];
        _eavgVec = new Vector4[4];
        for (int k = 0; k < 16; k++) _eavgVec[k >> 2][k & 3] = eavg[k];
    }

    // BEGIN LOOK TABLES (33_0)
    // GGX single-scatter albedo E(mu, alpha) for F = 1 with the Smith term of the shader, G = G1(mu_o) G1(mu_i):
    //   E(mu) = (1 / mu) * integral over the microfacet normals h of D(h) G (o.h) dw_h, over the reflected
    //   directions above the horizon. ess[j * 16 + i] = E(i / 15, j / 15). eavg[j] = 2 int_0^1 E(mu) mu dmu,
    //   by the trapezoid rule over the 16 mu nodes. alpha = 0 is a mirror: E = 1.
    // Plain C# with no Unity types: the test harness compiles this block on its own.
    static void BuildGgxEnergy(float[] ess, float[] eavg)
    {
        const int N = 16;      // mu nodes and alpha nodes
        const int NS = 256;    // theta samples, theta = (pi/2) s^2, dense at the lobe peak
        const int NP = 48;     // phi samples over 0..2 pi
        double[] cosP = new double[NP];
        for (int m = 0; m < NP; m++) cosP[m] = System.Math.Cos((m + 0.5) * 2.0 * System.Math.PI / NP);
        double[] st = new double[NS];
        double[] ct = new double[NS];
        double[] wS = new double[NS];   // D sin(theta) dtheta dphi per theta sample, phi weight included
        for (int j = 0; j < N; j++)
        {
            double alpha = j / 15.0;
            double a2 = alpha * alpha;
            if (j == 0)
            {
                for (int i = 0; i < N; i++) ess[i] = 1.0f;
                eavg[0] = 1.0f;
                continue;
            }
            for (int k = 0; k < NS; k++)
            {
                double s = (k + 0.5) / NS;
                double th = 0.5 * System.Math.PI * s * s;
                st[k] = System.Math.Sin(th);
                ct[k] = System.Math.Cos(th);
                double dd = a2 * ct[k] * ct[k] + st[k] * st[k];
                double dth = System.Math.PI * s / NS;   // dtheta = (pi s) ds, ds = 1 / NS
                wS[k] = a2 / (System.Math.PI * dd * dd) * st[k] * dth * (2.0 * System.Math.PI / NP);
            }
            for (int i = 0; i < N; i++)
            {
                double mu = System.Math.Max(i / 15.0, 1e-4);
                double so = System.Math.Sqrt(System.Math.Max(1.0 - mu * mu, 0.0));
                double g1o = G1(mu, a2);
                double sum = 0.0;
                for (int k = 0; k < NS; k++)
                {
                    for (int m = 0; m < NP; m++)
                    {
                        double oh = so * st[k] * cosP[m] + mu * ct[k];   // o . h
                        if (oh <= 0.0) continue;
                        double mui = 2.0 * oh * ct[k] - mu;               // mu_i = n . (2 (o.h) h - o)
                        if (mui <= 0.0) continue;
                        sum += wS[k] * oh * g1o * G1(mui, a2);
                    }
                }
                ess[j * N + i] = (float)(sum / mu);
            }
            double acc = 0.0;
            for (int i = 0; i + 1 < N; i++)
            {
                double f0 = ess[j * N + i] * (i / 15.0);
                double f1 = ess[j * N + i + 1] * ((i + 1) / 15.0);
                acc += 0.5 * (f0 + f1) / 15.0;
            }
            eavg[j] = (float)(2.0 * acc);
        }
    }

    // Smith G1 for GGX with a2 = alpha^2 (the same form as LookG1 in the shader).
    static double G1(double x, double a2)
    {
        return 2.0 * x / (x + System.Math.Sqrt(a2 + (1.0 - a2) * x * x));
    }
    // END LOOK TABLES (33_0)

    // BEGIN SPECTRAL LOOK (34_0)
    // Plain C# with no Unity types: the test harness compiles this block on its own.
    // The LED is a Gaussian spectrum given by its peak and its full width at half maximum (FWHM). The CIE 1931
    // colour matching functions are the multi-lobe Gaussian fit of Wyman, Sloan and Shirley (2013).
    // MeasuredCurves[slot]: reflectance curve of the look material in that slot, 41 values from 380 to 780 nm in
    // 10 nm steps, or null. Enter measured curves here. Null means the flat value (see EffectiveAlbedo).
    static readonly double[][] MeasuredCurves = new double[8][];

    static double CieLobe(double lam, double mu, double s1, double s2)
    {
        double s = lam < mu ? s1 : s2;
        double d = (lam - mu) / s;
        return System.Math.Exp(-0.5 * d * d);
    }

    static void CieXYZ(double lam, out double x, out double y, out double z)
    {
        x = 1.056 * CieLobe(lam, 599.8, 37.9, 31.0) + 0.362 * CieLobe(lam, 442.0, 16.0, 26.7) - 0.065 * CieLobe(lam, 501.1, 20.4, 26.2);
        y = 0.821 * CieLobe(lam, 568.8, 46.9, 40.5) + 0.286 * CieLobe(lam, 530.9, 16.3, 31.1);
        z = 1.217 * CieLobe(lam, 437.0, 11.8, 36.0) + 0.681 * CieLobe(lam, 459.0, 26.0, 13.8);
    }

    // LED power at the wavelength lam, 1 at the peak.
    static double LedSpd(double lam, double peakNm, double fwhmNm)
    {
        double sigma = fwhmNm / 2.3548200450309493;
        double d = (lam - peakNm) / sigma;
        return System.Math.Exp(-0.5 * d * d);
    }

    // Display colour of the LED: linear sRGB of its spectrum, negatives cut to 0, the largest channel scaled to 1.
    static void LedDisplayColor(double peakNm, double fwhmNm, double[] rgb)
    {
        double X = 0.0, Y = 0.0, Z = 0.0;
        for (int lam = 380; lam <= 780; lam++)
        {
            double s = LedSpd(lam, peakNm, fwhmNm);
            double x, y, z;
            CieXYZ(lam, out x, out y, out z);
            X += s * x;
            Y += s * y;
            Z += s * z;
        }
        double r = 3.2406 * X - 1.5372 * Y - 0.4986 * Z;
        double g = -0.9689 * X + 1.8758 * Y + 0.0415 * Z;
        double b = 0.0557 * X - 0.2040 * Y + 1.0570 * Z;
        r = System.Math.Max(r, 0.0);
        g = System.Math.Max(g, 0.0);
        b = System.Math.Max(b, 0.0);
        double m = System.Math.Max(r, System.Math.Max(g, b));
        if (m <= 0.0) { rgb[0] = 1.0; rgb[1] = 0.0; rgb[2] = 0.0; return; }
        rgb[0] = r / m;
        rgb[1] = g / m;
        rgb[2] = b / m;
    }

    // Reflectance of a surface under the LED: its curve averaged with the LED spectrum as weight.
    static double EffectiveReflectance(double[] curve, double peakNm, double fwhmNm)
    {
        double num = 0.0, den = 0.0;
        for (int lam = 380; lam <= 780; lam++)
        {
            double t = (lam - 380) / 10.0;
            int i0 = (int)System.Math.Floor(t);
            if (i0 > 39) i0 = 39;
            double f = t - i0;
            double R = curve[i0] * (1.0 - f) + curve[i0 + 1] * f;
            double s = LedSpd(lam, peakNm, fwhmNm);
            num += s * R;
            den += s;
        }
        return den > 0.0 ? num / den : 0.0;
    }

    // Reflectance of the look material in slot 'slot' under the LED. Without a measured curve: the flat value 'flat'.
    static double EffectiveAlbedo(int slot, double flat, double peakNm, double fwhmNm)
    {
        double[] curve = MeasuredCurves[slot];
        return curve == null ? flat : EffectiveReflectance(curve, peakNm, fwhmNm);
    }

    // Normal-incidence reflectance of a conductor with the complex index n + i k.
    static double ConductorF0(double n, double k)
    {
        return ((n - 1.0) * (n - 1.0) + k * k) / ((n + 1.0) * (n + 1.0) + k * k);
    }
    // END SPECTRAL LOOK (34_0)

    private static LookMaterial[] DefaultLookMaterials()
    {
        return new LookMaterial[]
        {
            new LookMaterial { name = "Desk",        albedo = new Color(0.42f, 0.40f, 0.37f),   roughness = 0.85f, specular = 0.035f, bump = 0.004f },
            new LookMaterial { name = "Paper",       albedo = new Color(0.50f, 0.50f, 0.50f),   roughness = 0.80f, specular = 0.035f },
            new LookMaterial { name = "Housing",     albedo = new Color(0.035f, 0.035f, 0.040f), roughness = 0.42f, specular = 0.040f, bump = 0.0008f },
            new LookMaterial { name = "Chip body",   albedo = new Color(0.025f, 0.025f, 0.030f), roughness = 0.30f, specular = 0.045f, bump = 0.0005f },
            new LookMaterial { name = "Pins (tin)",  albedo = new Color(0.78f, 0.78f, 0.80f),   roughness = 0.25f, specular = 0.040f, metallic = 1.0f, bump = 0.0003f },
            new LookMaterial { name = "Silicon die", albedo = new Color(0.06f, 0.07f, 0.10f),   roughness = 0.12f, specular = 0.30f },
            new LookMaterial { name = "LED base",    albedo = new Color(0.16f, 0.13f, 0.10f),   roughness = 0.50f, specular = 0.040f },
            new LookMaterial { name = "LED top",     albedo = new Color(0.55f, 0.60f, 0.62f),   roughness = 0.08f, specular = 0.040f },
        };
    }

    // 32_0: looks up CSLook once and writes the status line. A missing CSLook falls back to CSMain.
    private void UpdateLookKernel()
    {
        if (hybridShader == null)
        {
            lookStatus = "Compute shader is not assigned.";
            return;
        }
        if (_lookKernel == -2) _lookKernel = hybridShader.FindKernel("CSLook");
        if (lookMode == LookMode.Original) lookStatus = "Original look (CSMain).";
        else if (_lookKernel >= 0) lookStatus = "Physical look (CSLook) is running.";
        else lookStatus = "CSLook is missing: the compute shader did not compile. Showing the Original look. Check the Console.";
    }

    // 32_0: sends the physical look to CSLook. CSMain ignores these values.
    private void SetLookUniforms()
    {
        hybridShader.SetFloat("_LookExposure", Mathf.Pow(2.0f, lookExposureEV));
        hybridShader.SetInt("_LookSamples", lookSamplesPerDispatch);
        // 34_0: the light colour from the LED spectrum, or the RGB stand-in when off
        if (lookSpectral)
        {
            LedDisplayColor(lookLedPeakNm, lookLedFwhmNm, _ledRgb);
            hybridShader.SetVector("_LookLedColor", new Vector4((float)_ledRgb[0], (float)_ledRgb[1], (float)_ledRgb[2], 1.0f));
        }
        else hybridShader.SetVector("_LookLedColor", new Vector4(lookLedColor.r, lookLedColor.g, lookLedColor.b, 1.0f));
        hybridShader.SetFloat("_LookLedPower", lookLedPower);
        hybridShader.SetFloat("_LookGlow", lookLedGlow);
        hybridShader.SetVector("_LookEnvColor", new Vector4(lookEnvColor.r, lookEnvColor.g, lookEnvColor.b, 1.0f));
        hybridShader.SetFloat("_LookEnvIntensity", lookEnvIntensity);
        hybridShader.SetFloat("_LookEnvHorizon", lookEnvHorizon);
        // absorbance per mm, converted to per scene unit (1 unit = 10 mm)
        hybridShader.SetVector("_LookLensAbsorb", new Vector4(lookLensAbsorbPerMM.r, lookLensAbsorbPerMM.g, lookLensAbsorbPerMM.b, 0.0f) * 10.0f);

        Vector4[] mat = new Vector4[8];
        Vector4[] mat2 = new Vector4[8];
        for (int k = 0; k < 8; k++)
        {
            LookMaterial m = (lookMaterials != null && k < lookMaterials.Length && lookMaterials[k] != null)
                ? lookMaterials[k]
                : new LookMaterial();
            if (lookSpectral)
            {
                // 34_0: reflectance under the LED (flat at the albedo's red value unless a measured curve is entered)
                float r = (float)EffectiveAlbedo(k, m.albedo.r, lookLedPeakNm, lookLedFwhmNm);
                mat[k] = new Vector4(r, r, r, m.roughness);
            }
            else mat[k] = new Vector4(m.albedo.r, m.albedo.g, m.albedo.b, m.roughness);
            mat2[k] = new Vector4(m.specular, m.metallic, m.bump, 0.0f);
        }
        hybridShader.SetVectorArray("_LookMat", mat);
        hybridShader.SetVectorArray("_LookMat2", mat2);
        // 33_0: measured LED pattern, GGX energy tables, and the switches for the three additions
        EnsureLookTables();
        hybridShader.SetFloat("_LookPatternOn", lookMeasuredPattern ? 1.0f : 0.0f);
        hybridShader.SetFloat("_LookMisOn", lookMis ? 1.0f : 0.0f);
        hybridShader.SetFloat("_LookEnergyOn", lookEnergyComp ? 1.0f : 0.0f);
        hybridShader.SetVectorArray("_LedPat", _ledPatVec);
        hybridShader.SetVectorArray("_EssTab", _essVec);
        hybridShader.SetVectorArray("_EavgTab", _eavgVec);
        // 34_0: conductor index of the metal parts (slot 4, the pins): n, k and the switch
        Vector4[] cond = new Vector4[8];
        if (lookConductorMetals) cond[4] = new Vector4(lookPinsN, lookPinsK, 1.0f, 0.0f);
        hybridShader.SetVectorArray("_LookCond", cond);
    }

    private void Start()
    {
        _camera = GetComponent<Camera>();
    }

    private void OnValidate()
    {
        _currentSample = 0;
        _sensorSample = 0;
        UpdateLensDesign();
        UpdateLedDesign();
        _marksDirty = true;
    }

    // 20_0: paints the marks into a coverage map with the same tile and texel as the surface height map.
    // Texel i covers the scene from i x TexelMM to (i + 1) x TexelMM (mm), repeated every TileMM, like the height map.
    private void EnsureMarks()
    {
        if (!_marksDirty && _markTex != null) return;
        _marksDirty = false;
        _sensorSample = 0;
        _currentSample = 0;

        int n = Surface_SimulationSensor_Base_1_0.Texels;
        float texel = Surface_SimulationSensor_Base_1_0.TexelMM;
        float[] cov = new float[n * n];

        int count = Mathf.Clamp(markCount, 1, 8);
        int groups = Mathf.Clamp(groupsPerTile, 1, 4);
        float spacing = Surface_SimulationSensor_Base_1_0.TileMM / groups;   // 21_0: diagonal step between groups (mm)
        int cells = Mathf.CeilToInt(Mathf.Sqrt(count));               // marks go in a cells x cells grid, so they never overlap
        float field = Mathf.Min(fieldOfViewMM.x, fieldOfViewMM.y);
        if (field <= 0.0f) field = 0.9f;
        float margin = 0.06f;
        float cell = Mathf.Max(field - 2.0f * margin, 0.05f) / cells;
        float lw = Mathf.Max(markLineWidthMM, 0.004f);
        markList = new string[count * groups];

        for (int g = 0; g < groups; g++)     // 21_0: one pass per group, each with its own seed and offset
        {
        var rng = new System.Random(markSeed + g);
        float gx = mouseStartXZ.x + g * spacing, gz = mouseStartXZ.y + g * spacing;

        // shuffled cell order, so the shapes land in random cells
        int[] order = new int[cells * cells];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        for (int i = order.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }

        string[] names = { "Dot", "Cross", "Line", "Square" };
        for (int m = 0; m < count; m++)
        {
            int shape = m < 4 ? m : rng.Next(4);
            float size = markSizeScale * (shape == 0 ? 0.12f : shape == 1 ? 0.18f : shape == 2 ? 0.24f : 0.15f);
            float reach = size * 0.75f + lw;                              // farthest painted point from the mark center
            int c = order[m];
            float cx0 = -field * 0.5f + margin + (c % cells + 0.5f) * cell;
            float cz0 = -field * 0.5f + margin + (c / cells + 0.5f) * cell;
            float jitter = Mathf.Max(cell * 0.5f - reach, 0.0f);         // random shift that keeps the mark in its cell
            float cx = gx + cx0 + ((float)rng.NextDouble() * 2.0f - 1.0f) * jitter;
            float cz = gz + cz0 + ((float)rng.NextDouble() * 2.0f - 1.0f) * jitter;
            float ang = shape == 0 ? 0.0f : (float)rng.NextDouble() * Mathf.PI;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            markList[g * count + m] = string.Format("G{5} {0}  X {1:F3}  Z {2:F3}  size {3:F3}  angle {4:F0} deg", names[shape], cx, cz, size, ang * Mathf.Rad2Deg, g + 1);

            int r = Mathf.CeilToInt(reach / texel) + 2;
            int ic = Mathf.FloorToInt(cx / texel), jc = Mathf.FloorToInt(cz / texel);
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    float px = (ic + di + 0.5f) * texel - cx, pz = (jc + dj + 0.5f) * texel - cz;
                    float u = ca * px + sa * pz, v = -sa * px + ca * pz;     // into the mark's own frame
                    float d;                                                 // distance from the painted region (<= 0 inside)
                    if (shape == 0) d = Mathf.Sqrt(u * u + v * v) - size * 0.5f;
                    else if (shape == 1) d = Mathf.Min(SegDist(u, v, size * 0.5f), SegDist(v, u, size * 0.5f)) - lw * 0.5f;
                    else if (shape == 2) d = SegDist(u, v, size * 0.5f) - lw * 0.5f;
                    else d = Mathf.Abs(Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - size * 0.5f) - lw * 0.5f;
                    float a = Mathf.Clamp01(0.5f - d / texel);              // soft edge over one texel
                    if (a <= 0.0f) continue;
                    int k = WrapIndex(jc + dj, n) * n + WrapIndex(ic + di, n);
                    cov[k] = Mathf.Max(cov[k], a);
                }
        }
        }

        if (_markTex == null)
            _markTex = new Texture2D(n, n, TextureFormat.RFloat, false, true)
            { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
        _markTex.SetPixelData(cov, 0);
        _markTex.Apply(false);
    }

    // distance from (u, v) to the segment from (-half, 0) to (+half, 0)
    private static float SegDist(float u, float v, float half)
    {
        float du = Mathf.Max(Mathf.Abs(u) - half, 0.0f);
        return Mathf.Sqrt(du * du + v * v);
    }

    private static int WrapIndex(int i, int n) { return ((i % n) + n) % n; }

    // 15_0: gets the height map from the Surface file. Rebuilt only when the file or its values change.
    private void EnsureSurface()
    {
        Surface_SimulationSensor_Base_1_0 s = surface;
        if (s == null)
        {
            if (_defaultSurface == null) _defaultSurface = ScriptableObject.CreateInstance<Surface_SimulationSensor_Paper_1_0>();
            s = _defaultSurface;
        }
        if (s != _lastSurface || s.Version != _lastSurfaceVersion || _surfaceTex == null)
        {
            _sensorSample = 0;
            _currentSample = 0;
        }
        _surfaceTex = s.GetHeightMap(MmToUnit);
        _lastSurface = s;
        _lastSurfaceVersion = s.Version;

        surfaceInUse = (surface == null) ? "Paper (default, slot empty)" : s.name;
        surfaceHeightMinMM = s.HeightMinMM;
        surfaceHeightMaxMM = s.HeightMaxMM;
        surfaceRoughnessRmsMM = s.RoughnessRmsResultMM;
        surfaceReflectance = s.Reflectance;
    }

    private Vector2 ComputeMousePosition(float t)
    {
        float w = 2.0f * Mathf.PI * motionFrequencyHz;
        switch (motion)
        {
            case MouseMotion.Linear:
                return mouseStartXZ + motionAmplitude * Mathf.Sin(w * t);
            case MouseMotion.Circular:
                return mouseStartXZ + new Vector2(Mathf.Cos(w * t), Mathf.Sin(w * t)) * motionAmplitude.x;
            default:
                return mouseStartXZ;
        }
    }

    private bool SolveLens(float f, float a, out float R, out float d, out float h)
    {
        float n = Mathf.Max(refractiveIndex, 1.01f);
        float e = Mathf.Max(lensEdgeThicknessMM, 0.005f);
        bool fits = true;
        d = e;
        R = 2.0f * (n - 1.0f) * f;
        for (int i = 0; i < 40; i++)
        {
            float disc = Mathf.Max(f * f - f * d / n, 0.0f);
            R = (n - 1.0f) * (f + Mathf.Sqrt(disc));
            if (R < a * 1.001f) { R = a * 1.001f; fits = false; }
            else fits = true;
            float sag = R - Mathf.Sqrt(R * R - a * a);
            d = 2.0f * sag + e;
        }
        h = (n - 1.0f) * f * d / (n * R);
        return fits;
    }

    // 19_0: % of the lens opening a sensor point (x, z from the axis) sees through both faces of the pinhole floor,
    // relative to the sensor center. Straight lines from the sensor to the lens center plane, 64 x 64 grid over the lens.
    private float PinholeLightPct(Vector2 sensorPoint, float lensCenterHeight, float rLens)   // 31_0: rLens given
    {
        rLens = Mathf.Max(rLens, 0.0005f);
        float rHole = Mathf.Max(pinholeDiameterMM, 0.001f) * 0.5f;
        // 23_0: the straight part of the ray runs from the lens to the glass bottom; it bends there toward the die.
        float span = Mathf.Max(glassBottomHeightMM - lensCenterHeight, 1e-4f);  // lens center plane to glass bottom
        float k0 = (floorUndersideHeightMM - lensCenterHeight) / span;          // where each floor face sits along the air part (0 = lens, 1 = glass bottom)
        float k1 = (floorTopHeightMM - lensCenterHeight) / span;
        float tG = Mathf.Max(dieHeightMM - glassBottomHeightMM, 0.0f), nG = Mathf.Max(chipGlassIndex, 1.0f);   // 31_0: 0 for DIP
        const int N = 64;
        int passed = 0, passedCenter = 0;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                Vector2 u = new Vector2(((i + 0.5f) / N * 2.0f - 1.0f) * rLens, ((j + 0.5f) / N * 2.0f - 1.0f) * rLens);
                if (u.sqrMagnitude > rLens * rLens) continue;
                Vector2 g = GlassBendPoint(u, sensorPoint, span, tG, nG);
                Vector2 g0 = GlassBendPoint(u, Vector2.zero, span, tG, nG);
                if (ThroughHole(u, g, k0, rHole) && ThroughHole(u, g, k1, rHole)) passed++;
                if (ThroughHole(u, g0, k0, rHole) && ThroughHole(u, g0, k1, rHole)) passedCenter++;
            }
        return passedCenter == 0 ? 0.0f : 100.0f * passed / passedCenter;
    }

    // 23_0: where the ray from lens point u to die point s crosses the glass bottom (Snell: sin(air) = n sin(glass)).
    // hAir = lens plane to glass bottom, tGlass = glass thickness. Solved by halving the interval.
    private static Vector2 GlassBendPoint(Vector2 u, Vector2 s, float hAir, float tGlass, float n)
    {
        Vector2 d = s - u;
        float D = d.magnitude;
        if (D < 1e-7f || tGlass <= 0.0f) return s;
        float lo = 0.0f, hi = D;                       // x = horizontal distance covered in the air
        for (int it = 0; it < 40; it++)
        {
            float x = 0.5f * (lo + hi);
            float sinAir = x / Mathf.Sqrt(x * x + hAir * hAir);
            float y = D - x;
            float sinGlass = y / Mathf.Sqrt(y * y + tGlass * tGlass);
            if (sinAir < n * sinGlass) lo = x; else hi = x;
        }
        return u + d * (0.5f * (lo + hi) / D);
    }

    private static bool ThroughHole(Vector2 lensPoint, Vector2 sensorPoint, float k, float rHole)
    {
        if (k <= 0.0f || k >= 1.0f) return true;            // that face is not between the lens and the sensor
        Vector2 p = lensPoint + (sensorPoint - lensPoint) * k;
        return p.sqrMagnitude <= rHole * rHole;
    }

    // 11_0: 1:1 lens. One input, a = surface to lens center = lens center to sensor.
    // Symmetric lens: each principal plane sits delta/2 from the lens center (delta = d - 2h).
    // So the distance to each principal plane is a - delta/2, and 1:1 needs f = (a - delta/2) / 2.
    // delta depends on the lens shape, so repeat until the values settle.
    private void UpdateLensDesign()
    {
        if (preset != Preset.OurDesign30) { UpdateMarketDesign(); return; }   // 31_0: Market and MarketDIP
        _housingWallUsed = Mathf.Max(housingWallMM, 0.01f);
        _housingOffset = -sensorOffsetMM;
        float a = Mathf.Max(surfaceToLensMM, 0.1f);
        float halfAperture = Mathf.Max(lensDiameterMM, 0.001f) * 0.5f;
        float R = 1.0f, d = 0.0f, h = 0.0f, delta = 0.0f;
        bool fits = true;

        float f = a * 0.5f;
        for (int it = 0; it < 30; it++)
        {
            fits = SolveLens(f, halfAperture, out R, out d, out h);
            delta = d - 2.0f * h;
            f = Mathf.Max((a - delta * 0.5f) * 0.5f, 0.001f);
        }
        fits = SolveLens(f, halfAperture, out R, out d, out h);
        delta = d - 2.0f * h;

        _so = 2.0f * f;   // 1/f = 1/so + 1/si with so = si gives so = si = 2f
        _si = 2.0f * f;
        _lensD = d; _lensH = h; _lensDelta = delta;

        // 23_0 chip glass: t of glass acts like t / n of air, so the sharp image lands (t - t/n) deeper.
        float tGlass = Mathf.Max(chipGlassToWaferMM, 0.0f);
        float nGlass = Mathf.Max(chipGlassIndex, 1.0f);
        glassFeltThicknessMM = tGlass / nGlass;
        focusShiftMM = tGlass - glassFeltThicknessMM;
        _glassShift = refocusForGlass ? focusShiftMM : 0.0f;
        float rg = (nGlass - 1.0f) / (nGlass + 1.0f);
        glassTransmissionPct = (1.0f - rg * rg) * 100.0f;
        pixelSizeMM = Mathf.Max(sensorSize.x, 0.001f) / 30.0f;

        focalLengthMM = f;
        curvatureRadiusMM = R;
        centerThicknessMM = d;
        principalPlaneOffsetMM = h;
        lensCenterToSensorMM = _si + delta * 0.5f + _glassShift;   // 23_0: + focus shift
        gapMM = a - d * 0.5f;
        sensorToSurfaceMM = _so + delta + _si + _glassShift;          // 23_0: + focus shift
        dieHeightMM = sensorToSurfaceMM;
        glassBottomHeightMM = sensorToSurfaceMM - tGlass;
        surfaceToChipTopMM = sensorToSurfaceMM + Mathf.Max(chipHeightMM - chipGlassToWaferMM, 0.0f);
        underHeightLimit = surfaceToChipTopMM <= heightLimitMM;
        magnificationResult = _si / _so;
        fNumber = f / Mathf.Max(lensDiameterMM, 0.001f);
        fieldOfViewMM = new Vector2(sensorSize.x, sensorSize.y) / Mathf.Max(magnificationResult, 1e-4f);

        // 12_0 housing: the floor (pinhole plate) sits on the lens top, the walls reach the chip top.
        float wall = Mathf.Max(housingWallMM, 0.01f);
        float gapToWall = Mathf.Max(chipToWallGapMM, 0.0f);
        pinholeDiameterMM = Mathf.Max(lensDiameterMM, 0.001f);
        floorAboveLensCenterMM = d * 0.5f;
        floorUndersideHeightMM = a + floorAboveLensCenterMM;
        floorTopHeightMM = floorUndersideHeightMM + Mathf.Max(housingFloorMM, 0.005f);
        housingHeightMM = Mathf.Max(surfaceToChipTopMM - floorUndersideHeightMM, 0.01f);
        housingOutsideSizeMM = new Vector2(Mathf.Max(chipBodyWidthMM, 0.1f) + 2.0f * (gapToWall + wall),
                                           Mathf.Max(chipBodyDepthMM, 0.1f) + 2.0f * (gapToWall + wall));
        floorToChipAirMM = (sensorToSurfaceMM - Mathf.Max(chipGlassToWaferMM, 0.0f)) - floorTopHeightMM;

        // 17_0 lens holder plate: from the bottom of the lens edge up to the floor underside, filling the walls' inside.
        holderSizeMM = new Vector2(Mathf.Max(chipBodyWidthMM, 0.1f) + 2.0f * gapToWall,
                                   Mathf.Max(chipBodyDepthMM, 0.1f) + 2.0f * gapToWall);
        holderBottomHeightMM = a - Mathf.Max(lensEdgeThicknessMM, 0.005f) * 0.5f;
        holderTopHeightMM = floorUndersideHeightMM;
        holderThicknessMM = holderTopHeightMM - holderBottomHeightMM;

        // 19_0 vignetting: share of the lens opening each sensor point still sees through the pinhole
        float halfX = Mathf.Max(sensorSize.x, 0.001f) * 0.5f, halfZ = Mathf.Max(sensorSize.y, 0.001f) * 0.5f;
        // 26_0: this check costs about a million small steps (glass bend search for 3 x 64 x 64 lens points), and
        // UpdateLensDesign runs every frame. Since 23_0 that dropped the frame rate. Now it runs only when an input changes.
        Vector4 vigKeyA = new Vector4(a, lensDiameterMM, pinholeDiameterMM, sensorToSurfaceMM);
        Vector4 vigKeyB = new Vector4(floorUndersideHeightMM, floorTopHeightMM, glassBottomHeightMM, chipGlassIndex);
        Vector4 vigKeyC = new Vector4(halfX, halfZ, chipGlassToWaferMM, 0.0f);
        if (vigKeyA != _vigKeyA || vigKeyB != _vigKeyB || vigKeyC != _vigKeyC)
        {
            _vigKeyA = vigKeyA; _vigKeyB = vigKeyB; _vigKeyC = vigKeyC;
            float rL = Mathf.Max(lensDiameterMM, 0.001f) * 0.5f;
            lightAtHalfwayPct = PinholeLightPct(new Vector2(halfX * 0.5f, 0.0f), a, rL);
            lightAtEdgePct = PinholeLightPct(new Vector2(halfX, 0.0f), a, rL);
            lightAtCornerPct = PinholeLightPct(new Vector2(halfX, halfZ), a, rL);
        }

        // 31_0: scene heights and lens faces for the shader (same geometry as 30_0)
        _lensCenterRel = a;
        _frontPPRel = _so;
        _rearPPRel = _so + delta;
        _focusRel = 0.0f;
        float eUsed = Mathf.Max(lensEdgeThicknessMM, 0.005f);
        _apexBotRel = a - 0.5f * d;
        _apexTopRel = a + 0.5f * d;
        _flangeBotRel = a - 0.5f * eUsed;
        _flangeTopRel = a + 0.5f * eUsed;
        _c1 = _c2 = 1.0f / Mathf.Max(R, 1e-4f);
        _k1 = _k2 = 0.0f;
        _ap1 = _ap2 = _lensRadiusOut = halfAperture;
        _lensIndexUsed = Mathf.Max(refractiveIndex, 1.01f);
        _sampleRel = a;
        _sampleRadius = halfAperture;
        _floorThickUsed = Mathf.Max(housingFloorMM, 0.005f);
        desktopPixelUm = pixelSizeMM / Mathf.Max(magnificationResult, 1e-4f) * 1000.0f;
        nativeCpi = 25.4f / Mathf.Max(desktopPixelUm * 0.001f, 1e-6f);

        // 24_0 natural falloff (cos^4) from the lens center to the die as the light feels it
        float hFeel = Mathf.Max(_si + delta * 0.5f, 1e-4f);
        float cEdge = hFeel * hFeel / (hFeel * hFeel + halfX * halfX);
        float cCorner = hFeel * hFeel / (hFeel * hFeel + halfX * halfX + halfZ * halfZ);
        naturalFalloffEdgePct = cEdge * cEdge * 100.0f;
        naturalFalloffCornerPct = cCorner * cCorner * 100.0f;

        if (!fits) lensStatus = "Lens Diameter too large for this distance: reduce Lens Diameter or increase a.";
        else if (gapMM <= 0.0f) lensStatus = "The lens touches the surface: increase a.";
        else if (!underHeightLimit) lensStatus = "Sharp 1:1, but over the height limit: reduce a.";
        else if (floorToChipAirMM < 0.0f) lensStatus = "The pinhole floor reaches into the chip: increase a or reduce Housing Floor.";
        else lensStatus = "OK - sharp 1:1 image, under the height limit.";
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 31_0 (stages 1 + 2): Market preset. Heights come from the real stack, the lens is a thick lens with two faces.
    // Paraxial 2 x 2 ray matrices, light going up (+y). r1 > 0 bottom face bulging down, r2 < 0 top face bulging up.
    // ---------------------------------------------------------------------------------------------------------------
    private struct M2 { public double a, b, c, d; public M2(double a, double b, double c, double d) { this.a = a; this.b = b; this.c = c; this.d = d; } }
    private static M2 Mul(M2 p, M2 q) { return new M2(p.a * q.a + p.b * q.c, p.a * q.b + p.b * q.d, p.c * q.a + p.d * q.c, p.c * q.b + p.d * q.d); }
    private static M2 Tr(double dist, double n) { return new M2(1.0, dist / n, 0.0, 1.0); }
    private static M2 Rf(double r, double n1, double n2) { return new M2(1.0, 0.0, -(n2 - n1) / r, 1.0); }
    private static M2 ThickLens(double r1, double r2, double t, double n) { return Mul(Rf(r2, n, 1.0), Mul(Tr(t, n), Rf(r1, 1.0, n))); }

    // surface (y = 0) to the plane zImg: returns the matrix (b = 0 means sharp, a = magnification)
    private static M2 SurfaceToImage(double r1, double r2, double v1, double t, double n, double zImg)
    {
        return Mul(Tr(zImg - (v1 + t), 1.0), Mul(ThickLens(r1, r2, t, n), Tr(v1, 1.0)));
    }

    // Newton solve of (r1, r2) so that the surface is sharp at zImg with magnification -m. Returns false if it fails.
    private static bool SolveFaces(ref double r1, ref double r2, double v1, double t, double n, double zImg, double m)
    {
        double x = r1, y = r2;
        for (int it = 0; it < 40; it++)
        {
            M2 s = SurfaceToImage(x, y, v1, t, n, zImg);
            double f1 = s.b, f2 = s.a + m;
            if (System.Math.Abs(f1) < 1e-10 && System.Math.Abs(f2) < 1e-10) break;
            const double h = 1e-6;
            M2 sx = SurfaceToImage(x + h, y, v1, t, n, zImg), sy = SurfaceToImage(x, y + h, v1, t, n, zImg);
            double j11 = (sx.b - s.b) / h, j12 = (sy.b - s.b) / h, j21 = (sx.a - s.a) / h, j22 = (sy.a - s.a) / h;
            double det = j11 * j22 - j12 * j21;
            if (System.Math.Abs(det) < 1e-14) return false;
            x -= (f1 * j22 - f2 * j12) / det;
            y -= (j11 * f2 - j21 * f1) / det;
            if (x < 0.05) x = 0.05;
            if (y > -0.05) y = -0.05;
        }
        M2 e = SurfaceToImage(x, y, v1, t, n, zImg);
        if (System.Math.Abs(e.b) > 1e-6 || System.Math.Abs(e.a + m) > 1e-4) return false;
        r1 = x; r2 = y;
        return true;
    }

    private void UpdateMarketDesign()
    {
        // 31_0: MarketDIP = PAW3212DB-TJDT (8-pin iDIP) on top of the board, 1:1 lens; Market = PAW3220LU stack
        bool dip = preset == Preset.MarketDIP;
        float n = Mathf.Max(dip ? dipLensIndex : marketLensIndex, 1.01f);
        float t = Mathf.Max(dip ? dipLensThicknessMM : lensCenterThicknessMM, 0.01f);
        float v1 = Mathf.Max(dip ? dipLensBottomApexMM : lensBottomApexMM, 0.01f);
        float v2 = v1 + t;
        float tG = dip ? 0.0f : Mathf.Max(chipGlassToWaferMM, 0.0f);   // DIP: no chip glass published
        float nG = Mathf.Max(chipGlassIndex, 1.0f);
        float chipFace = dip ? dipDieHeightMM : pcbBottomMM - chipHeightMM;   // stage 1: from the real stack
        float die = chipFace + tG;                            // sensor plane
        float zImg = chipFace + tG / nG;                      // the die as the light feels it (through the glass)
        if (dip && dipLensAutoPlace)
        {
            // blueprint v3: a symmetric element images 1:1 when its center sits halfway between the surface and the die
            v1 = Mathf.Max(zImg * 0.5f - t * 0.5f, 0.01f);
            v2 = v1 + t;
            dipLensBottomApexMM = v1;
        }
        float dipLidBottom = dipBodyBottomMM - dipLidHeightMM;
        float stopH = dip ? dipLidBottom : stopHeightMM;      // aperture: DIP = hole in the lid bottom
        float stopD = Mathf.Max(dip ? dipApertureDiameterMM : stopDiameterMM, 0.001f);
        float stopT = Mathf.Max(dip ? dipAperturePlateMM : stopPlateThicknessMM, 0.005f);
        float k1 = dip ? 0.0f : lensBottomConic, k2 = dip ? 0.0f : lensTopConic;
        float ap1 = Mathf.Max(dip ? dipLensDiameterMM : lensBottomDiameterMM, 0.01f) * 0.5f;
        float ap2 = Mathf.Max(dip ? dipLensDiameterMM : lensTopDiameterMM, 0.01f) * 0.5f;
        bool solveNow = dip || autoSolveFaces;                // DIP: faces always solved (shape not published)

        // stage 2: lens faces (optionally solved for focus + magnification, conics kept)
        double r1 = dip ? dipLensBottomRadiusMM : lensBottomRadiusMM;
        double r2 = -(dip ? dipLensTopRadiusMM : lensTopRadiusMM);
        bool solved = true;
        if (solveNow)
        {
            solved = SolveFaces(ref r1, ref r2, v1, t, n, zImg, dip ? 1.0f : targetMagnification);
            if (solved && dip) { dipLensBottomRadiusMM = (float)r1; dipLensTopRadiusMM = (float)(-r2); }
            else if (solved) { lensBottomRadiusMM = (float)r1; lensTopRadiusMM = (float)(-r2); }
        }
        // flange planes: DIP = where the faces end; Market = drawing values
        Vector2 flange = dip ? new Vector2(v1 + ConicSagCs(ap1, 1.0f / Mathf.Max((float)r1, 1e-4f), 0.0f),
                                           v2 - ConicSagCs(ap2, 1.0f / Mathf.Max((float)(-r2), 1e-4f), 0.0f))
                             : flangeBottomTopMM;
        M2 L = ThickLens(r1, r2, t, n);
        double f = -1.0 / L.c;
        double h1 = v1 + (L.d - 1.0) / L.c;                   // front principal plane
        double h2 = v2 + (1.0 - L.a) / L.c;                   // rear principal plane
        double so = h1, si = 1.0 / (1.0 / f - 1.0 / so);      // image of the surface
        double siDie = zImg - h2, soDie = 1.0 / (1.0 / f - 1.0 / siDie);   // plane that is sharp on the die

        marketFocalLengthMM = (float)f;
        frontPrincipalPlaneMM = (float)h1;
        rearPrincipalPlaneMM = (float)h2;
        marketMagnification = (float)(si / so);
        focusErrorMM = (float)(h2 + si - zImg);
        surfaceInFocusMM = (float)(h1 - soDie);

        // shared results (same fields the 30_0 code and the LED checks read)
        glassFeltThicknessMM = tG / nG;
        focusShiftMM = tG - glassFeltThicknessMM;
        _glassShift = focusShiftMM;
        float rg = (nG - 1.0f) / (nG + 1.0f);
        glassTransmissionPct = (1.0f - rg * rg) * 100.0f;
        pixelSizeMM = Mathf.Max(sensorSize.x, 0.001f) / 30.0f;
        focalLengthMM = (float)f;
        curvatureRadiusMM = (float)r1;
        centerThicknessMM = t;
        principalPlaneOffsetMM = (float)(h1 - v1);
        lensCenterToSensorMM = die - 0.5f * (v1 + v2);
        gapMM = v1;
        sensorToSurfaceMM = die;
        dieHeightMM = die;
        glassBottomHeightMM = chipFace;
        surfaceToChipTopMM = dip ? dipBodyBottomMM + (useDirectHousingSize ? housingBoxHeightMM : dipBodyHeightMM) : pcbBottomMM;
        underHeightLimit = surfaceToChipTopMM <= heightLimitMM;
        magnificationResult = (float)(siDie / soDie);
        imageSideFNumber = (zImg - stopH) / stopD;
        fNumber = imageSideFNumber;
        fieldOfViewMM = new Vector2(sensorSize.x, sensorSize.y) / Mathf.Max(magnificationResult, 1e-4f);
        desktopPixelUm = pixelSizeMM / Mathf.Max(magnificationResult, 1e-4f) * 1000.0f;
        nativeCpi = 25.4f / Mathf.Max(desktopPixelUm * 0.001f, 1e-6f);

        // housing: the floor is the black cover with the aperture stop (stage 3 adds the cone)
        float wall = Mathf.Max(housingWallMM, 0.01f);
        float gapToWall = Mathf.Max(chipToWallGapMM, 0.0f);
        pinholeDiameterMM = stopD;
        floorUndersideHeightMM = stopH;
        floorAboveLensCenterMM = stopH - 0.5f * (v1 + v2);
        floorTopHeightMM = stopH + stopT;
        if (dip)
        {
            // DIP (blueprint v3): the "housing" in the shader is the round chamfered boss under the body (_DipBoss*):
            // face with the aperture, aperture plate, cavity up to the body. The black body above is its own box (_DipBody*).
            housingHeightMM = Mathf.Max(dipBodyBottomMM - floorUndersideHeightMM, 0.01f);
            housingOutsideSizeMM = new Vector2(dipLidDiameterMM, dipLidDiameterMM);
            _housingWallUsed = Mathf.Max((dipLidDiameterMM - dipBossCavityDiameterMM) * 0.5f, 0.01f);
            _housingOffset = Vector2.zero;                     // the boss is centered on the optical axis
            floorToChipAirMM = chipFace - floorTopHeightMM;    // aperture plate to the die
            holderSizeMM = dipLensTowerSizeMM;                 // lens body tower (drawn by _LB* in the shader)
        }
        else
        {
            housingHeightMM = Mathf.Max(surfaceToChipTopMM - floorUndersideHeightMM, 0.01f);
            housingOutsideSizeMM = new Vector2(Mathf.Max(chipBodyWidthMM, 0.1f) + 2.0f * (gapToWall + wall),
                                               Mathf.Max(chipBodyDepthMM, 0.1f) + 2.0f * (gapToWall + wall));
            _housingWallUsed = wall;
            _housingOffset = -sensorOffsetMM;
            floorToChipAirMM = chipFace - floorTopHeightMM;
            holderSizeMM = new Vector2(Mathf.Max(chipBodyWidthMM, 0.1f) + 2.0f * gapToWall,
                                       Mathf.Max(chipBodyDepthMM, 0.1f) + 2.0f * gapToWall);
        }
        holderBottomHeightMM = flange.x;                       // the flange plate (not joined to the cover; stage 3)
        holderTopHeightMM = Mathf.Max(flange.y, flange.x + 0.005f);
        holderThicknessMM = holderTopHeightMM - holderBottomHeightMM;

        // 31_0 blueprint v3: chip + lens fit. Every clearance must be >= 0; the status names the first clash.
        _dipFitOk = true;
        if (dip)
        {
            float bodyH = useDirectHousingSize ? housingBoxHeightMM : dipBodyHeightMM;
            float seat = lensRefPlaneMM;
            float flangeTop = seat + dipLensFlangeThicknessMM;
            float towerTop = dipBodyBottomMM - dipLensTopGapMM;
            float pocketFloor = stopH - dipLensPocketGapMM;
            float pinTip = dipBodyBottomMM + bodyH - 1.0f - 5.15f;   // pins leave 1.0 under the top, 5.15 long [S]
            fitBossToPocketWallMM = (dipLensPocketDiameterMM - dipLidDiameterMM) * 0.5f;
            fitBossFaceToPocketFloorMM = stopH - pocketFloor;
            fitPocketWallThicknessMM = (Mathf.Min(dipLensTowerSizeMM.x, dipLensTowerSizeMM.y) - dipLensPocketDiameterMM) * 0.5f;
            fitTowerTopToBodyMM = dipBodyBottomMM - towerTop;
            fitTowerToCutoutMM = (dipBoardCutoutWidthMM - dipLensTowerSizeMM.y) * 0.5f;
            fitElementToPocketFloorMM = pocketFloor - Mathf.Max(v2, flange.y);
            fitWebWidthMM = (dipLensBoreDiameterMM - dipLensDiameterMM) * 0.5f;
            fitPinTipsAboveFlangeMM = pinTip - flangeTop;
            lensBodyHeightMM = towerTop - seat;
            bool pinsOverFlange = dipLensFlangeSizeMM.y * 0.5f > 6.30f - 0.25f;   // pin legs at Z ±6.05..6.30

            if (fitBossToPocketWallMM < 0.0f)
                dipFitStatus = string.Format("CLASH: boss Ø{0:F2} is wider than the pocket Ø{1:F2}.", dipLidDiameterMM, dipLensPocketDiameterMM);
            else if (fitPocketWallThicknessMM < 0.2f)
                dipFitStatus = string.Format("CLASH: pocket Ø{0:F2} leaves only {1:F2} of tower wall (min 0.20).", dipLensPocketDiameterMM, fitPocketWallThicknessMM);
            else if (fitTowerToCutoutMM < 0.0f)
                dipFitStatus = string.Format("CLASH: tower {0:F2} is wider than the board cut-out {1:F2}.", dipLensTowerSizeMM.y, dipBoardCutoutWidthMM);
            else if (pocketFloor <= flangeTop)
                dipFitStatus = "CLASH: the pocket floor is below the flange top.";
            else if (fitElementToPocketFloorMM < 0.0f)
                dipFitStatus = string.Format("CLASH: the element top ({0:F3}) reaches the pocket floor ({1:F3}).", Mathf.Max(v2, flange.y), pocketFloor);
            else if (fitWebWidthMM < 0.0f)
                dipFitStatus = string.Format("CLASH: element Ø{0:F2} is wider than the bore Ø{1:F2}.", dipLensDiameterMM, dipLensBoreDiameterMM);
            else if (v1 <= seat)
                dipFitStatus = string.Format("CLASH: the element bottom ({0:F3}) is below the seat ({1:F2}).", v1, seat);
            else if (pinsOverFlange && fitPinTipsAboveFlangeMM < 0.0f)
                dipFitStatus = string.Format("CLASH: the pin tips ({0:F2}) reach the lens flange ({1:F2}).", pinTip, flangeTop);
            else
                dipFitStatus = string.Format("OK - boss {0:F3}/side in the pocket, {1:F3} above its floor; tower {2:F3} under " +
                                             "the body, {3:F3}/side in the cut-out; element {4:F3} under the pocket floor.",
                                             fitBossToPocketWallMM, fitBossFaceToPocketFloorMM, fitTowerTopToBodyMM,
                                             fitTowerToCutoutMM, fitElementToPocketFloorMM);
            _dipFitOk = dipFitStatus.StartsWith("OK");
        }
        else dipFitStatus = "(MarketDIP only)";

        // scene heights and lens faces for the shader
        _lensCenterRel = 0.5f * (v1 + v2);
        _frontPPRel = (float)h1;
        _rearPPRel = (float)h2;
        _focusRel = surfaceInFocusMM;
        _apexBotRel = v1;
        _apexTopRel = v2;
        _flangeBotRel = holderBottomHeightMM;
        _flangeTopRel = holderTopHeightMM;
        _c1 = 1.0f / Mathf.Max((float)r1, 1e-4f);
        _c2 = 1.0f / Mathf.Max((float)(-r2), 1e-4f);
        _k1 = k1;
        _k2 = k2;
        _ap1 = ap1;
        _ap2 = ap2;
        _lensRadiusOut = Mathf.Max(_ap1, _ap2);
        _lensIndexUsed = n;
        _sampleRel = stopH - 1e-4f;                           // just under the stop: every sensor ray tries the hole
        _sampleRadius = stopD * 0.5f * 1.001f;
        _floorThickUsed = stopT;

        // vignetting (straight lines from the top face plane to the die, through the cover faces)
        float halfX = Mathf.Max(sensorSize.x, 0.001f) * 0.5f, halfZ = Mathf.Max(sensorSize.y, 0.001f) * 0.5f;
        Vector4 vigKeyA = new Vector4(v2, _ap2, pinholeDiameterMM, sensorToSurfaceMM);
        Vector4 vigKeyB = new Vector4(floorUndersideHeightMM, floorTopHeightMM, glassBottomHeightMM, chipGlassIndex);
        Vector4 vigKeyC = new Vector4(halfX, halfZ, chipGlassToWaferMM, 1.0f);
        if (vigKeyA != _vigKeyA || vigKeyB != _vigKeyB || vigKeyC != _vigKeyC)
        {
            _vigKeyA = vigKeyA; _vigKeyB = vigKeyB; _vigKeyC = vigKeyC;
            lightAtHalfwayPct = PinholeLightPct(new Vector2(halfX * 0.5f, 0.0f), v2, _ap2);
            lightAtEdgePct = PinholeLightPct(new Vector2(halfX, 0.0f), v2, _ap2);
            lightAtCornerPct = PinholeLightPct(new Vector2(halfX, halfZ), v2, _ap2);
        }
        float hFeel = Mathf.Max(zImg - stopH, 1e-4f);
        float cEdge = hFeel * hFeel / (hFeel * hFeel + halfX * halfX);
        float cCorner = hFeel * hFeel / (hFeel * hFeel + halfX * halfX + halfZ * halfZ);
        naturalFalloffEdgePct = cEdge * cEdge * 100.0f;
        naturalFalloffCornerPct = cCorner * cCorner * 100.0f;

        float topSag = _ap2 <= 0.0f ? 0.0f : ConicSagCs(_ap2, _c2, _k2);
        float botSag = ConicSagCs(_ap1, _c1, _k1);
        string stackName = dip ? "Market DIP (PAW3212DB)" : "Market (PAW3220LU)";
        if (solveNow && !solved) lensStatus = "Auto Solve Faces failed for these heights: change the positions or the index.";
        else if (v1 <= 0.0f) lensStatus = "The lens touches the surface: raise Lens Bottom Apex.";
        else if (dip && v1 < lensRefPlaneMM) lensStatus = "DIP: the lens bottom is below the lens seat (2.40): raise DIP Lens Bottom Apex.";
        else if (v1 + botSag > flange.x + 0.01f || v2 - topSag < flange.y - 0.01f)
            lensStatus = "The lens faces do not reach the flange planes: check diameters, conics and flange heights.";
        else if (stopH <= v2) lensStatus = "The aperture is inside the lens: raise it (Stop Height / DIP lid).";
        else if (floorToChipAirMM < 0.0f) lensStatus = "The aperture plate reaches into the chip: lower the stop or the plate thickness.";
        else if (Mathf.Abs(focusErrorMM) > 0.02f)
            lensStatus = string.Format("{0}: out of focus by {1:F3} mm at the die. Turn on Auto Solve Faces or change the faces.", stackName, focusErrorMM);
        else lensStatus = string.Format("OK - {0}, sharp, M = {1:F3}, field {2:F3} mm.", stackName, magnificationResult, fieldOfViewMM.x);
        if (dip && !_dipFitOk) lensStatus = "FIT - " + dipFitStatus;   // 31_0: a chip/lens clash overrides the optics status
    }

    private static float ConicSagCs(float r, float cv, float k)
    {
        float q = 1.0f - (1.0f + k) * cv * cv * r * r;
        return cv * r * r / (1.0f + Mathf.Sqrt(Mathf.Max(q, 0.0f)));
    }

    // 16_0: LED placement and checks. All values are relative to the paper spot under the lens (0, 0, 0),
    // with Y = height above the paper. The LED sits on the +Z side and aims at the spot.
    private void UpdateLedDesign()
    {
        float h = Mathf.Max(ledWindowHeightMM, 0.05f);
        float ang = Mathf.Clamp(ledAngleDeg, 1.0f, 89.0f) * Mathf.Deg2Rad;
        float D = h / Mathf.Tan(ang);
        _ledWindowRel = new Vector3(0.0f, h, D);
        _ledAim = (-_ledWindowRel).normalized;                    // window normal, toward the spot
        _ledAxisL = Vector3.right;                                // body length lies sideways
        _ledAxisW = Vector3.Cross(_ledAim, _ledAxisL).normalized; // body width
        ledDistanceFromAxisMM = D;
        ledToSpotMM = _ledWindowRel.magnitude;

        // body corners: front face (window) at depth 0, back face at depth -height
        Vector3 size = new Vector3(Mathf.Max(ledBodySizeMM.x, 0.01f), Mathf.Max(ledBodySizeMM.y, 0.01f), Mathf.Max(ledBodySizeMM.z, 0.01f));
        float minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue, maxX = 0.0f;
        for (int i = 0; i < 8; i++)
        {
            float sl = ((i & 1) == 0 ? -0.5f : 0.5f) * size.x;
            float sw = ((i & 2) == 0 ? -0.5f : 0.5f) * size.y;
            float depth = (i & 4) == 0 ? 0.0f : -size.z;
            Vector3 p = _ledWindowRel + _ledAxisL * sl + _ledAxisW * sw + _ledAim * depth;
            minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            maxX = Mathf.Max(maxX, Mathf.Abs(p.x));
        }
        ledLowestPointMM = minY;
        ledHighestPointMM = maxY;
        ledNearestZMM = minZ;
        ledFarthestZMM = maxZ;

        // light angle at the patch edges (the patch the sensor sees, along Z)
        float fx = fieldOfViewMM.x * 0.5f, fz = fieldOfViewMM.y * 0.5f;
        angleAtNearEdgeDeg = Mathf.Atan2(h, D - fz) * Mathf.Rad2Deg;
        angleAtFarEdgeDeg = Mathf.Atan2(h, D + fz) * Mathf.Rad2Deg;

        // beam pattern: cos^m, half strength at half the beam angle
        float halfBeam = Mathf.Clamp(ledBeamAngleDeg, 10.0f, 170.0f) * 0.5f * Mathf.Deg2Rad;
        beamPower = Mathf.Log(0.5f) / Mathf.Log(Mathf.Cos(halfBeam));
        float minBeam = 1.0f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? -fx : fx, 0.0f, (i & 2) == 0 ? -fz : fz);
            float c = Mathf.Max(Vector3.Dot((corner - _ledWindowRel).normalized, _ledAim), 0.0f);
            minBeam = Mathf.Min(minBeam, Mathf.Pow(c, beamPower));
        }
        beamAtPatchCornersPct = minBeam * 100.0f;

        // light shield = the housing wall on the LED side, from its inner face to its outer face
        float wall = Mathf.Max(housingWallMM, 0.01f);
        float zOuter = housingOutsideSizeMM.y * 0.5f - sensorOffsetMM.y;   // 23_0: the housing follows the chip, off the axis
        float zInner = zOuter - wall;
        usefulLightAtShieldMM = float.MinValue;
        foreach (float zp in new float[] { -fz, fz })             // LED -> patch edges (the highest rays)
            foreach (float zw in new float[] { zInner, zOuter })
                usefulLightAtShieldMM = Mathf.Max(usefulLightAtShieldMM, h * (zw - zp) / Mathf.Max(D - zp, 1e-4f));
        fogLightAtShieldMM = float.MaxValue;                      // LED -> lowest point of the lens
        foreach (float zw in new float[] { zInner, zOuter })
            fogLightAtShieldMM = Mathf.Min(fogLightAtShieldMM, gapMM + (h - gapMM) * zw / Mathf.Max(D, 1e-4f));
        float shield = Mathf.Max(shieldBottomHeightMM, 0.0f);
        bool hasSkirt = shield < floorUndersideHeightMM;
        shieldPassesUsefulLight = usefulLightAtShieldMM < shield;
        shieldBlocksFogLight = hasSkirt && fogLightAtShieldMM >= shield;

        // whole mouse fit (mouse centered on the sensor axis)
        float halfLimX = mouseSizeLimitMM.x * 0.5f, halfLimZ = mouseSizeLimitMM.y * 0.5f;
        mouseHighestPointMM = Mathf.Max(ledHighestPointMM, surfaceToChipTopMM);
        bool ledInside = maxX <= halfLimX && maxZ <= halfLimZ;
        bool housingInside = housingOutsideSizeMM.x * 0.5f + Mathf.Abs(sensorOffsetMM.x) <= halfLimX
                          && housingOutsideSizeMM.y * 0.5f + Mathf.Abs(sensorOffsetMM.y) <= halfLimZ;   // 23_0
        fitsInMouse = ledInside && housingInside && mouseHighestPointMM <= mouseHeightLimitMM && ledLowestPointMM > 0.0f;

        if (ledLowestPointMM <= surfaceHeightMaxMM) ledStatus = "The LED touches the paper: raise LED Window Height.";
        else if (ledNearestZMM <= zOuter) ledStatus = "The LED runs into the housing: lower LED Angle or raise LED Window Height.";
        else if (ledHighestPointMM > mouseHeightLimitMM) ledStatus = "The LED is over the mouse height limit: lower LED Window Height.";
        else if (!ledInside) ledStatus = "The LED is outside the mouse size limit: raise LED Angle or lower LED Window Height.";
        else if (!fitsInMouse) ledStatus = "The chip or housing does not fit the mouse size limit.";
        else if (!shieldPassesUsefulLight) ledStatus = "The shield blocks the useful light: raise Shield Bottom Height.";
        else if (!shieldBlocksFogLight) ledStatus = "The shield does not block the direct LED-to-lens light: lower Shield Bottom Height.";
        else ledStatus = "OK - LED fits, aimed at the patch, shield blocks the direct light.";
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        int width = source.width;
        int height = source.height;

        // 32_0: the Physical look renders at lookRenderScale of the Game view size; the blit upscales it
        float scale = (lookMode == LookMode.Physical) ? lookRenderScale : 1.0f;
        int bw = Mathf.Max(32, Mathf.RoundToInt(width * scale));
        int bh = Mathf.Max(32, Mathf.RoundToInt(height * scale));
        EnsureBuffersCreated(bw, bh);
        EnsureSensorImage();
        UpdateLensDesign();
        EnsureSurface();
        UpdateLedDesign();   // after EnsureSurface: the touch check uses the surface's highest point
        EnsureMarks();       // 20_0

        Vector2 mousePos = ComputeMousePosition(Time.time);
        bool mouseMoved = !_hasLastMousePos || (mousePos - _lastMousePos).sqrMagnitude > 1e-12f;
        _lastMousePos = mousePos;
        _hasLastMousePos = true;

        if (mouseMoved)
        {
            _currentSample = 0;
            _sensorSample = 0;
        }

        if (transform.hasChanged)
        {
            _currentSample = 0;
            transform.hasChanged = false;
        }

        _currentSample++;
        _sensorSample++;

        float surfaceRefY = patchCenter.y;   // the surface's mean height is patchCenter.y
        float sensorY = surfaceRefY + sensorToSurfaceMM;   // 11_0: = surface + 2a
        float opticalSensorY = sensorY - _glassShift;        // 23_0: where the die would be without the glass
        // 31_0: every height comes from the preset (30_0 design or market stack), relative to the surface
        float lensY = surfaceRefY + _lensCenterRel;
        float focusPlaneY = surfaceRefY + _focusRel;                // the plane that is sharp on the die
        float rearPlaneY = surfaceRefY + _rearPPRel;                // lens point on the sensor side
        float frontPlaneY = surfaceRefY + _frontPPRel;              // lens point on the surface side
        float sensorToLensCenter = opticalSensorY - lensY;
        float lensCenterToFocus = lensY - focusPlaneY;

        // 12_0 housing: floor underside (30_0: on the lens top; market: the aperture stop), size around the chip.
        float housingBottomY = surfaceRefY + floorUndersideHeightMM;
        bool dip = preset == Preset.MarketDIP;
        // 31_0: direct box size. MarketDIP: it sizes the black chip body; other presets: the housing box itself.
        bool directBox = useDirectHousingSize && !dip;
        float housingHalfW = (directBox ? housingBoxSizeMM.x : housingOutsideSizeMM.x) * 0.5f;
        float housingHalfD = (directBox ? housingBoxSizeMM.y : housingOutsideSizeMM.y) * 0.5f;
        float housingH = directBox ? housingBoxHeightMM : housingHeightMM;
        Vector2 dipBodySize = useDirectHousingSize ? housingBoxSizeMM : dipBodySizeMM;
        float dipBodyH = useDirectHousingSize ? housingBoxHeightMM : dipBodyHeightMM;
        float housingWall = Mathf.Min(Mathf.Max(_housingWallUsed, 0.01f), Mathf.Min(housingHalfW, housingHalfD) * 0.9f);   // 31_0

        UpdateLookKernel();   // 32_0
        int kernelMain = (lookMode == LookMode.Physical && _lookKernel >= 0) ? _lookKernel : hybridShader.FindKernel("CSMain");   // 32_0: CSMain if CSLook is missing
        int nSub = (int)subSamplesPerSide;                                      // 22_0
        int kernelSensor = hybridShader.FindKernel("CSSensor" + nSub);

        // --- Uniform Bindings ---
        hybridShader.SetFloat("_Time", Time.time);
        hybridShader.SetInt("_SampleIndex", _currentSample);
        // 16_0 LED: window center in the scene, moving with the mouse
        Vector3 spotMM = new Vector3(mousePos.x, surfaceRefY, mousePos.y);   // paper spot under the lens
        Vector3 lightPosition = spotMM + _ledWindowRel;
        Vector3 ledSize = new Vector3(Mathf.Max(ledBodySizeMM.x, 0.01f), Mathf.Max(ledBodySizeMM.y, 0.01f), Mathf.Max(ledBodySizeMM.z, 0.01f));
        hybridShader.SetVector("_LightPosition", new Vector4(lightPosition.x * MmToUnit, lightPosition.y * MmToUnit, lightPosition.z * MmToUnit, 1.0f));
        hybridShader.SetFloat("_LightIntensity", lightIntensity);
        hybridShader.SetVector("_LedAim", _ledAim);
        hybridShader.SetVector("_LedAxisL", _ledAxisL);
        hybridShader.SetVector("_LedAxisW", _ledAxisW);
        hybridShader.SetVector("_LedHalf", new Vector4(ledSize.x * 0.5f, ledSize.z * 0.5f, ledSize.y * 0.5f, 0.0f) * MmToUnit);   // x = length, y = along the aim, z = width
        hybridShader.SetFloat("_LedBase", Mathf.Min(Mathf.Max(ledBaseMM, 0.0f), ledSize.z) * MmToUnit);
        hybridShader.SetFloat("_LedWindowRadius", Mathf.Max(ledWindowRadiusMM, 0.01f) * MmToUnit);
        hybridShader.SetFloat("_LedBeamPower", Mathf.Max(beamPower, 0.01f));
        hybridShader.SetFloat("_IntensityClamp", intensityClamp);

        int cellsX = Mathf.Clamp(gridCells.x, 1, 256);
        int cellsY = Mathf.Clamp(gridCells.y, 1, 256);
        hybridShader.SetVector("_SensorCenter", new Vector4(mousePos.x * MmToUnit, sensorY * MmToUnit, mousePos.y * MmToUnit, 0.0f));
        hybridShader.SetVector("_SensorHalfSize", new Vector4(Mathf.Max(sensorSize.x, 0.001f) * 0.5f * MmToUnit, Mathf.Max(sensorSize.y, 0.001f) * 0.5f * MmToUnit, 0, 0));
        hybridShader.SetVector("_SensorGridCells", new Vector4(cellsX, cellsY, 0, 0));
        hybridShader.SetFloat("_SensorLineWidth", gridLineWidth);
        hybridShader.SetFloat("_SensorBorderWidth", borderWidth);
        hybridShader.SetVector("_SensorColor", ColorToVector(sensorColor));
        hybridShader.SetVector("_SensorGridColor", ColorToVector(gridLineColor));
        hybridShader.SetVector("_SensorBorderColor", ColorToVector(borderColor));

        // 23_0: the chip (and the housing and holder around it) sits off the lens axis; the pinhole stays on the axis
        Vector2 chipXZ = mousePos + _housingOffset;   // 31_0: Market / 30_0 = chip center; MarketDIP = lid center (on the axis)
        hybridShader.SetVector("_PinholeXZ", new Vector4(mousePos.x * MmToUnit, mousePos.y * MmToUnit, 0.0f, 0.0f));
        hybridShader.SetVector("_HousingCenter", new Vector4(chipXZ.x * MmToUnit, housingBottomY * MmToUnit, chipXZ.y * MmToUnit, 0.0f));
        hybridShader.SetVector("_HousingSize", new Vector4(housingHalfW * MmToUnit, Mathf.Max(housingH, 0.1f) * MmToUnit, housingHalfD * MmToUnit, 0.0f));
        hybridShader.SetFloat("_HousingWall", housingWall * MmToUnit);
        hybridShader.SetFloat("_HousingFloor", _floorThickUsed * MmToUnit);   // 12_0, 31_0: market = cover plate at the stop
        hybridShader.SetFloat("_PinholeRadius", Mathf.Max(pinholeDiameterMM, 0.01f) * 0.5f * MmToUnit);
        // 16_0 light shield: the walls reach down to this height (never higher than the floor underside)
        // 31_0: MarketDIP has no skirt below the lid
        // 31_0: no skirt in MarketDIP or with the direct box size: the box is exactly as tall as typed
        float wallBottomY = (dip || directBox) ? housingBottomY : Mathf.Min(surfaceRefY + Mathf.Max(shieldBottomHeightMM, 0.0f), housingBottomY);
        hybridShader.SetFloat("_HousingWallBottom", wallBottomY * MmToUnit);
        // 31_0: MarketDIP solid black body above the lid, and the 8 pins (drawing only)
        Vector2 bodyXZ = mousePos + dipBodyOffsetMM;
        float bodyBottomY = surfaceRefY + dipBodyBottomMM;
        hybridShader.SetFloat("_DipOn", dip ? 1.0f : 0.0f);
        hybridShader.SetVector("_DipBodyMin", new Vector4(bodyXZ.x - dipBodySize.x * 0.5f, bodyBottomY, bodyXZ.y - dipBodySize.y * 0.5f, 0.0f) * MmToUnit);
        hybridShader.SetVector("_DipBodyMax", new Vector4(bodyXZ.x + dipBodySize.x * 0.5f, bodyBottomY + dipBodyH, bodyXZ.y + dipBodySize.y * 0.5f, 0.0f) * MmToUnit);
        // pins: rows at Z +-6.17 (tip centers); X from the optical axis: one row -3 -1 +1 +3, the other -2 0 +2 +4 (Fig. 7)
        Vector4[] pins = new Vector4[8];
        for (int i = 0; i < 4; i++)
        {
            pins[i]     = new Vector4((mousePos.x - 3.0f + 2.0f * i) * MmToUnit, (mousePos.y + 6.30f) * MmToUnit, 0, 0);   // 12.60 tip span (datasheet)
            pins[i + 4] = new Vector4((mousePos.x - 2.0f + 2.0f * i) * MmToUnit, (mousePos.y - 6.30f) * MmToUnit, 0, 0);
        }
        hybridShader.SetVectorArray("_DipPins", pins);
        hybridShader.SetFloat("_DipPinsOn", dip && showDipPins ? 1.0f : 0.0f);
        // pin: leaves the body 1.0 below its top, runs out to the tip, then down; total length below the exit 5.15 (Fig. 6)
        hybridShader.SetVector("_DipPinY", new Vector4(bodyBottomY + dipBodyH - 1.0f - 5.15f, bodyBottomY + dipBodyH - 1.0f, 0, 0) * MmToUnit);
        hybridShader.SetVector("_DipBodyHalfZ", new Vector4(dipBodySize.y * 0.5f, 0, 0, 0) * MmToUnit);
        // 17_0 lens holder plate: inside of the walls, from the lens edge bottom up to the floor underside
        float holderBottomY = surfaceRefY + holderBottomHeightMM;   // 31_0: 30_0 = lens edge bottom, market = flange bottom
        float holderHalfH = Mathf.Max(holderTopHeightMM - holderBottomHeightMM, 0.0f) * 0.5f;
        hybridShader.SetVector("_HolderCenter", new Vector4(chipXZ.x * MmToUnit, (holderBottomY + holderHalfH) * MmToUnit, chipXZ.y * MmToUnit, 0.0f));
        // 23_0 chip glass: chip body footprint, from the glass bottom up to the die
        float tGl = Mathf.Max(dieHeightMM - glassBottomHeightMM, 0.0f);   // 31_0: 0 for MarketDIP (no glass)
        float glassBottomY = sensorY - tGl;
        hybridShader.SetFloat("_GlassBottomY", glassBottomY * MmToUnit);
        hybridShader.SetFloat("_GlassIndex", Mathf.Max(chipGlassIndex, 1.0f));
        hybridShader.SetFloat("_GlassShift", focusShiftMM * MmToUnit);
        hybridShader.SetVector("_ChipGlassCenter", new Vector4(chipXZ.x * MmToUnit, (glassBottomY + tGl * 0.5f) * MmToUnit, chipXZ.y * MmToUnit, 0.0f));
        // 25_0 silicon die (main view): chip footprint, from just above the die face up to the chip top
        float dieTopY = dip ? Mathf.Max(bodyBottomY, sensorY + 0.01f)            // 31_0: DIP die block up to the body
                            : sensorY + Mathf.Max(chipHeightMM - chipGlassToWaferMM, 0.01f);
        float dieBottomY = sensorY + 0.002f;   // 29_0: drawing only - 2 x the hit tolerance above the sensor, so the die box never
                                               // ties with the sensor (flicker). The glass top still lands on the die (28_0).
        hybridShader.SetVector("_ChipDieCenter", new Vector4(chipXZ.x * MmToUnit, (dieBottomY + dieTopY) * 0.5f * MmToUnit, chipXZ.y * MmToUnit, 0.0f));
        // 31_0: DIP die block = sensor footprint (+0.1) inside the lid; otherwise the chip body footprint
        float dieW = dip ? sensorSize.x + 0.2f : Mathf.Max(chipBodyWidthMM, 0.1f);
        float dieD = dip ? sensorSize.y + 0.2f : Mathf.Max(chipBodyDepthMM, 0.1f);
        hybridShader.SetVector("_ChipDieHalf", new Vector4(dieW * 0.5f * MmToUnit, (dieTopY - dieBottomY) * 0.5f * MmToUnit, dieD * 0.5f * MmToUnit, 0.0f));
        hybridShader.SetVector("_ChipGlassHalf", tGl <= 0.0f ? Vector4.zero   // 31_0: no glass block when there is no glass
            : new Vector4(dieW * 0.5f * MmToUnit, tGl * 0.5f * MmToUnit, dieD * 0.5f * MmToUnit, 0.0f));
        // 31_0: holder = flange plate (OurDesign30 / Market). MarketDIP draws the lens body v3 instead (_LB* below).
        Vector2 holderHalf = dip ? dipLensTowerSizeMM * 0.5f
                                 : new Vector2(Mathf.Max(housingHalfW - housingWall, 0.0f), Mathf.Max(housingHalfD - housingWall, 0.0f));
        hybridShader.SetVector("_HolderHalfSize", new Vector4(holderHalf.x * MmToUnit, holderHalfH * MmToUnit, holderHalf.y * MmToUnit, 0.0f));

        // 31_0 blueprint v3, MarketDIP: round chamfered boss under the body (physics + view), lens body (view only).
        // Heights in mm above the surface, sent in scene units. Both are centered on the optical axis.
        {
            float face = surfaceRefY + floorUndersideHeightMM;                        // boss face 6.03 (aperture)
            float top = surfaceRefY + dipBodyBottomMM;                                // boss top = body bottom 7.45
            float rTop = Mathf.Max(dipLidDiameterMM, 0.1f) * 0.5f;                    // 2.785
            float rFace = Mathf.Clamp(dipBossFaceDiameterMM * 0.5f, 0.05f, rTop);     // 2.275
            float chamferTop = Mathf.Min(face + (rTop - rFace), top);                 // 45° chamfer ends at 6.54
            float rAp = Mathf.Max(dipApertureDiameterMM, 0.01f) * 0.5f;
            float plateTop = Mathf.Min(face + Mathf.Max(dipAperturePlateMM, 0.005f), top - 0.01f);
            float rCav = Mathf.Clamp(dipBossCavityDiameterMM * 0.5f, rAp + 0.01f, rFace);
            hybridShader.SetVector("_DipBoss0", new Vector4(mousePos.x, face, mousePos.y, top) * MmToUnit);
            hybridShader.SetVector("_DipBoss1", new Vector4(rTop, rFace, chamferTop, rAp) * MmToUnit);
            hybridShader.SetVector("_DipBoss2", new Vector4(plateTop, rCav, 0.0f, 0.0f) * MmToUnit);

            float seat = surfaceRefY + lensRefPlaneMM;                                // 2.40
            float flangeTop = seat + Mathf.Max(dipLensFlangeThicknessMM, 0.01f);      // 2.93
            float towerTop = top - Mathf.Max(dipLensTopGapMM, 0.0f);                  // 7.40
            float pocketFloor = face - Mathf.Max(dipLensPocketGapMM, 0.0f);           // 5.98
            float rBore = Mathf.Max(dipLensBoreDiameterMM * 0.5f, _lensRadiusOut);    // web from the element out to the bore
            hybridShader.SetFloat("_LensBodyOn", dip ? 1.0f : 0.0f);
            hybridShader.SetVector("_LB0", new Vector4(mousePos.x, seat, mousePos.y, flangeTop) * MmToUnit);
            hybridShader.SetVector("_LB1", new Vector4(dipLensFlangeSizeMM.x * 0.5f, dipLensFlangeSizeMM.y * 0.5f,
                                                       dipLensTowerSizeMM.x * 0.5f, dipLensTowerSizeMM.y * 0.5f) * MmToUnit);
            hybridShader.SetVector("_LB2", new Vector4(towerTop, dipLensPocketDiameterMM * 0.5f, pocketFloor, rBore) * MmToUnit);
            hybridShader.SetVector("_LB3", new Vector4(surfaceRefY + holderBottomHeightMM, surfaceRefY + holderTopHeightMM,
                                                       _lensRadiusOut, 0.0f) * MmToUnit);
        }

        hybridShader.SetVector("_RayApexTop", new Vector4(mousePos.x * MmToUnit, rearPlaneY * MmToUnit, mousePos.y * MmToUnit, 0.0f));
        hybridShader.SetVector("_RayApexBottom", new Vector4(mousePos.x * MmToUnit, frontPlaneY * MmToUnit, mousePos.y * MmToUnit, 0.0f));
        hybridShader.SetFloat("_FocusPlaneY", focusPlaneY * MmToUnit);
        // 31_0: surface offset per sensor offset = 1 / magnification (1 at 1:1)
        hybridShader.SetFloat("_SurfaceRatio", (_frontPPRel - _focusRel) / Mathf.Max(opticalSensorY - rearPlaneY, 1e-4f));
        hybridShader.SetFloat("_VectorRadius", vectorThicknessMM * MmToUnit);

        hybridShader.SetFloat("_LensY", lensY * MmToUnit);
        hybridShader.SetFloat("_LensRadius", _lensRadiusOut * MmToUnit);
        hybridShader.SetFloat("_SensorImageDist", sensorToLensCenter * MmToUnit);
        hybridShader.SetFloat("_ObjectDist", lensCenterToFocus * MmToUnit);
        hybridShader.SetFloat("_LensCurvRadius", curvatureRadiusMM * MmToUnit);
        hybridShader.SetFloat("_LensThickness", centerThicknessMM * MmToUnit);
        hybridShader.SetFloat("_LensEdge", (_flangeTopRel - _flangeBotRel) * MmToUnit);
        hybridShader.SetFloat("_LensIndex", _lensIndexUsed);
        // 31_0: general lens (two conic faces). Curvatures are per scene unit: 1/(R mm * 0.1) = (1/R) / 0.1
        hybridShader.SetFloat("_LensApexBot", (surfaceRefY + _apexBotRel) * MmToUnit);
        hybridShader.SetFloat("_LensApexTop", (surfaceRefY + _apexTopRel) * MmToUnit);
        hybridShader.SetFloat("_LensC1", _c1 / MmToUnit);
        hybridShader.SetFloat("_LensK1", _k1);
        hybridShader.SetFloat("_LensAp1", _ap1 * MmToUnit);
        hybridShader.SetFloat("_LensC2", _c2 / MmToUnit);
        hybridShader.SetFloat("_LensK2", _k2);
        hybridShader.SetFloat("_LensAp2", _ap2 * MmToUnit);
        hybridShader.SetFloat("_LensFlangeBot", (surfaceRefY + _flangeBotRel) * MmToUnit);
        hybridShader.SetFloat("_LensFlangeTop", (surfaceRefY + _flangeTopRel) * MmToUnit);
        hybridShader.SetFloat("_SampleY", (surfaceRefY + _sampleRel) * MmToUnit);
        hybridShader.SetFloat("_SampleRadius", _sampleRadius * MmToUnit);
        hybridShader.SetFloat("_UseRealLens", useRealLens ? 1.0f : 0.0f);
        hybridShader.SetFloat("_SensorOpacity", sensorOpacity);
        hybridShader.SetFloat("_SensorBlend", 1.0f / _sensorSample);
        hybridShader.SetFloat("_SensorExposure", sensorExposure);
        // 24_0 stray light
        hybridShader.SetFloat("_HousingReflectance", housingIrReflectance);
        hybridShader.SetInt("_StrayBounces", Mathf.Clamp(strayBounces, 0, 2));
        // 25_0 speed
        hybridShader.SetInt("_MainBounces", Mathf.Clamp(mainViewBounces, 1, 8));
        bool strayNow = _sensorSample <= 1 || (Time.frameCount % Mathf.Max(strayEveryNFrames, 1)) == 0;   // always on the first frame after a reset
        hybridShader.SetFloat("_StrayThisFrame", strayNow ? 1.0f : 0.0f);
        hybridShader.SetFloat("_LensGhosts", lensGhosts ? 1.0f : 0.0f);
        hybridShader.SetFloat("_NaturalFalloff", naturalFalloff ? 1.0f : 0.0f);
        hybridShader.SetInt("_SensorView", (int)sensorView);
        // 27_0: main view objects, one bit each (drawing only)
        bool[] show = { showSurface, showMarks, showGroundPlane, showLedBody, showLedGlow, showLens, showLensHolder,
                        showHousingFloor, showHousingWalls, showChipGlass, showSiliconDie, showSensorPlane, showSensorImage,
                        showSensorGrid, showArrowsUp, showArrowsDown, showAxes };
        int mask = 0;
        for (int i = 0; i < show.Length; i++) if (show[i]) mask |= 1 << i;
        hybridShader.SetInt("_ShowMask", mask);
        // 30_0 stage 7: light spread inside the paper
        hybridShader.SetFloat("_SpreadDist", (useSpread ? Mathf.Max(spreadDistanceMM, 0.0f) : 0.0f) * MmToUnit);
        spreadInPixels = (useSpread ? spreadDistanceMM : 0.0f) / Mathf.Max(desktopPixelUm * 0.001f, 1e-4f);   // 31_0: pixel seen on the surface
        hybridShader.SetFloat("_EnableLensVisuals", enableLensVisuals ? 1.0f : 0.0f); // Pass toggle to compute shader

        hybridShader.SetVector("_PatchCenter", patchCenter * MmToUnit);
        hybridShader.SetFloat("_PatchHalfSize", Mathf.Max(patchSize, 0.001f) * 0.5f * MmToUnit);
        // surface (15_0: values come from the Surface file)
        float refDist2 = (lightPosition - spotMM).sqrMagnitude * MmToUnit * MmToUnit;   // LED to the paper point on the sensor axis
        hybridShader.SetFloat("_PaperHeightMin", surfaceHeightMinMM * MmToUnit);
        hybridShader.SetFloat("_PaperHeightMax", surfaceHeightMaxMM * MmToUnit);
        hybridShader.SetFloat("_PaperTileSize", Surface_SimulationSensor_Base_1_0.TileMM * MmToUnit);
        hybridShader.SetFloat("_PaperTexel", Surface_SimulationSensor_Base_1_0.TexelMM * MmToUnit);
        hybridShader.SetFloat("_PaperReflectance", surfaceReflectance);
        hybridShader.SetFloat("_PaperRefDist2", Mathf.Max(refDist2, 1e-12f));
        hybridShader.SetTexture(kernelSensor, "_PaperHeight", _surfaceTex);
        hybridShader.SetTexture(kernelMain, "_PaperHeight", _surfaceTex);
        // 20_0 surface marks: reflectance = lerp(surface, mark, coverage)
        hybridShader.SetTexture(kernelSensor, "_MarkMap", _markTex);
        hybridShader.SetTexture(kernelMain, "_MarkMap", _markTex);
        hybridShader.SetFloat("_MarkReflectance", markReflectance);
        hybridShader.SetFloat("_MarksEnabled", marksActive ? 1.0f : 0.0f);   // 27_0: physics

        hybridShader.SetTexture(kernelSensor, "SensorImage", _sensorImage);
        // 22_0: one thread group per pixel, one thread per ray
        hybridShader.Dispatch(kernelSensor, _sensorImage.width, _sensorImage.height, 1);
        raysPerFrame = _sensorImage.width * _sensorImage.height * nSub * nSub + (strayBounces > 0 && strayNow ? _sensorImage.width * _sensorImage.height * Mathf.Max(nSub * nSub / 16, 1) : 0);   // 26_0: stray on 1 of 16 grid points

        // 24_0: read the sensor image back now and then to measure the stray light share (g = clean, b = stray)
        if (!_strayReadPending && Time.frameCount % 30 == 0)
        {
            _strayReadPending = true;
            AsyncGPUReadback.Request(_sensorImage, 0, TextureFormat.RGBAFloat, req =>
            {
                _strayReadPending = false;
                if (req.hasError) return;
                var px = req.GetData<Color>();
                double clean = 0.0, stray = 0.0;
                for (int i = 0; i < px.Length; i++) { clean += px[i].g; stray += px[i].b; }
                strayLightPct = clean + stray > 0.0 ? (float)(100.0 * stray / (clean + stray)) : 0.0f;
            });
        }

        hybridShader.SetTexture(kernelMain, "SensorImage", _sensorImage);
        hybridShader.SetTexture(kernelMain, "AccumulationBuffer", _accumulationBuffer);
        hybridShader.SetTexture(kernelMain, "Result", _targetBuffer);

        hybridShader.SetMatrix("_CameraToWorld", _camera.cameraToWorldMatrix);
        hybridShader.SetMatrix("_CameraInverseProjection", _camera.projectionMatrix.inverse);

        SetLookUniforms();   // 32_0
        int threadGroupsX = Mathf.CeilToInt(bw / 32f);
        int threadGroupsY = Mathf.CeilToInt(bh / 32f);
        // 32_0: after lookStopAfterFrames frames with nothing changing, the Physical look keeps its last picture
        bool lookConverged = lookMode == LookMode.Physical && lookStopAfterFrames > 0 && _currentSample > lookStopAfterFrames;
        if (lookConverged) lookStatus = "Physical look: converged, paused. It restarts when the view or a setting changes.";
        else hybridShader.Dispatch(kernelMain, threadGroupsX, threadGroupsY, 1);

        Graphics.Blit(_targetBuffer, destination);
    }

    private static Vector4 ColorToVector(Color c)
    {
        return new Vector4(c.r, c.g, c.b, c.a);
    }

    private void EnsureSensorImage()
    {
        int w = Mathf.Clamp(gridCells.x, 1, 256);
        int h = Mathf.Clamp(gridCells.y, 1, 256);
        if (_sensorImage == null || _sensorImage.width != w || _sensorImage.height != h)
        {
            if (_sensorImage != null) _sensorImage.Release();
            _sensorImage = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear)
            {
                enableRandomWrite = true,
                filterMode = FilterMode.Point
            };
            _sensorImage.Create();
            _sensorSample = 0;
        }
    }

    private void EnsureBuffersCreated(int width, int height)
    {
        if (_targetBuffer == null || _targetBuffer.width != width || _targetBuffer.height != height)
        {
            if (_targetBuffer != null) _targetBuffer.Release();
            _targetBuffer = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear) { enableRandomWrite = true };
            _targetBuffer.Create();
        }

        if (_accumulationBuffer == null || _accumulationBuffer.width != width || _accumulationBuffer.height != height)
        {
            if (_accumulationBuffer != null) _accumulationBuffer.Release();
            _accumulationBuffer = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear) { enableRandomWrite = true };
            _accumulationBuffer.Create();
            _currentSample = 0;
        }
    }

    private void OnDisable()
    {
        if (_targetBuffer != null) _targetBuffer.Release();
        if (_accumulationBuffer != null) _accumulationBuffer.Release();
        if (_sensorImage != null) _sensorImage.Release();
        if (_defaultSurface != null) { Destroy(_defaultSurface); _defaultSurface = null; }
        if (_markTex != null) { DestroyImmediate(_markTex); _markTex = null; }
        _marksDirty = true;
    }
}