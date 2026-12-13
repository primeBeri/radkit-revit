using System;
using System.IO;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// Revit models that a module repository's in-Revit tests can open.
/// </summary>
/// <remarks>
/// <para>
/// The models ship in this package and are copied into the test project's output, under
/// <c>RadKitSamples\</c>, when the project sets <c>&lt;RadKitInRevitTests&gt;true&lt;/RadKitInRevitTests&gt;</c>.
/// The build copies the model saved in its Revit year's format where the package has one, so it opens without an
/// upgrade; otherwise the one in the oldest supported year's format, which every supported year opens (later years
/// upgrade it in memory).
/// </para>
/// <para>
/// Revit keeps a document open until it is closed, so a test that opens a model should close it in a
/// <c>finally</c> (<c>doc.Close(false)</c>). A model Revit has made the active document cannot be
/// closed from the API.
/// </para>
/// <para>This class is Revit-free: it only resolves paths.</para>
/// </remarks>
public static class SampleModels
{
    private const string FolderName = "RadKitSamples";

    /// <summary>
    /// The path of a small project model.
    /// </summary>
    /// <exception cref="T:System.IO.FileNotFoundException">The model was not copied beside the test assembly.</exception>
    public static string Basic => Resolve("sample.rvt");

    private static string Resolve(string fileName)
    {
        var location = typeof(SampleModels).Assembly.Location;
        var directory = string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location)!;
        var path = Path.Combine(directory, FolderName, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"The RAD·kit sample model '{fileName}' is not in the test output ({path}). Set " +
                "<RadKitInRevitTests>true</RadKitInRevitTests> in the test project, which copies the sample models " +
                $"into {FolderName}\\ beside the test assembly.",
                path);
        }
        return path;
    }
}
