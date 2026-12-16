using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using SkiaSharp;

namespace RadKit.Revit.IconHelper;

/// <summary>
/// Draws the RAD·kit mark (docs/assets/radkit-mark*.svg) as Core's fallback icon (TASK-345): the image a button shows
/// when it has no icon, or its icon file is missing. The mark is scaled to a Material glyph's optical size (20 of its
/// 24-unit grid) and centred, so it sits among the Material icons the generate command makes. The light theme gets the
/// ink mark, the dark theme the light-lined one, and 16 px the heavy cut.
/// <para>
/// The marks use a small SVG subset, drawn here with SkiaSharp so no SVG library is needed: a viewBox, which clips;
/// groups with a translate/scale transform; circles; paths; and on any of them fill, stroke (#RGB, #RRGGBB or none),
/// stroke-width, stroke-linecap and stroke-linejoin. Any other element or attribute is refused by name, so a redrawn
/// mark that leaves the subset fails here rather than rendering wrong.
/// </para>
/// </summary>
internal static partial class MarkRenderer
{
    private const float OpticalSize = 20f / 24f; // a Material glyph's extent on its 24-unit grid
    private const int MeasureSize = 512;         // the size the mark's ink is measured at

    private static readonly int[] Sizes = [16, 32];

    /// <summary>The brand SVG for a size and theme: the heavy cut up to 24 px.</summary>
    internal static string SourceName(int size, bool isDark) =>
        $"radkit-mark{(size <= 24 ? "-16" : "")}{(isDark ? "-dark" : "")}.svg";

    /// <summary>Core's embedded fallback icon for a size and theme (RadKit.Revit.Core.Resources).</summary>
    internal static string OutputName(int size, bool isDark) => $"placeholder_{size}_{(isDark ? "D" : "L")}.png";

    /// <summary>
    /// Writes Core's four fallback icons from the brand SVGs. Returns the exit code. All four are rendered before any is
    /// written, so a mark that cannot be read leaves Core's icons as they were, and the output folder is not created.
    /// </summary>
    public static int Run(DirectoryInfo assets, DirectoryInfo output)
    {
        var icons = new List<(string Source, string Target, byte[] Png)>();
        foreach (var size in Sizes)
            foreach (var isDark in new[] { false, true })
            {
                var source = Path.Combine(assets.FullName, SourceName(size, isDark));
                try
                {
                    icons.Add((source, Path.Combine(output.FullName, OutputName(size, isDark)), RenderToPng(File.ReadAllText(source), size)));
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or XmlException)
                {
                    Console.Error.WriteLine($"[radkit-icons] ERROR: {source}: {ex.Message} No icon was written.");
                    return 1;
                }
            }

        try
        {
            Directory.CreateDirectory(output.FullName);
            foreach (var (source, target, png) in icons)
            {
                File.WriteAllBytes(target, png);
                Console.WriteLine($"[radkit-icons] {Path.GetFileName(source)} -> {target}");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"[radkit-icons] ERROR: {output.FullName}: {ex.Message}");
            return 1;
        }
        return 0;
    }

    /// <summary>Renders a mark SVG as a square PNG of <paramref name="size"/> pixels, at a glyph's optical size, centred.</summary>
    internal static byte[] RenderToPng(string svg, int size)
    {
        var root = XDocument.Parse(svg).Root ?? throw new InvalidDataException("The SVG has no root element.");
        if (root.Name.LocalName != "svg") throw new InvalidDataException($"The root element is '{root.Name.LocalName}', not 'svg'.");
        CheckAttributes(root, "viewBox", "width", "height", "role");
        var viewBox = Numbers(root.Attribute("viewBox")?.Value ?? throw new InvalidDataException("The SVG has no viewBox."));
        if (viewBox.Length != 4) throw new InvalidDataException($"The SVG's viewBox '{root.Attribute("viewBox")!.Value}' is not four numbers.");
        var clip = new SKRect(viewBox[0], viewBox[1], viewBox[0] + viewBox[2], viewBox[1] + viewBox[3]);

        // First pass: where the ink lies, in viewBox units, from a large render of the whole viewBox.
        float measureScale = MeasureSize / Math.Max(viewBox[2], viewBox[3]);
        var ink = InkBounds(Draw(root, MeasureSize, canvas =>
        {
            canvas.Scale(measureScale);
            canvas.Translate(-viewBox[0], -viewBox[1]);
            canvas.ClipRect(clip);
        }));
        if (ink.IsEmpty) throw new InvalidDataException("The SVG draws nothing.");
        var mark = new SKRect(viewBox[0] + ink.Left / measureScale, viewBox[1] + ink.Top / measureScale,
            viewBox[0] + ink.Right / measureScale, viewBox[1] + ink.Bottom / measureScale);

        // Second pass: the ink's larger side at a glyph's optical size, its centre on the canvas's.
        float scale = size * OpticalSize / Math.Max(mark.Width, mark.Height);
        using var bitmap = Draw(root, size, canvas =>
        {
            canvas.Translate(size / 2f, size / 2f);
            canvas.Scale(scale);
            canvas.Translate(-mark.MidX, -mark.MidY);
            canvas.ClipRect(clip);
        });
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static SKBitmap Draw(XElement root, int size, Action<SKCanvas> place)
    {
        var bitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        place(canvas);
        DrawChildren(canvas, root, Style.Default.With(root));
        return bitmap;
    }

    private static void DrawChildren(SKCanvas canvas, XElement parent, Style style)
    {
        foreach (var element in parent.Elements())
        {
            switch (element.Name.LocalName)
            {
                case "title":
                case "desc":
                    continue;
                case "g":
                    CheckAttributes(element, "transform");
                    break;
                case "circle":
                    CheckAttributes(element, "cx", "cy", "r");
                    break;
                case "path":
                    CheckAttributes(element, "d");
                    break;
                default:
                    throw new InvalidDataException(
                        $"The mark renderer draws only g, circle and path elements, not '{element.Name.LocalName}': extend MarkRenderer for it.");
            }

            var own = style.With(element);
            switch (element.Name.LocalName)
            {
                case "g":
                    canvas.Save();
                    ApplyTransform(canvas, element.Attribute("transform")?.Value);
                    DrawChildren(canvas, element, own);
                    canvas.Restore();
                    break;
                case "circle":
                    float cx = Number(element, "cx"), cy = Number(element, "cy"), r = Number(element, "r");
                    Paint(canvas, own, (c, paint) => c.DrawCircle(cx, cy, r, paint));
                    break;
                case "path":
                    using (var path = SKPath.ParseSvgPathData(element.Attribute("d")?.Value ?? "")
                                      ?? throw new InvalidDataException($"A path's d '{element.Attribute("d")?.Value}' cannot be read."))
                        Paint(canvas, own, (c, paint) => c.DrawPath(path, paint));
                    break;
            }
        }
    }

    /// <summary>The presentation attributes every element may carry, which <see cref="Style.With"/> reads.</summary>
    private static readonly string[] PresentationAttributes = ["fill", "stroke", "stroke-width", "stroke-linecap", "stroke-linejoin", "id"];

    /// <summary>Refuses, by name, any attribute the renderer does not read: ignored, it could make the mark render wrong.
    /// Namespace declarations and aria-* (accessibility only) draw nothing.</summary>
    private static void CheckAttributes(XElement element, params string[] own)
    {
        foreach (var attribute in element.Attributes())
        {
            var name = attribute.Name.LocalName;
            if (attribute.IsNamespaceDeclaration || name.StartsWith("aria-", StringComparison.Ordinal)
                || (attribute.Name.Namespace == XNamespace.None && (own.Contains(name) || PresentationAttributes.Contains(name))))
                continue;
            throw new InvalidDataException(
                $"The mark renderer does not read the attribute '{attribute.Name}' on a {element.Name.LocalName} element: extend MarkRenderer for it.");
        }
    }

    private static void Paint(SKCanvas canvas, Style style, Action<SKCanvas, SKPaint> draw)
    {
        if (style.Fill is { } fill)
        {
            using var paint = new SKPaint { Color = fill, Style = SKPaintStyle.Fill, IsAntialias = true };
            draw(canvas, paint);
        }
        if (style.Stroke is { } stroke)
        {
            using var paint = new SKPaint
            {
                Color = stroke,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = style.StrokeWidth,
                StrokeCap = style.LineCap,
                StrokeJoin = style.LineJoin,
            };
            draw(canvas, paint);
        }
    }

    private static void ApplyTransform(SKCanvas canvas, string? transform)
    {
        if (string.IsNullOrWhiteSpace(transform)) return;
        foreach (Match step in TransformStep().Matches(transform))
        {
            var args = Numbers(step.Groups["args"].Value);
            if (args.Length is 0 or > 2)
                throw new InvalidDataException($"The transform '{step.Value}' needs one or two numbers.");
            switch (step.Groups["name"].Value)
            {
                case "translate": canvas.Translate(args[0], args.Length > 1 ? args[1] : 0); break;
                case "scale": canvas.Scale(args[0], args.Length > 1 ? args[1] : args[0]); break;
                default: throw new InvalidDataException($"The mark renderer has no '{step.Groups["name"].Value}' transform.");
            }
        }
    }

    /// <summary>The box of the pixels with any ink, right and bottom exclusive.</summary>
    private static SKRect InkBounds(SKBitmap bitmap)
    {
        using (bitmap)
        {
            int left = bitmap.Width, top = bitmap.Height, right = -1, bottom = -1;
            for (int y = 0; y < bitmap.Height; y++)
                for (int x = 0; x < bitmap.Width; x++)
                    if (bitmap.GetPixel(x, y).Alpha > 0)
                    {
                        left = Math.Min(left, x); top = Math.Min(top, y);
                        right = Math.Max(right, x); bottom = Math.Max(bottom, y);
                    }
            return right < 0 ? SKRect.Empty : new SKRect(left, top, right + 1, bottom + 1);
        }
    }

    private static float Number(XElement element, string attribute) => Parse(element.Attribute(attribute)?.Value ?? "0");

    private static float[] Numbers(string text) =>
        text.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToArray();

    /// <summary>A plain number, as the marks write them; a unit or anything else is refused.</summary>
    private static float Parse(string text) =>
        float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidDataException($"The mark renderer cannot read the number '{text}'.");

    [GeneratedRegex(@"(?<name>[a-z]+)\s*\((?<args>[^)]*)\)")]
    private static partial Regex TransformStep();

    [GeneratedRegex("^#([0-9A-Fa-f]{3}|[0-9A-Fa-f]{6})$")]
    private static partial Regex RgbHex();

    /// <summary>The presentation attributes an element inherits; SVG's defaults: a black fill, no stroke.</summary>
    private sealed record Style(SKColor? Fill, SKColor? Stroke, float StrokeWidth, SKStrokeCap LineCap, SKStrokeJoin LineJoin)
    {
        public static readonly Style Default = new(SKColors.Black, null, 1f, SKStrokeCap.Butt, SKStrokeJoin.Miter);

        public Style With(XElement element) => this with
        {
            Fill = element.Attribute("fill") is { } fill ? Colour(fill.Value) : Fill,
            Stroke = element.Attribute("stroke") is { } stroke ? Colour(stroke.Value) : Stroke,
            StrokeWidth = element.Attribute("stroke-width") is { } width ? Parse(width.Value) : StrokeWidth,
            LineCap = element.Attribute("stroke-linecap")?.Value switch { "round" => SKStrokeCap.Round, "square" => SKStrokeCap.Square, "butt" => SKStrokeCap.Butt, null => LineCap, var v => throw Unknown("stroke-linecap", v) },
            LineJoin = element.Attribute("stroke-linejoin")?.Value switch { "round" => SKStrokeJoin.Round, "bevel" => SKStrokeJoin.Bevel, "miter" => SKStrokeJoin.Miter, null => LineJoin, var v => throw Unknown("stroke-linejoin", v) },
        };

        /// <summary>none, #RGB or #RRGGBB. SVG reads #RRGGBBAA alpha last and SkiaSharp alpha first, so it is refused.</summary>
        private static SKColor? Colour(string value) =>
            value == "none" ? null
            : RgbHex().IsMatch(value) ? SKColor.Parse(value)
            : throw Unknown("colour", value);

        private static InvalidDataException Unknown(string what, string value) => new($"The mark renderer cannot read the {what} '{value}'.");
    }
}
