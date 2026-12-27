using System.Text.Json;
using PicView.Core.Config;
using PicView.Core.GridOverlay;

namespace PicView.Tests;

public class GridOverlayLayoutTests
{
    [Fact]
    public void DisabledOrInvalidSizes_ReturnEmptyLines()
    {
        var disabled = new GridOverlaySettings { Enabled = false };
        var result = GridOverlayLayout.ComputeLines(10, 20, 400, 300, 800, 600, disabled);
        Assert.Empty(result.VerticalX);
        Assert.Empty(result.HorizontalY);

        var enabled = new GridOverlaySettings { Enabled = true };
        var zeroDest = GridOverlayLayout.ComputeLines(0, 0, 0, 300, 800, 600, enabled);
        Assert.Empty(zeroDest.VerticalX);
        Assert.Empty(zeroDest.HorizontalY);

        var zeroSource = GridOverlayLayout.ComputeLines(0, 0, 400, 300, 0, 600, enabled);
        Assert.Empty(zeroSource.VerticalX);
        Assert.Empty(zeroSource.HorizontalY);
    }

    [Fact]
    public void SpacingPxMode_TopLeftOrigin_StaysStrictlyInsideDestRect()
    {
        var settings = new GridOverlaySettings
        {
            Enabled = true,
            Mode = GridOverlayMode.SpacingPx,
            SpacingPx = 100,
            Origin = GridOverlayOrigin.TopLeft
        };

        // 400x300 source drawn at 50% into (10, 20, 200, 150) => 50px step on screen
        var lines = GridOverlayLayout.ComputeLines(10, 20, 200, 150, 400, 300, settings);

        Assert.Equal([10d, 60d, 110d, 160d, 210d], lines.VerticalX);
        Assert.Equal([20d, 70d, 120d, 170d], lines.HorizontalY);
    }

    [Fact]
    public void SpacingPxMode_CenterOrigin_IsSymmetricAroundCenter()
    {
        var settings = new GridOverlaySettings
        {
            Enabled = true,
            Mode = GridOverlayMode.SpacingPx,
            SpacingPx = 100,
            Origin = GridOverlayOrigin.Center
        };

        // 300x200 source drawn 1:1 at (0, 0, 300, 200) => center X=150 (50, 150, 250), center Y=100 (0, 100, 200)
        var lines = GridOverlayLayout.ComputeLines(0, 0, 300, 200, 300, 200, settings);

        Assert.Equal([50d, 150d, 250d], lines.VerticalX);
        Assert.Equal([0d, 100d, 200d], lines.HorizontalY);
    }

    [Fact]
    public void DivisionsMode_UsesSquareGridBasedOnSourceWidth()
    {
        var settings = new GridOverlaySettings
        {
            Enabled = true,
            Mode = GridOverlayMode.Divisions,
            Divisions = 4,
            Origin = GridOverlayOrigin.TopLeft
        };

        // 400x200 source with 4 divisions => 100px square cells => vertical 5 lines, horizontal 3 lines
        var lines = GridOverlayLayout.ComputeLines(0, 0, 400, 200, 400, 200, settings);

        Assert.Equal([0d, 100d, 200d, 300d, 400d], lines.VerticalX);
        Assert.Equal([0d, 100d, 200d], lines.HorizontalY);
    }

    [Fact]
    public void DenseGridBelowMinScreenStep_IsSuppressed()
    {
        var settings = new GridOverlaySettings
        {
            Enabled = true,
            Mode = GridOverlayMode.SpacingPx,
            SpacingPx = 4,
            Origin = GridOverlayOrigin.TopLeft
        };

        // 4000x3000 drawn into 400x300 => 4px source = 0.4px screen (< 3px guard)
        var suppressed = GridOverlayLayout.ComputeLines(0, 0, 400, 300, 4000, 3000, settings, visualScale: 1.0);
        Assert.Empty(suppressed.VerticalX);
        Assert.Empty(suppressed.HorizontalY);

        // Zoomed in 10x => 4px screen (>= 3px) => drawn
        var visible = GridOverlayLayout.ComputeLines(0, 0, 400, 300, 4000, 3000, settings, visualScale: 10.0);
        Assert.NotEmpty(visible.VerticalX);
        Assert.NotEmpty(visible.HorizontalY);
    }

    [Fact]
    public void NormalizeAndSettingsRoundTrip_ClampOutOfRangeValues()
    {
        var normalized = GridOverlayLayout.Normalize(new GridOverlaySettings
        {
            Enabled = true,
            Mode = (GridOverlayMode)99,
            SpacingPx = 1,
            Divisions = 500,
            Origin = (GridOverlayOrigin)99,
            Color = "#123456",
            Opacity = 150
        });

        Assert.Equal(GridOverlayMode.SpacingPx, normalized.Mode);
        Assert.Equal(GridOverlayLayout.MinSpacingPx, normalized.SpacingPx);
        Assert.Equal(GridOverlayLayout.MaxDivisions, normalized.Divisions);
        Assert.Equal(GridOverlayOrigin.TopLeft, normalized.Origin);
        Assert.Equal(GridOverlayLayout.DefaultColor, normalized.Color);
        Assert.Equal(GridOverlayLayout.MaxOpacity, normalized.Opacity);

        var settings = GetDefaults();
        settings.GridOverlay!.Enabled = true;
        settings.GridOverlay.Mode = GridOverlayMode.Divisions;
        settings.GridOverlay.Divisions = 12;
        settings.GridOverlay.Origin = GridOverlayOrigin.Center;
        settings.GridOverlay.Color = "#00ffff";
        settings.GridOverlay.Opacity = 60;

        var json = JsonSerializer.Serialize(settings, SettingsGenerationContext.Default.AppSettings);
        var loaded = EnsureSettings(JsonSerializer.Deserialize(json, SettingsGenerationContext.Default.AppSettings)!);

        Assert.True(loaded.GridOverlay!.Enabled);
        Assert.Equal(GridOverlayMode.Divisions, loaded.GridOverlay.Mode);
        Assert.Equal(12, loaded.GridOverlay.Divisions);
        Assert.Equal(GridOverlayOrigin.Center, loaded.GridOverlay.Origin);
        Assert.Equal("#00ffff", loaded.GridOverlay.Color);
        Assert.Equal(60, loaded.GridOverlay.Opacity);
    }
}
