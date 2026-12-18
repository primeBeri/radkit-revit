using System.Diagnostics.CodeAnalysis;
using System.IO; // Not an implicit using once the project sets UseWPF.
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace TemplateAuthor.Modules.TemplateModule.RevitTests;

// Lets these tests run while the module is deployed for the same Revit year.
//
// The problem: at start-up, RAD·kit loads every deployed module into a collectible (unloadable) context. When a test
// first uses a module type, ricaun.NUnit's resolver returns that already-loaded copy. This test assembly is not
// collectible, so .NET refuses the link, and every test fails at once with a FileLoadException: "A non-collectible
// assembly may not reference a collectible assembly" (ricaun-io/ricaun.NUnit#40).
//
// The fix here: before the first test runs, load this folder's own copy of each such assembly into this test
// assembly's context. A context finds its own assemblies first, so the module's types then bind to that copy. Only an
// assembly that is loaded nowhere except a collectible context is taken; any other, such as RadKit.Revit.SDK,
// resolves as before. (Answering the context's Resolving event instead is not enough in Revit: measured, it is never
// raised for the module.)
//
// When your ricaun.RevitTest includes the fix for that issue, delete this file.
internal static class DeployedModuleBinding
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255:The 'ModuleInitializer' attribute should not be used in libraries",
        Justification = "A test assembly: the copies have to be loaded before the runner calls the first test.")]
    internal static void Register()
    {
        var self = typeof(DeployedModuleBinding).Assembly;
        var folder = Path.GetDirectoryName(self.Location);
        if (AssemblyLoadContext.GetLoadContext(self) is not { } context || string.IsNullOrEmpty(folder))
            return;

        var onlyCollectible = AppDomain.CurrentDomain.GetAssemblies()
            .GroupBy(a => a.GetName().Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Key is not null && g.All(a => a.IsCollectible))
            .Select(g => g.Key!);
        foreach (var name in onlyCollectible)
        {
            var file = Path.Combine(folder, name + ".dll");
            if (!File.Exists(file))
                continue;
            try
            {
                context.LoadFromAssemblyPath(file);
            }
            catch (FileLoadException)
            {
                // Already bound in this context: leave it, so the test reports what it finds.
            }
        }
    }
}
