using System.IO;
using RadKit.Revit.IconHelper;
using SkiaSharp;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-345: the RAD·kit mark is Core's fallback icon, for a button with no icon or a missing icon file. The Icon Helper
/// draws the brand's mark SVGs (docs/assets) at a Material glyph's optical size, so the mark sits among Material icons,
/// and Core embeds the result. These tests render the mark and read its pixels.
/// </summary>
public class MarkRendererTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void TheLightThemesMark_IsDrawnInInkOnly(int size)
    {
        var solid = SolidPixels(Render(size, isDark: false));

        Assert.NotEmpty(solid);
        var off = solid.Where(p => !Near(p, Ink)).ToList();
        Assert.True(off.Count == 0,
            $"The light theme's {size} px mark should be ink #16191D only, but {off.Count} solid pixels are not, e.g. {off.FirstOrDefault()}.");
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void TheDarkThemesMark_HasLightLines_AndYellowPads(int size)
    {
        var solid = SolidPixels(Render(size, isDark: true));

        Assert.True(solid.Any(p => Near(p, DarkLine)) && solid.Any(p => Near(p, Yellow)),
            $"The dark theme's {size} px mark should have #ECEEF1 lines and #FFC933 pads: " +
            $"{solid.Count(p => Near(p, DarkLine))} line and {solid.Count(p => Near(p, Yellow))} pad pixels.");
    }

    [Theory]
    [InlineData(16, false)]
    [InlineData(16, true)]
    [InlineData(32, false)]
    [InlineData(32, true)]
    public void TheMark_HasAMaterialGlyphsOpticalSize_Centred(int size, bool isDark)
    {
        var ink = InkBox(Render(size, isDark));
        float expected = size * 20f / 24f; // a Material glyph's extent: 20 of its 24-unit grid

        Assert.True(Math.Abs(Math.Max(ink.Width, ink.Height) - expected) <= 1f,
            $"The {size} px mark's ink is {ink.Width} x {ink.Height} px; its larger side should be {expected} px within 1 px.");
        Assert.True(Math.Abs(ink.MidX - size / 2f) <= 1f && Math.Abs(ink.MidY - size / 2f) <= 1f,
            $"The {size} px mark's ink box {ink} is centred at ({ink.MidX}, {ink.MidY}), expected ({size / 2f}, {size / 2f}) within 1 px.");
    }

    [Fact]
    public void AnSvgElementTheRendererDoesNotDraw_IsRefused_ByName()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128"><rect width="10" height="10"/></svg>""";

        var error = Assert.Throws<InvalidDataException>(() => MarkRenderer.RenderToPng(svg, 32));

        Assert.Contains("rect", error.Message);
    }

    [Theory]
    [InlineData(16, false)]
    [InlineData(16, true)]
    [InlineData(32, false)]
    [InlineData(32, true)]
    public void CoresEmbeddedFallbackIcon_IsTheRenderedMark(int size, bool isDark)
    {
        var file = Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.Core", "Resources", MarkRenderer.OutputName(size, isDark));
        using var committed = SKBitmap.Decode(file);
        using var rendered = Render(size, isDark);

        Assert.True(committed is not null && (committed.Width, committed.Height) == (size, size)
                    && Enumerable.Range(0, size * size).All(i => Close(committed.GetPixel(i % size, i / size), rendered.GetPixel(i % size, i / size))),
            $"{file} is not the mark the Icon Helper renders from docs/assets/{MarkRenderer.SourceName(size, isDark)}. Regenerate Core's " +
            "fallback icons: dotnet run --project tools/RadKit.Revit.IconHelper -- mark");
    }

    private static readonly SKColor Ink = new(0x16, 0x19, 0x1D);
    private static readonly SKColor DarkLine = new(0xEC, 0xEE, 0xF1);
    private static readonly SKColor Yellow = new(0xFF, 0xC9, 0x33);

    private static SKBitmap Render(int size, bool isDark)
    {
        var svg = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "docs", "assets", MarkRenderer.SourceName(size, isDark)));
        var bitmap = SKBitmap.Decode(MarkRenderer.RenderToPng(svg, size));
        Assert.Equal((size, size), (bitmap.Width, bitmap.Height));
        return bitmap;
    }

    /// <summary>The colours of the pixels the mark covers (almost) fully: an anti-aliased edge blends with nothing.</summary>
    private static List<SKColor> SolidPixels(SKBitmap bitmap)
    {
        using (bitmap)
            return Enumerable.Range(0, bitmap.Width * bitmap.Height)
                .Select(i => bitmap.GetPixel(i % bitmap.Width, i / bitmap.Width)).Where(p => p.Alpha >= 230).ToList();
    }

    /// <summary>The box of every pixel at least half covered (as IconGeneratorTests measures a glyph).</summary>
    private static SKRect InkBox(SKBitmap bitmap)
    {
        using (bitmap)
        {
            int left = bitmap.Width, top = bitmap.Height, right = -1, bottom = -1;
            for (int y = 0; y < bitmap.Height; y++)
                for (int x = 0; x < bitmap.Width; x++)
                    if (bitmap.GetPixel(x, y).Alpha >= 128)
                    {
                        left = Math.Min(left, x); top = Math.Min(top, y);
                        right = Math.Max(right, x); bottom = Math.Max(bottom, y);
                    }
            Assert.True(right >= 0, "The mark rendered no ink.");
            return new SKRect(left, top, right + 1, bottom + 1);
        }
    }

    private static bool Near(SKColor a, SKColor b) =>
        Math.Abs(a.Red - b.Red) <= 24 && Math.Abs(a.Green - b.Green) <= 24 && Math.Abs(a.Blue - b.Blue) <= 24;

    private static bool Close(SKColor a, SKColor b) =>
        Math.Abs(a.Alpha - b.Alpha) <= 2 && Math.Abs(a.Red - b.Red) <= 2 && Math.Abs(a.Green - b.Green) <= 2 && Math.Abs(a.Blue - b.Blue) <= 2;
}
