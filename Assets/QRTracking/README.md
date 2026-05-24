# QR Tracking for Hesper

Replaces the old controller-based artwork placement with an automatic QR code
detection pipeline using the Meta Quest **Passthrough Camera API (PCA)** and
the **ZXing.Net** decoder. Adapted from the `QRCodeTracking` sample in
[QuestCameraKit](https://github.com/xrdevrob/QuestCameraKit).

## Files in this folder

| File | Purpose |
| --- | --- |
| `QrCodeScanner.cs` | Pulls a frame from `PassthroughCameraAccess`, downsamples on the GPU, decodes QR codes with ZXing. Copied verbatim from QuestCameraKit. |
| `Resources/Downsample.compute` | Compute shader that converts the passthrough camera feed to a grayscale texture at a smaller resolution before decoding. |
| `Editor/ZXingDefineSymbolChecker.cs` | Auto-adds/removes the `ZXING_ENABLED` scripting define depending on whether the ZXing.Net DLL is in the project. |
| `HesperConfig.cs` | Single source of truth for offset constants and stability timing. Tune the numbers here. |
| `QRArtworkTracker.cs` | Runs the scanner each frame, waits for a stable detection, computes the **painting's** world pose from the QR pose + offsets, and exposes `GetPaintingPose(...)`. |
| `QRDebugOverlay.cs` | On-headset IMGUI HUD showing `QR: searching... / detected / locked` during demos. |

The rest of the experience (`Hesper`, `WispEffect`, `HesperController`,
`ProximityManager`, `ContactPoint`, `ControllerSelect`, `AnnotationManager`,
`ResetManager`) is untouched — `ArtworkAnchor.cs` is the only bridge between
the old flow and the new detection, and it still calls `PlaceAtArtwork(center,
normal)` with the same arguments as before.

## One-time setup

### 1. Install ZXing.Net

The ZXing.Net DLL is **not** committed here. Install it one of two ways:

1. **NuGet for Unity** (recommended, matches the QuestCameraKit reference):
   - Window → Package Manager → + → "Add package from git URL..." →
     `https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity`
   - `NuGet → Manage NuGet Packages` → search `ZXing.Net` → install `0.16.11`.
2. **Manual**: download `zxing.unity.dll` (or `ZXing.Net.dll` compatible with
   .NET Standard 2.1) and drop it into `Assets/Plugins/`.

When the DLL is found, the editor script adds the `ZXING_ENABLED` scripting
define automatically and the tracker code becomes active. You can force a
refresh via `Tools → Update ZXing Define Symbol`.

### 2. Unity Project Settings / OVRManager

In the `SampleScene`, on the **OVRCameraRig → OVRManager** component:

- **Passthrough Support**: `Required`
- **Anchor Support**: `Enabled`
- **Scene Support**: `Required` (needed for `EnvironmentRaycastManager` to hit
  wall geometry)
- **Insight Passthrough Enabled on Startup**: `✓`

Under `Meta → Tools → Project Setup Tool`, apply any recommended fixes for
Passthrough / MR Utility Kit / OpenXR. The All-in-One SDK (`com.meta.xr.sdk.all`)
already bundles MRUK, which provides the `PassthroughCameraAccess` and
`EnvironmentRaycastManager` components.

### 3. Scene wiring

Create a new GameObject called `QRTracker` and add these components (in this
order):

1. `PassthroughCameraAccess` (from Meta.XR, provided by MRUK)
2. `EnvironmentRaycastManager` (from Meta.XR, provided by MRUK)
3. `QrCodeScanner`
4. `QRArtworkTracker`

On the existing `ArtworkAnchor` GameObject, drag the `QRTracker` object into
the `Qr Tracker` slot (it will also auto-find via
`FindObjectOfType<QRArtworkTracker>()` if left empty).

For the HUD, add an empty `QRDebugOverlay` GameObject and drag the same
`QRTracker` into its `Tracker` slot.

### 4. Android manifest

Already updated in `Assets/Plugins/Android/AndroidManifest.xml`. The PCA-critical
entry is:

```xml
<uses-permission android:name="horizonos.permission.HEADSET_CAMERA" />
```

The scene-permission / anchor-api / passthrough feature entries were already
present. No further manual edits should be needed after switching SDK versions,
but if Unity regenerates the manifest, verify `horizonos.permission.HEADSET_CAMERA`
is still present.

## Tuning the QR-to-painting offset

The physical QR code does not sit *on* the painting — it's a sticker next to
or on top of it, which means the detected QR pose is offset from the painting
center. Two numbers describe that offset in the wall plane:

```
paintingOffsetRight : meters along the QR's local +right axis
paintingOffsetUp    : meters along the QR's local +up axis
```

Negative `right` means the painting center is to the **left** of the QR, and
negative `up` means it is **below** the QR.

The current calibration (`-0.14`, `-0.26`) is for a **4×4 cm** QR sticker
placed diagonally off the upper-right corner of the **24×28 cm** painting
(QR center 14 cm right of and 26 cm above the painting center). To change
them:

1. **Preferred / single place**: edit the constants at the top of
   `HesperConfig.cs`. New scene objects created after the change will use the
   new defaults.
2. **Per-instance override**: select the `QRTracker` GameObject and edit
   `Painting Offset Right` / `Painting Offset Up` in the Inspector.

Tip: measure with a ruler once, then sanity-check at runtime with the debug
overlay — Hesper should appear centered in front of the painting, not shifted.

## Verifying QR detection works

1. Build & deploy the APK to a Quest 3 (PCA does **not** run in the Editor or
   XR Simulator).
2. On first launch, accept the system prompt for
   `horizonos.permission.HEADSET_CAMERA`. If you miss it, uninstall and
   reinstall the APK to get the prompt again.
3. Look at the QR code. The HUD should progress:
   - `QR: searching...` (white) — no QR seen yet
   - `QR: detected (...) — stabilizing...` (yellow) — seen for < 1 second
   - `QR: locked (...)` (green) — pose committed, painting is now anchored
4. Hesper and the three contact points should spawn on/around the painting.
5. Scanning stops after lock to save ~5 FPS of GPU/CPU work per frame.

### Troubleshooting

- **Stays in "searching" forever**:
  - Permission not granted. Reinstall APK.
  - Scene doesn't have a `PassthroughCameraAccess` + `QrCodeScanner`. Rewire.
  - `ZXING_ENABLED` define missing. Run `Tools → Update ZXing Define Symbol`.
- **Sticks on "detected — stabilizing..."**:
  - QR payload doesn't match `expectedPayload` on the tracker. Either clear
    that field (accepts any QR) or set it to the string encoded in your QR.
- **Painting pose looks rotated 90°/180°**:
  - QR corners are read in a specific order by ZXing. If the QR sticker is
    rotated on the wall, physically rotate it instead of changing the code
    so the offset semantics (right/up) stay consistent.
- **Painting is close but off by a few cm**:
  - Measure the offset again and edit `HesperConfig.cs`, or tune per-instance
    in the Inspector.
