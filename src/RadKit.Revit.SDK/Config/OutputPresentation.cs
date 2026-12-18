namespace RadKit.Revit.SDK.Config;

/// <summary>
/// How a command's output is presented when the command succeeds (TASK-394). A command that throws, or ends
/// <c>Failed</c> having written output, always opens the Output window, whatever is set. HUML field:
/// <c>output: toast</c>, at module level and per button or dropdown item (kebab-case, via
/// <c>HumlNamingPolicy.KebabCase</c>). Unset inherits: a button the module's value, the module Core's default, a toast.
/// The user's <c>always-open-output</c> setting in <c>config.huml</c> overrides every module.
/// </summary>
public enum OutputPresentation
{
    /// <summary>
    /// A small notice on Revit's frame naming the command and its first line of output, which goes away by itself;
    /// clicking it opens the Output window at that command's output. Core's default.
    /// </summary>
    Toast,

    /// <summary>The Output window opens as soon as the command writes: for output the user needs to read or act on.</summary>
    Window,
}
