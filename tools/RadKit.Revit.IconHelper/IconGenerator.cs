using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Material.Icons;
using SkiaSharp;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.IconHelper;

internal static class IconGenerator
{
    private static readonly SKColor DarkForeground = new(0xFF, 0xFF, 0xFF); // #FFFFFF — white for dark theme
    private static readonly SKColor LightForeground = new(0x1C, 0x1C, 0x1C); // #1C1C1C — near-black for light theme

    private const float MaterialGrid = 24f; // the square every Material glyph is drawn on, in path units

    private static readonly (int Size, string Variant, SKColor Color)[] Variants =
    [
        (16, "D", DarkForeground),
        (16, "L", LightForeground),
        (32, "D", DarkForeground),
        (32, "L", LightForeground),
    ];

    public static int Run(string[] names, FileInfo? manifest, DirectoryInfo outputDir, bool force)
    {
        var allNames = new List<string>(names);

        if (manifest is not null)
        {
            // Read all icon: fields from module.huml using HumlNamingPolicy.KebabCase
            // (established pattern from ConfigLoader.cs — uses HumlApi alias)
            var humlText = File.ReadAllText(manifest.FullName);
            var options = new HumlOptions { PropertyNamingPolicy = HumlNamingPolicy.KebabCase };
            var m = HumlApi.Deserialize<ManifestIconScan>(humlText, options)!;
            allNames.AddRange(
                m.Ribbon
                 .SelectMany(tab => tab.Panels)
                 .SelectMany(p => p.Buttons)
                 .SelectMany(b => new[] { b.Icon }
                                    .Concat(b.Items.Select(i => i.Icon)))
                 .Where(icon => !string.IsNullOrWhiteSpace(icon))
                 .Select(icon => icon!)
                 .Distinct(StringComparer.OrdinalIgnoreCase));
        }

        if (allNames.Count == 0)
        {
            Console.Error.WriteLine("[radkit-icons] No icon names provided. Use positional args or --manifest.");
            return 1;
        }

        Directory.CreateDirectory(outputDir.FullName);
        int generated = 0, skipped = 0, warnings = 0;

        foreach (var name in allNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<MaterialIconKind>(name, ignoreCase: true, out var kind))
            {
                Console.Error.WriteLine($"[radkit-icons] WARNING: Unknown Material Symbol '{name}' — skipping.");
                warnings++;
                continue;
            }

            string svgPathData = MaterialIconDataProvider.GetData(kind);

            foreach (var (size, variant, color) in Variants)
            {
                var fileName = $"{name.ToLowerInvariant()}_{size}_{variant}.png";
                var filePath = Path.Combine(outputDir.FullName, fileName);

                if (!force && File.Exists(filePath))
                {
                    skipped++;
                    continue;
                }

                var pngBytes = RenderPathToPng(svgPathData, size, color);
                if (pngBytes is null)
                {
                    Console.Error.WriteLine($"[radkit-icons] WARNING: Could not render '{name}' at {size}px — skipping.");
                    warnings++;
                    continue;
                }

                try
                {
                    File.WriteAllBytes(filePath, pngBytes);
                    generated++;
                }
                catch (IOException ex)
                {
                    Console.Error.WriteLine($"[radkit-icons] ERROR: Cannot write '{filePath}': {ex.Message}");
                    return 1; // Non-zero exit on I/O error — locked decision from CONTEXT.md
                }
            }
        }

        Console.WriteLine($"[radkit-icons] Done. Generated={generated} Skipped={skipped} Warnings={warnings}");
        return 0; // Warnings do not cause non-zero exit — locked decision from CONTEXT.md
    }

    internal static byte[]? RenderPathToPng(string svgPathData, int targetSize, SKColor foreground)
    {
        using SKPath? path = SKPath.ParseSvgPathData(svgPathData);
        if (path is null) return null;

        var info = new SKImageInfo(targetSize, targetSize, SKColorType.Rgba8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        SKCanvas canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        // Material glyphs are drawn on a 24-unit square grid that carries their padding: scale by the grid, not by the
        // glyph, so every icon has one optical size, and centre the glyph's drawn extent on the canvas (TASK-344).
        // TightBounds, not Bounds: Bounds also takes in Bezier control points, which lie off the curve. The few glyphs
        // that cross the grid (by 0.1 unit at most) shrink just enough to fit.
        SKRect bounds = path.TightBounds;
        if (bounds.Width > 0 && bounds.Height > 0)
        {
            float scale = targetSize / Math.Max(MaterialGrid, Math.Max(bounds.Width, bounds.Height));
            canvas.Save();
            canvas.Translate(targetSize / 2f, targetSize / 2f);
            canvas.Scale(scale, scale);
            canvas.Translate(-bounds.MidX, -bounds.MidY);
            using SKPaint paint = new() { Color = foreground, Style = SKPaintStyle.Fill, IsAntialias = true };
            canvas.DrawPath(path, paint);
            canvas.Restore();
        }

        using SKImage img = surface.Snapshot();
        using SKData? data = img.Encode(SKEncodedImageFormat.Png, 100);
        if (data is null) return null;
        return data.ToArray();
    }
}

// ---------------------------------------------------------------------------
// Minimal local POCOs for --manifest HUML extraction.
// Avoids ProjectReference to RadKit.Revit.SDK (which transitively pulls Revit
// API dependencies and would break the plain net8.0 build target).
// ---------------------------------------------------------------------------
internal class ManifestIconScan
{
    public List<RibbonTabScan> Ribbon { get; set; } = new();
}

internal class RibbonTabScan
{
    public List<PanelScan> Panels { get; set; } = new();
}

internal class PanelScan
{
    public List<ButtonScan> Buttons { get; set; } = new();
}

internal class ButtonScan
{
    public string? Icon { get; set; }
    public List<ItemScan> Items { get; set; } = new();
}

internal class ItemScan
{
    public string? Icon { get; set; }
}
