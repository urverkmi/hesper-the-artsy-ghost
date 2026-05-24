using UnityEngine;

public static class HesperConfig
{
    // Offset FROM the QR code center TO the painting center, measured in the QR
    // code's local plane (the flat face of the wall).
    //
    //   PaintingOffsetRight : meters along the QR's local +right axis
    //                         (negative = painting center is to the LEFT of the QR).
    //   PaintingOffsetUp    : meters along the QR's local +up axis
    //                         (negative = painting center is BELOW the QR).
    //
    // Current calibration: 4x4 cm QR sticker placed diagonally off the upper-
    // right corner of a 24x28 cm painting. QR center is 14.5 cm right of and 12.5 cm
    // above the painting center, so the inverse offset is (-0.145, -0.125).
    // TODO: re-measure and update if the QR sticker is repositioned.
    public const float PaintingOffsetRight = -0.145f;
    public const float PaintingOffsetUp    = -0.125f;

    // How long a QR code must be seen continuously before we lock in a pose.
    public const float StableDetectionSeconds = 1.0f;
}
