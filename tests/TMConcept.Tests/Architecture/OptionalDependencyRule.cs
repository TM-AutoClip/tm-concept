using System.Reflection;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// No optional dependency (0.1.78): a service a constructor takes is required. A dependency that "may be missing" hid a missing registration
/// (the feature silently did nothing) and made every test choose what to leave out; now each one is registered in every host and the tests
/// pass shared fakes (tests/TMConcept.Tests/Support/Fakes). Three forms are caught: a service parameter that defaults to null
/// (<c>IService? service = null</c>); a service parameter of a public constructor of a class (not a record) annotated nullable
/// (<c>IService? service</c>, the constructor copes without it; a private constructor is the class's own state, not what the container or a
/// test gives); and a class with more than one public constructor where one leaves out a service another takes (it passes
/// null, a Null* or <see cref="TimeProvider.System"/> stand-in, or makes its own: the container quietly picks it when a registration is
/// missing, and ValidateOnBuild still passes; 0.1.78 review, PdfExtractor).
/// A service type is an interface (a list of one too), an abstract class (<see cref="TimeProvider"/>, a stream), a class of ours that is not
/// a record and either carries one of our interfaces or abstract bases or has behaviour (public methods, inherited ones too), or another
/// class that holds a resource (IDisposable: a process). A per-call progress callback (<see cref="IProgress{T}"/>) is not a dependency. A
/// data record may still carry a service that is absent on purpose (no recognizer, an unknown length), but the caller says so: the parameter
/// has no default.
/// </summary>
internal static class OptionalDependencyRule
{
    private const BindingFlags Constructors = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>
    /// The optional services of <paramref name="types"/>: <c>Type(parameter)</c> for a parameter that defaults to null or is annotated
    /// nullable, <c>Type: a constructor leaves out Service</c> for a constructor that takes fewer services than another.
    /// </summary>
    public static IReadOnlyList<string> Optional(IEnumerable<Type> types)
    {
        var checkedTypes = types.Where(t => t.IsClass && !ProductionTypes.IsGenerated(t)).ToList();
        var parameters = checkedTypes
            .SelectMany(t => t.GetConstructors(Constructors).SelectMany(c => c.GetParameters()).Select(p => (Type: t, Parameter: p)))
            .Where(x => IsService(x.Parameter.ParameterType)
                && (DefaultsToNull(x.Parameter) || (!IsRecord(x.Type) && x.Parameter.Member is ConstructorInfo { IsPublic: true } && IsNullable(x.Parameter))))
            .Select(x => $"{ProductionTypes.NameOf(x.Type)}({x.Parameter.Name})");
        return [.. parameters.Concat(checkedTypes.SelectMany(LeftOut)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }

    /// <summary>Whether <paramref name="type"/> is a service (see the class summary).</summary>
    public static bool IsService(Type type)
    {
        if (type.IsValueType || type == typeof(string) || type.IsArray || typeof(Delegate).IsAssignableFrom(type))
        {
            return false;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IProgress<>))
        {
            return false;
        }

        if (type.IsGenericType && type.Namespace is "System.Collections.Generic")
        {
            return type.GetGenericArguments().Any(IsService);
        }

        if (type.IsInterface)
        {
            return true;
        }

        if (type.IsAbstract)
        {
            return true;
        }

        if (!ProductionTypes.IsOurs(type.Assembly))
        {
            return typeof(IDisposable).IsAssignableFrom(type);
        }

        // 0.1.78 review: under interface -> abstract base -> sealed class the behaviour lives in the base (or in explicit interface
        // members), so a sealed service may declare no method of its own; what it carries and inherits decides, not what it declares.
        return !IsRecord(type) && (CarriesOurContract(type) || HasBehaviour(type));
    }

    private static bool DefaultsToNull(ParameterInfo parameter) => parameter.HasDefaultValue && parameter.DefaultValue is null;

    private static bool IsNullable(ParameterInfo parameter) =>
        // A context per parameter: NullabilityInfoContext is not thread-safe and the guardrail tests run in parallel.
        !parameter.ParameterType.IsValueType && new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Nullable;

    // The services one public constructor leaves out while another public constructor of the same class takes them.
    private static IEnumerable<string> LeftOut(Type type)
    {
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public);
        if (constructors.Length < 2 || IsRecord(type))
        {
            return [];
        }

        var services = constructors.Select(c => c.GetParameters().Select(p => p.ParameterType).Where(IsService).ToHashSet()).ToList();
        var all = services.SelectMany(s => s).ToHashSet();
        return services.SelectMany(s => all.Except(s)).Distinct()
            .Select(missing => $"{ProductionTypes.NameOf(type)}: a constructor leaves out {missing.Name}");
    }

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.Public) is not null;

    // Code layout 2: since every class carries an interface of ours (InterfaceBindingTests), a data class's read side (a contract of
    // properties only, e.g. IMusicTrack of MusicTrack) no longer makes it a service; a contract with a method (behaviour) still does.
    private static bool CarriesOurContract(Type type) =>
        type.GetInterfaces().Any(i => ProductionTypes.IsOurs(i.Assembly) && i.GetMethods().Any(m => !m.IsSpecialName))
        || Bases(type).Any(b => b.IsAbstract && ProductionTypes.IsOurs(b.Assembly));

    // A stored row or settings object (only properties, no behaviour) is data, not a service: its public methods, inherited ones included
    // (not object's), are all property accessors.
    private static bool HasBehaviour(Type type) =>
        type.GetMethods(BindingFlags.Instance | BindingFlags.Public).Any(m => !m.IsSpecialName && m.DeclaringType != typeof(object));

    private static IEnumerable<Type> Bases(Type type)
    {
        for (var b = type.BaseType; b is not null; b = b.BaseType)
        {
            yield return b;
        }
    }
}
