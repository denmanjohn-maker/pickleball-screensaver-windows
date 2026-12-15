namespace Pickleball.Core;

/// <summary>
/// Decides when mouse movement should end the screensaver. Windows sends a mouse-move message
/// as soon as a window appears, and a desk bump or an optical mouse's jitter moves the pointer
/// by a pixel or two, so the first position is only remembered and the pointer has to travel
/// past <see cref="Threshold"/> device-independent pixels from it.
/// </summary>
public sealed class InputExitGate
{
    /// <summary>The default distance, in device-independent pixels.</summary>
    public const double DefaultThreshold = 10;

    private double? originX;
    private double? originY;

    public InputExitGate(double threshold = DefaultThreshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(threshold);
        Threshold = threshold;
    }

    public double Threshold { get; }

    /// <summary>
    /// Reports a pointer position in screen coordinates, in device-independent pixels, so the same
    /// physical distance counts on monitors of different DPI. Returns true once the pointer has
    /// moved far enough to exit.
    /// </summary>
    public bool ShouldExitOnMove(double x, double y)
    {
        if (originX is not { } ox || originY is not { } oy)
        {
            originX = x;
            originY = y;
            return false;
        }

        var dx = x - ox;
        var dy = y - oy;
        return dx * dx + dy * dy > Threshold * Threshold;
    }
}
