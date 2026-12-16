using System.CommandLine;
using RadKit.Revit.IconHelper;

var namesArg = new Argument<string[]>("names")
{
    Description = "One or more Material Symbol names to generate (e.g. sync link cloud)",
    Arity = ArgumentArity.ZeroOrMore,
};

var manifestOption = new Option<FileInfo?>("--manifest")
{
    Description = "Path to module.huml — generate icons for all icon: fields in the manifest",
};

var outputOption = new Option<DirectoryInfo>("--output")
{
    Description = "Output directory for generated PNG files (default: icons/)",
    DefaultValueFactory = _ => new DirectoryInfo("icons"),
};

var forceOption = new Option<bool>("--force")
{
    Description = "Overwrite existing files (default: skip existing)",
};

var generateCommand = new Command("generate", "Generate PNG icon files from Material Symbol names.")
{
    namesArg,
    manifestOption,
    outputOption,
    forceOption,
};

generateCommand.SetAction(parseResult =>
{
    var names = parseResult.GetValue(namesArg) ?? Array.Empty<string>();
    var manifest = parseResult.GetValue(manifestOption);
    var outputDir = parseResult.GetValue(outputOption)!;
    var force = parseResult.GetValue(forceOption);
    return IconGenerator.Run(names, manifest, outputDir, force);
});

var assetsOption = new Option<DirectoryInfo>("--assets")
{
    Description = "Folder of the brand's mark SVGs (default: docs/assets)",
    DefaultValueFactory = _ => new DirectoryInfo(Path.Combine("docs", "assets")),
};

var markOutputOption = new Option<DirectoryInfo>("--output")
{
    Description = "Output directory (default: src/RadKit.Revit.Core/Resources)",
    DefaultValueFactory = _ => new DirectoryInfo(Path.Combine("src", "RadKit.Revit.Core", "Resources")),
};

var markCommand = new Command("mark",
    "Render the RAD·kit mark as Core's fallback icon (placeholder_{16|32}_{D|L}.png), for a button with no icon or a missing icon file, " +
    "and the Signal Yellow tile as the About button's icon (about_{16|32}_{D|L}.png). Run from the repository root.")
{
    assetsOption,
    markOutputOption,
};
markCommand.SetAction(parseResult => MarkRenderer.Run(parseResult.GetValue(assetsOption)!, parseResult.GetValue(markOutputOption)!));

var root = new RootCommand("radkit-icons — RAD·kit Icon Generator");
root.Add(generateCommand);
root.Add(markCommand);
return root.Parse(args).Invoke();
