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

var root = new RootCommand("radkit-icons — RAD·kit Icon Generator");
root.Add(generateCommand);
return root.Parse(args).Invoke();
