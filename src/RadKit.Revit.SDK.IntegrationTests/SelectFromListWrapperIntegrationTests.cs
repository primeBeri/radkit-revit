using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using NUnit.Framework;
using RadKit.Revit.Core.UI;
using RadKit.Revit.SDK.Testing;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-048: the rows Core's typed SelectFromList wrappers build from a real model. The wrappers name Revit types, so
/// only this tier reaches them; the modal window itself stays a manual RC step. Each test drives the public wrapper on
/// a service whose "show the list" step records the request and answers as a user would, so no window opens.
/// Read-only: the sample copy is closed without saving.
/// </summary>
public class SelectFromListWrapperIntegrationTests
{
    private UIApplication _uiapp = null!;
    private Document _doc = null!;
    private string _copy = string.Empty;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp)
    {
        _uiapp = uiapp;
        _copy = Path.Combine(Path.GetTempPath(), $"radkit-sample-{Guid.NewGuid():N}.rvt");
        File.Copy(SampleModels.Basic, _copy);
        _doc = _uiapp.Application.OpenDocumentFile(_copy);
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        if (_doc is { IsValidObject: true })
            _doc.Close(false);
        File.Delete(_copy);
    }

    private List<T> Collect<T>(Func<T, bool>? where = null) where T : Element =>
        new FilteredElementCollector(_doc).OfClass(typeof(T)).Cast<T>().Where(where ?? (_ => true)).OrderBy(e => e.Id.Value).ToList();

    /// <summary>A service that records each list request and answers with <paramref name="choose"/>'s rows.</summary>
    private static RadKitUiService Recording(List<RadKitUiService.ListRequest> requests,
        Func<IReadOnlyList<SelectionListModel.Row>, IReadOnlyList<SelectionListModel.Row>?>? choose = null)
        => new(request =>
        {
            requests.Add(request);
            return choose?.Invoke(request.Model.Rows);
        });

    private static void AssertRows<T>(RadKitUiService.ListRequest request, IReadOnlyList<T> items, Func<T, string> label,
        Func<T, string?> subLabel) where T : Element
    {
        var rows = request.Model.Rows;
        Assert.That(rows.Select(r => r.Label), Is.EqualTo(items.Select(label)), "labels");
        Assert.That(rows.Select(r => r.SubLabel), Is.EqualTo(items.Select(subLabel)), "sub-labels");
        Assert.That(rows.Select(r => r.ElementIdValue), Is.EqualTo(items.Select(i => (long?)i.Id.Value)), "element ids");
        Assert.That(rows.Select(r => r.Group), Is.All.Null, "groups");
        Assert.That(request.Model.Groups(), Is.Empty);
        Assert.That(rows.Select(r => r.Checked), Is.All.False, "nothing pre-checked");
        Assert.That(request.GroupSelectorTitle, Is.Null);
        Assert.That(request.DefaultGroup, Is.Null);
    }

    [Test]
    public void SelectViews_OffersEachViewByName_WithItsViewType()
    {
        var views = Collect<View>(v => !v.IsTemplate);
        Assert.That(views, Is.Not.Empty, "the sample model has views");
        var requests = new List<RadKitUiService.ListRequest>();

        var chosen = Recording(requests, rows => [rows[0]]).SelectViews(views);

        var request = requests.Single();
        Assert.That(request.Title, Is.EqualTo("Select Views"));
        Assert.That(request.MultiSelect, Is.True);
        AssertRows(request, views, v => v.Name, v => v.ViewType.ToString());
        Assert.That(chosen!.Select(v => v.Id), Is.EqualTo(new[] { views[0].Id }), "the chosen row maps back to its view");
    }

    [Test]
    public void SelectViewTemplates_OffersEachTemplateByName_WithNoSubLabel()
    {
        var templates = Collect<View>(v => v.IsTemplate);
        Assert.That(templates, Is.Not.Empty, "the sample model has view templates");
        var requests = new List<RadKitUiService.ListRequest>();

        var chosen = Recording(requests).SelectViewTemplates(templates);

        var request = requests.Single();
        Assert.That(request.Title, Is.EqualTo("Select View Templates"));
        AssertRows(request, templates, v => v.Name, _ => null);
        Assert.That(chosen, Is.Null, "a cancel returns null");
    }

    [Test]
    public void SelectSheets_OffersEachSheetAsNumberAndName_AndPassesItsSettings()
    {
        var sheets = Collect<ViewSheet>();
        Assert.That(sheets, Is.Not.Empty, "the sample model has sheets");
        var requests = new List<RadKitUiService.ListRequest>();

        Recording(requests).SelectSheets(sheets, "Pick a sheet", multiSelect: false, prompt: "Which one?");

        var request = requests.Single();
        Assert.That((request.Title, request.MultiSelect, request.Prompt), Is.EqualTo(("Pick a sheet", false, "Which one?")));
        AssertRows(request, sheets, s => $"{s.SheetNumber} — {s.Name}", _ => null);
    }

    [Test]
    public void SelectLevels_ShowsEachElevation_InItsOwnModelsUnits()
    {
        // The sample copy is opened, not made active: the elevation must come from the level's own model, whatever
        // document is active (TASK-048).
        var levels = Collect<Level>();
        Assert.That(levels, Is.Not.Empty, "the sample model has levels");
        var requests = new List<RadKitUiService.ListRequest>();

        Recording(requests).SelectLevels(levels);

        var request = requests.Single();
        Assert.That(request.Title, Is.EqualTo("Select Levels"));
        AssertRows(request, levels, l => l.Name,
            l => UnitFormatUtils.Format(_doc.GetUnits(), SpecTypeId.Length, l.Elevation, forEditing: false));
    }
}
