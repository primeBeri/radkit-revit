using System;
using System.Collections.Generic;

namespace RadKit.Revit.Core.Services;

/// <summary>
/// Process-wide registry of Core-provided shared services exposed to modules through
/// <see cref="RadKit.Revit.SDK.IRadKitServiceProvider.GetService{T}"/>.
/// </summary>
/// <remarks>
/// Services are registered once at startup (see <c>App.OnStartup</c>) and are stateless
/// singletons. <see cref="RadKitServiceProvider.GetService{T}"/> resolves against this registry.
/// All access is on the Revit UI thread — no locking required.
/// </remarks>
internal static class CoreServices
{
    private static readonly Dictionary<Type, object> Services = new();

    /// <summary>Registers (or replaces) the implementation for service type <typeparamref name="T"/>.</summary>
    public static void Register<T>(T implementation) where T : class
        => Services[typeof(T)] = implementation;

    /// <summary>Returns the registered implementation for <typeparamref name="T"/>, or <see langword="null"/>.</summary>
    public static T? Get<T>() where T : class
        => Services.TryGetValue(typeof(T), out var service) ? service as T : null;
}
