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
    public void TheLightThemesMark_HasInkLines_AndYellowPads(int size)
    {
        // TASK-365: the owner's pick puts the Signal Yellow pads on both themes.
        var solid = SolidPixels(Render(size, isDark: false));

        // Where a pad meets its line, both opaque, the edge blends the two: only the two colours' presence is checked.
        Assert.True(solid.Any(p => Near(p, Ink)) && solid.Any(p => Near(p, Yellow)),
            $"The light theme's {size} px mark should have #16191D lines and #F9A800 pads: " +
            $"{solid.Count(p => Near(p, Ink))} line and {solid.Count(p => Near(p, Yellow))} pad pixels.");
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void TheDarkThemesMark_HasLightLines_AndYellowPads(int size)
    {
        var solid = SolidPixels(Render(size, isDark: true));

        Assert.True(solid.Any(p => Near(p, DarkLine)) && solid.Any(p => Near(p, Yellow)),
            $"The dark theme's {size} px mark should have #ECEEF1 lines and #F9A800 pads: " +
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

    /// <summary>TASK-365, the owner's pick D (2026-12-16): bigger end pads, further from the hub, so they read as dots
    /// at 16 and 32 px. Each cut's hub radius, pad radius and pad distance from the centre, in viewBox units.</summary>
    [Theory]
    [InlineData("radkit-mark.svg", 14.5, 8.5, 35)]
    [InlineData("radkit-mark-dark.svg", 14.5, 8.5, 35)]
    [InlineData("radkit-mark-16.svg", 13, 9.5, 32.75)]
    [InlineData("radkit-mark-16-dark.svg", 13, 9.5, 32.75)]
    [InlineData("radkit-icon.svg", 14.5, 8.5, 35)]
    [InlineData("radkit-icon-16.svg", 13, 9.5, 32.75)]
    public void TheMarksGeometry_IsTheOwnersPickD(string file, double hub, double pad, double distance)
    {
        var circles = System.Xml.Linq.XDocument.Load(Path.Combine(TestAssets.RepoRoot, "docs", "assets", file))
            .Descendants().Where(e => e.Name.LocalName == "circle").ToList();
        double Number(System.Xml.Linq.XElement e, string name) =>
            double.Parse(e.Attribute(name)?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        var hubs = circles.Where(c => c.Attribute("cx") is null).ToList();
        var pads = circles.Where(c => c.Attribute("cx") is not null).ToList();

        Assert.True(hubs.Count == 1 && pads.Count == 3, $"{file} should have one hub and three pads: {hubs.Count} and {pads.Count}.");
        Assert.True(Math.Abs(Number(hubs[0], "r") - hub) < 0.01, $"{file}'s hub radius is {Number(hubs[0], "r")}, not D's {hub}.");
        foreach (var p in pads)
        {
            var d = Math.Sqrt(Math.Pow(Number(p, "cx"), 2) + Math.Pow(Number(p, "cy"), 2));
            Assert.True(Math.Abs(Number(p, "r") - pad) < 0.01, $"{file}'s pad radius is {Number(p, "r")}, not D's {pad}.");
            Assert.True(Math.Abs(d - distance) < 0.05, $"{file}'s pad sits {d:F2} from the centre, not D's {distance}.");
        }
    }

    [Fact]
    public void AnSvgElementTheRendererDoesNotDraw_IsRefused_ByName()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128"><ellipse rx="10" ry="10"/></svg>""";

        var error = Assert.Throws<InvalidDataException>(() => MarkRenderer.RenderToPng(svg, 32));

        Assert.Contains("ellipse", error.Message);
    }

    // TASK-349: the About button's icon is the Signal Yellow tile (docs/assets/radkit-icon.svg), a rounded rect.
    [Fact]
    public void ARoundedRect_IsDrawn_WithItsFill()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128"><rect width="128" height="128" rx="8" fill="#F9A800"/></svg>""";

        using var bitmap = SKBitmap.Decode(MarkRenderer.RenderToPng(svg, 32));

        Assert.True(Near(bitmap.GetPixel(16, 16), Yellow) && bitmap.GetPixel(16, 16).Alpha == 255,
            $"The rect's centre should be #F9A800, but is {bitmap.GetPixel(16, 16)}.");
        Assert.Equal(0, bitmap.GetPixel(0, 0).Alpha); // drawn at a glyph's optical size, so the canvas's corner is clear
    }

    [Theory]
    [InlineData(16, false)]
    [InlineData(16, true)]
    [InlineData(32, false)]
    [InlineData(32, true)]
    public void CoresEmbeddedAboutIcon_IsTheRenderedTile_InEitherTheme(int size, bool isDark)
    {
        var file = Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.Core", "Resources", MarkRenderer.TileOutputName(size, isDark));
        var svg = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "docs", "assets", MarkRenderer.TileSourceName(size)));
        using var rendered = SKBitmap.Decode(MarkRenderer.RenderToPng(svg, size));
        using var committed = File.Exists(file) ? SKBitmap.Decode(file) : null;

        Assert.True(committed is not null && (committed.Width, committed.Height) == (size, size)
                    && Enumerable.Range(0, size * size).All(i => Close(committed.GetPixel(i % size, i / size), rendered.GetPixel(i % size, i / size))),
            $"{file} is not the tile the Icon Helper renders from docs/assets/{MarkRenderer.TileSourceName(size)}. Regenerate Core's " +
            "About and fallback icons: dotnet run --project tools/RadKit.Revit.IconHelper -- mark");
    }

    // An attribute the renderer would ignore could make a re-exported mark render wrong while the drift test passes,
    // since that test compares the renderer with itself: every attribute it does not read is refused, by name.
    [Theory]
    [InlineData("""<path d="M0 0H10V10Z" transform="translate(5,5)"/>""", "transform")]
    [InlineData("""<circle r="10" style="fill:#16191D"/>""", "style")]
    [InlineData("""<g opacity="0.5"><circle r="10"/></g>""", "opacity")]
    [InlineData("""<circle r="10" fill-opacity="0.5"/>""", "fill-opacity")]
    [InlineData("""<path d="M0 0H10" stroke="#16191D" stroke-dasharray="2"/>""", "stroke-dasharray")]
    public void AnSvgAttributeTheRendererDoesNotRead_IsRefused_ByName(string element, string attribute)
    {
        var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128">{element}</svg>""";

        var error = Assert.Throws<InvalidDataException>(() => MarkRenderer.RenderToPng(svg, 32));

        Assert.Contains($"'{attribute}'", error.Message);
    }

    // SVG reads #RRGGBBAA as red, green, blue, alpha; SkiaSharp would read it as alpha first. Only #RGB and #RRGGBB pass.
    [Theory]
    [InlineData("#16191D80")]
    [InlineData("#1619")]
    [InlineData("16191D")]
    public void AColourOtherThanRgbHex_IsRefused(string colour)
    {
        var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128"><circle cx="64" cy="64" r="40" fill="{colour}"/></svg>""";

        var error = Assert.Throws<InvalidDataException>(() => MarkRenderer.RenderToPng(svg, 32));

        Assert.Contains(colour, error.Message);
    }

    // Only translate and scale are drawn: any other transform, or text the transform parser would skip, is refused.
    [Theory]
    [InlineData("skewX(10)")]
    [InlineData("rotate(45)")]
    [InlineData("translate(1 2) junk")]
    public void ATransformTheRendererDoesNotRead_IsRefused(string transform)
    {
        var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128"><g transform="{transform}"><circle cx="64" cy="64" r="40"/></g></svg>""";

        var error = Assert.Throws<InvalidDataException>(() => MarkRenderer.RenderToPng(svg, 32));

        Assert.Contains(transform.Split('(')[0], error.Message);
    }

    [Theory]
    [InlineData("""<circle cx="64" cy="64" r="40" stroke="#16191D" stroke-width="6.5px"/>""")]
    [InlineData("""<g transform="scale()"><circle cx="64" cy="64" r="40"/></g>""")]
    [InlineData("""<circle cx="64" cy="64" r="forty"/>""")]
    public void ANumberThatCannotBeRead_IsInvalidData(string element)
    {
        var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128">{element}</svg>""";

        Assert.Throws<InvalidDataException>(() => MarkRenderer.RenderToPng(svg, 32));
    }

    // SVG clips to the viewBox: ink outside it is not part of the mark, so it neither sizes nor spills into the icon.
    [Fact]
    public void InkOutsideTheViewBox_IsClipped()
    {
        // A small mark against the viewBox's left edge, and a dot just past that edge: scaled up to the icon's size, the
        // dot would land on the canvas unless it is clipped.
        const string inside = """<circle cx="2" cy="10" r="2"/>""";
        static byte[] Png(string body) =>
            MarkRenderer.RenderToPng($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20">{body}</svg>""", 32);

        Assert.Equal(Png(inside), Png(inside + """<circle cx="-1" cy="10" r="0.9"/>"""));
    }

    // Core's four icons are replaced together or not at all, and nothing is created when a source is missing.
    [Fact]
    public void Run_WhenAMarkCannotBeRead_WritesNoIcon()
    {
        var work = Directory.CreateTempSubdirectory("RadKitMarkRun_");
        try
        {
            var assets = work.CreateSubdirectory("assets");
            foreach (var name in new[] { "radkit-mark.svg", "radkit-mark-dark.svg", "radkit-mark-16.svg", "radkit-mark-16-dark.svg" })
                File.Copy(Path.Combine(TestAssets.RepoRoot, "docs", "assets", name), Path.Combine(assets.FullName, name));
            File.WriteAllText(Path.Combine(assets.FullName, "radkit-mark-dark.svg"), "<svg viewBox=\"0 0 128 128\"><rect/></svg>");
            var output = work.CreateSubdirectory("out");
            var before = Path.Combine(output.FullName, MarkRenderer.OutputName(16, isDark: false));
            File.WriteAllText(before, "the old icon");

            Assert.Equal(1, MarkRenderer.Run(assets, output));

            Assert.Equal("the old icon", File.ReadAllText(before)); // the 16 px light mark renders first, and is not written
            Assert.Single(output.GetFiles());
        }
        finally
        {
            work.Delete(recursive: true);
        }
    }

    [Fact]
    public void Run_WithAMarkMissing_CreatesNoOutputFolder()
    {
        var work = Directory.CreateTempSubdirectory("RadKitMarkRun_");
        try
        {
            var output = new DirectoryInfo(Path.Combine(work.FullName, "src", "Resources"));

            Assert.Equal(1, MarkRenderer.Run(work, output));

            Assert.False(output.Exists || Directory.Exists(Path.Combine(work.FullName, "src")));
        }
        finally
        {
            work.Delete(recursive: true);
        }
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
    private static readonly SKColor Yellow = new(0xF9, 0xA8, 0x00); // RAL 1003 Signal Yellow (TASK-365)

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
