namespace ConsumerHelper;

/// <summary>Uses a Revit API type, so the compiler keeps the RevitAPI reference this fixture exists for.</summary>
public static class ElementNames
{
    public static string Of(Autodesk.Revit.DB.Element element) => element.Name;
}
