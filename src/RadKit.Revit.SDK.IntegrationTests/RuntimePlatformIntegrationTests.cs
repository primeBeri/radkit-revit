using Autodesk.Revit.DB;
using NUnit.Framework;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-220 (decision-024) inside a live Revit: <see cref="RuntimePlatform"/> reads Revit's own TPA list. The
/// base and WPF runtime are platform (a module's copy is never loaded); ASP.NET Core's shared framework, which
/// Revit's list also carries, is not (modules ship <c>Microsoft.Extensions.*</c> themselves).
/// </summary>
public class RuntimePlatformIntegrationTests
{
    [Test]
    public void RevitsTpaList_BaseAndWpfRuntimeArePlatform_AspNetCoreAndRevitAreNot()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RuntimePlatform.Provides("System.Text.Json"), Is.True);
            Assert.That(RuntimePlatform.Provides("System.Collections.Immutable"), Is.True);
            Assert.That(RuntimePlatform.Provides("System.Drawing.Common"), Is.True);
            Assert.That(RuntimePlatform.Provides("Microsoft.Extensions.ObjectPool"), Is.False);
            Assert.That(RuntimePlatform.Provides("RevitAPI"), Is.False);
        });
    }

    [Test]
    public void ThePlatformTypeTheRevitApiReturns_ComesFromThePlatform()
    {
        // The review's case: ElementType.GetPreviewImage returns System.Drawing.Bitmap. Its assembly must be one
        // the loader always serves from Revit's runtime, so a module's own copy cannot bind a different Bitmap.
        var bitmapAssembly = typeof(ElementType).GetMethod(nameof(ElementType.GetPreviewImage))!.ReturnType.Assembly.GetName().Name;

        Assert.That(RuntimePlatform.Provides(bitmapAssembly), Is.True, bitmapAssembly);
    }
}
