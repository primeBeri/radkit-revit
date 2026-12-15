using Material.Icons;
using RadKit.Revit.IconHelper;
using SkiaSharp;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-344: the Icon Helper draws each glyph on Material's 24-unit grid, centred on its square canvas. It used to
/// stretch the glyph's own bounds to the canvas and anchor them at the top-left, so a wide glyph sat at the top and
/// glyphs came out at different sizes. These tests render a PNG and measure where its ink lands.
/// </summary>
public class IconGeneratorTests
{
    private const int Grid = 24;

    [Theory]
    [InlineData(MaterialIconKind.Link, 16)]      // wide: 20 x 10 units
    [InlineData(MaterialIconKind.Link, 32)]
    [InlineData(MaterialIconKind.Cellphone, 16)] // tall: 14 x 22 units
    [InlineData(MaterialIconKind.Cellphone, 32)]
    public void AGlyph_IsCentredOnItsCanvas_BothWays(MaterialIconKind kind, int size)
    {
        var ink = InkOf(kind, size);

        Assert.True(Math.Abs(ink.MidX - size / 2f) <= 1f && Math.Abs(ink.MidY - size / 2f) <= 1f,
            $"{kind} at {size} px: ink box {ink} centred at ({ink.MidX}, {ink.MidY}), expected ({size / 2f}, {size / 2f}) within 1 px.");
    }

    [Theory]
    [InlineData(MaterialIconKind.Link, 16)]
    [InlineData(MaterialIconKind.Link, 32)]
    [InlineData(MaterialIconKind.Cellphone, 16)]
    [InlineData(MaterialIconKind.Cellphone, 32)]
    public void AGlyph_KeepsTheGridsPadding_SoEveryGlyphHasOneOpticalSize(MaterialIconKind kind, int size)
    {
        var glyph = GlyphBounds(kind);
        var ink = InkOf(kind, size);
        float scale = (float)size / Grid;

        Assert.True(Math.Abs(ink.Width - glyph.Width * scale) <= 1f && Math.Abs(ink.Height - glyph.Height * scale) <= 1f,
            $"{kind} at {size} px: ink {ink.Width} x {ink.Height} px, expected its {glyph.Width} x {glyph.Height} units at "
            + $"{size}/{Grid} px a unit ({glyph.Width * scale} x {glyph.Height * scale}) within 1 px: scale by the grid, not the glyph.");
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void AGlyphLargerThanTheGrid_ShrinksToFit_Centred(int size)
    {
        // One of the four glyphs drawn past the 24-unit grid: 24.1 units tall.
        var glyph = GlyphBounds(MaterialIconKind.SignLanguage);
        Assert.True(glyph.Height > Grid, $"SignLanguage no longer crosses the grid ({glyph}): pick another glyph.");

        var ink = InkOf(MaterialIconKind.SignLanguage, size);

        Assert.True(ink.Left >= 0 && ink.Top >= 0 && ink.Right <= size && ink.Bottom <= size
                    && Math.Max(ink.Width, ink.Height) >= size - 1,
            $"SignLanguage at {size} px: ink box {ink}, expected it to fill the canvas without crossing an edge.");
        Assert.True(Math.Abs(ink.MidX - size / 2f) <= 1f && Math.Abs(ink.MidY - size / 2f) <= 1f,
            $"SignLanguage at {size} px: ink box {ink} is not centred.");
    }

    private static SKRect GlyphBounds(MaterialIconKind kind)
    {
        // TightBounds: the drawn extent. Bounds also takes in the Bezier control points, which lie off the curve.
        using var path = SKPath.ParseSvgPathData(MaterialIconDataProvider.GetData(kind))!;
        return path.TightBounds;
    }

    /// <summary>
    /// The box of every pixel at least half covered, in pixels (right and bottom exclusive). An anti-aliased edge lights
    /// the pixel it grazes; half coverage puts each edge within half a pixel of the true one, so a size within 1 px.
    /// </summary>
    private static SKRect InkOf(MaterialIconKind kind, int size)
    {
        var png = IconGenerator.RenderPathToPng(MaterialIconDataProvider.GetData(kind), size, SKColors.White);
        Assert.NotNull(png);
        using var bitmap = SKBitmap.Decode(png);
        Assert.Equal((size, size), (bitmap.Width, bitmap.Height));

        int left = size, top = size, right = -1, bottom = -1;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (bitmap.GetPixel(x, y).Alpha >= 128)
                {
                    left = Math.Min(left, x); top = Math.Min(top, y);
                    right = Math.Max(right, x); bottom = Math.Max(bottom, y);
                }
        Assert.True(right >= 0, $"{kind} at {size} px rendered no ink.");
        return new SKRect(left, top, right + 1, bottom + 1);
    }
}
