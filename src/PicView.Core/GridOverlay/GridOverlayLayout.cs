using PicView.Core.Config;

namespace PicView.Core.GridOverlay;

/// <summary>
/// Screen-space line coordinates to draw within a single image's destination rectangle.
/// </summary>
public readonly record struct GridLineSet(double[] VerticalX, double[] HorizontalY);

/// <summary>
/// Notifies attached image controls whenever any grid overlay setting changes.
/// </summary>
public static class GridOverlayNotifier
{
    public static event Action? Changed;

    public static void NotifyChanged() => Changed?.Invoke();
}

/// <summary>
/// Pure geometry and normalization helpers for the image-scoped grid overlay.
/// </summary>
public static class GridOverlayLayout
{
    public const int MinSpacingPx = 4;
    public const int MaxSpacingPx = 2000;
    public const int DefaultSpacingPx = 120;

    public const int MinDivisions = 2;
    public const int MaxDivisions = 100;
    public const int DefaultDivisions = 10;

    public const int MinOpacity = 10;
    public const int MaxOpacity = 100;
    public const int DefaultOpacity = 35;

    public const string DefaultColor = "#00ff00";

    /// <summary>
    /// Minimum visible spacing in screen pixels below which lines would obscure the image.
    /// </summary>
    public const double MinScreenStepPx = 3.0;

    public static readonly string[] ColorPresets =
    [
        "#00ff00",
        "#00ffff",
        "#ff00ff",
        "#ffffff",
        "#ffff00"
    ];

    public static int ClampSpacingPx(int value) => Math.Clamp(value, MinSpacingPx, MaxSpacingPx);

    public static int ClampDivisions(int value) => Math.Clamp(value, MinDivisions, MaxDivisions);

    public static int ClampOpacity(int value) => Math.Clamp(value, MinOpacity, MaxOpacity);

    public static string NormalizeColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            return DefaultColor;
        }

        var trimmed = color.Trim();
        foreach (var preset in ColorPresets)
        {
            if (string.Equals(preset, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return preset;
            }
        }

        return DefaultColor;
    }

    public static int ColorIndexOf(string? color)
    {
        var normalized = NormalizeColor(color);
        for (var i = 0; i < ColorPresets.Length; i++)
        {
            if (string.Equals(ColorPresets[i], normalized, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return 0;
    }

    public static string ColorAt(int index) =>
        index >= 0 && index < ColorPresets.Length ? ColorPresets[index] : DefaultColor;

    public static GridOverlaySettings Normalize(GridOverlaySettings? existing)
    {
        var settings = existing ?? new GridOverlaySettings();
        if (!Enum.IsDefined(settings.Mode))
        {
            settings.Mode = GridOverlayMode.SpacingPx;
        }

        if (!Enum.IsDefined(settings.Origin))
        {
            settings.Origin = GridOverlayOrigin.TopLeft;
        }

        settings.SpacingPx = ClampSpacingPx(settings.SpacingPx);
        settings.Divisions = ClampDivisions(settings.Divisions);
        settings.Opacity = ClampOpacity(settings.Opacity);
        settings.Color = NormalizeColor(settings.Color);
        return settings;
    }

    /// <summary>
    /// Computes vertical and horizontal line coordinates strictly inside the destination rectangle.
    /// </summary>
    public static GridLineSet ComputeLines(
        double destX,
        double destY,
        double destWidth,
        double destHeight,
        double sourceWidth,
        double sourceHeight,
        GridOverlaySettings? settings,
        double visualScale = 1.0)
    {
        if (settings is null || !settings.Enabled)
        {
            return new GridLineSet([], []);
        }

        if (!double.IsFinite(destWidth) || !double.IsFinite(destHeight) ||
            !double.IsFinite(sourceWidth) || !double.IsFinite(sourceHeight) ||
            destWidth <= 0 || destHeight <= 0 || sourceWidth <= 0 || sourceHeight <= 0)
        {
            return new GridLineSet([], []);
        }

        var effectiveVisualScale = double.IsFinite(visualScale) && visualScale > 0 ? visualScale : 1.0;

        double stepSource = settings.Mode == GridOverlayMode.Divisions
            ? sourceWidth / ClampDivisions(settings.Divisions)
            : ClampSpacingPx(settings.SpacingPx);

        if (!double.IsFinite(stepSource) || stepSource <= 0)
        {
            return new GridLineSet([], []);
        }

        var stepDestX = stepSource * (destWidth / sourceWidth);
        var stepDestY = stepSource * (destHeight / sourceHeight);

        if (stepDestX * effectiveVisualScale < MinScreenStepPx ||
            stepDestY * effectiveVisualScale < MinScreenStepPx)
        {
            return new GridLineSet([], []);
        }

        var vertical = ComputeAxisLines(destX, destWidth, stepDestX, settings.Origin);
        var horizontal = ComputeAxisLines(destY, destHeight, stepDestY, settings.Origin);
        return new GridLineSet(vertical, horizontal);
    }

    private static double[] ComputeAxisLines(
        double originOffset,
        double length,
        double step,
        GridOverlayOrigin origin)
    {
        const double epsilon = 1e-6;
        var positions = new List<double>();

        if (origin == GridOverlayOrigin.Center)
        {
            var center = length * 0.5;
            positions.Add(originOffset + center);
            for (var i = 1; ; i++)
            {
                var delta = i * step;
                var left = center - delta;
                var right = center + delta;
                var added = false;
                if (left >= -epsilon)
                {
                    positions.Add(originOffset + Math.Max(0.0, left));
                    added = true;
                }

                if (right <= length + epsilon)
                {
                    positions.Add(originOffset + Math.Min(length, right));
                    added = true;
                }

                if (!added)
                {
                    break;
                }
            }

            positions.Sort();
            return positions.ToArray();
        }

        for (var i = 0; ; i++)
        {
            var pos = i * step;
            if (pos > length + epsilon)
            {
                break;
            }

            positions.Add(originOffset + Math.Min(length, pos));
        }

        return positions.ToArray();
    }
}
