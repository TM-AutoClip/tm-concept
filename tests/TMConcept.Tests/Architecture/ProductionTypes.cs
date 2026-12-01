using System.Reflection;
using System.Runtime.CompilerServices;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// The types of the app's own assemblies (the seven projects under <c>src/</c>) for the architecture guardrails (0.1.78), and the one rule
/// for what tool-made code is: excluded only by attribute, never by a list of names.
/// </summary>
internal static class ProductionTypes
{
    /// <summary>The assemblies under <c>src/</c>.</summary>
    public static IReadOnlyList<Assembly> Assemblies { get; } =
    [
        typeof(TMConcept.Core.Paths.IAppPaths).Assembly,
        typeof(TMConcept.Providers.Endpoints.EndpointTransport).Assembly,
        typeof(TMConcept.Engines.Images.SdCppImageEngine).Assembly,
        typeof(TMConcept.Speech.Speech.SpeechWorker).Assembly,
        typeof(TMConcept.Storage.Database.ConceptDatabase).Assembly,
        typeof(TMConcept.Documents.Mcp.McpStdioChannel).Assembly,
        typeof(TMConcept.Desktop.Composition.DesktopServices).Assembly,
    ];

    /// <summary>Every type of <see cref="Assemblies"/>, nested ones too.</summary>
    public static IReadOnlyList<Type> All { get; } = [.. Assemblies.SelectMany(TypesOf)];

    /// <summary>The version of the app (Directory.Build.props), for the dates the guardrails set.</summary>
    public static Version AppVersion { get; } = Of(typeof(TMConcept.Core.Paths.IAppPaths).Assembly);

    /// <summary>The three-part version of <paramref name="assembly"/>.</summary>
    public static Version Of(Assembly assembly)
    {
        var version = assembly.GetName().Version ?? throw new InvalidOperationException(assembly.GetName().Name + " has no version.");
        return new Version(version.Major, version.Minor, version.Build);
    }

    /// <summary>The types of <paramref name="assembly"/> (those that load).</summary>
    public static IEnumerable<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }

    /// <summary>
    /// Whether <paramref name="type"/> (or a type it is nested in) was written by a tool, not by hand: [CompilerGenerated] (closures, state
    /// machines, anonymous types), [GeneratedCode] (source generators, the XAML compiler), and EF Core's migrations, model snapshot and
    /// compiled model: [Migration] or [DbContext] only on a class that derives from EF's <c>Migration</c>, <c>ModelSnapshot</c> or
    /// <c>RuntimeModel</c> (0.1.78 review: the attribute alone on a hand-written class does not take it out of the guardrails). The compiler's
    /// own marker flag counts the same: the grouping and marker types of a C# 14 <c>extension</c> block carry <c>specialname</c> instead of an
    /// attribute.
    /// </summary>
    public static bool IsGenerated(Type type)
    {
        for (var t = type; t is not null; t = t.DeclaringType)
        {
            if (t.IsSpecialName || t.IsDefined(typeof(CompilerGeneratedAttribute), false) || t.IsDefined(typeof(System.CodeDom.Compiler.GeneratedCodeAttribute), false)
                || IsEfMade(t))
            {
                return true;
            }
        }

        return false;
    }

    // EF Core's tool-made classes: the attribute and the base class EF generates them with, both by name (the tests do not load EF's types).
    private static bool IsEfMade(Type type) =>
        type.GetCustomAttributesData().Any(a => a.AttributeType.FullName is "Microsoft.EntityFrameworkCore.Migrations.MigrationAttribute"
            or "Microsoft.EntityFrameworkCore.Infrastructure.DbContextAttribute")
        && BaseNames(type).Any(n => n is "Microsoft.EntityFrameworkCore.Migrations.Migration"
            or "Microsoft.EntityFrameworkCore.Infrastructure.ModelSnapshot" or "Microsoft.EntityFrameworkCore.Metadata.RuntimeModel");

    private static IEnumerable<string> BaseNames(Type type)
    {
        for (var b = type.BaseType; b is not null; b = b.BaseType)
        {
            yield return b.FullName ?? b.Name;
        }
    }

    /// <summary>Whether <paramref name="type"/> is a static class.</summary>
    public static bool IsStatic(Type type) => type.IsClass && type.IsAbstract && type.IsSealed;

    /// <summary>Whether <paramref name="assembly"/> is one of ours (TMConcept, the desktop app's own name, or TMConcept.*).</summary>
    public static bool IsOurs(Assembly assembly) =>
        assembly.GetName().Name is { } name && (name == "TMConcept" || name.StartsWith("TMConcept.", StringComparison.Ordinal));

    /// <summary>The name a list file uses for <paramref name="type"/> (nested types with '+').</summary>
    public static string NameOf(Type type) => type.FullName ?? type.Name;
}
