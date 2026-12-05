using System.Reflection;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Collaborators through interfaces only (developer, 3 Dec 2026: "interfaceler üzerinden class gönderilmeli. class ı kullanan interface
/// üzerinden kullanmalı ki class değişimlerine açık olmalı"; group audit "kod düzeni", 0.1.95): no constructor of the app takes a concrete
/// service of ours, alone, in a list or behind a factory (<c>Func&lt;T&gt;</c>, <c>Lazy&lt;T&gt;</c>). A concrete service is a class of ours that is
/// not abstract and is a service by <see cref="OptionalDependencyRule.IsService"/> (data records and property-only data classes are not). A
/// logger's category (<c>ILogger&lt;T&gt;</c>) names its class and is not a dependency. A record's values are data, not collaborators, and a
/// class may name itself (a lease handing itself back to its release callback), as may a class nested in it (a part of it).
/// </summary>
internal static class ConcreteDependencyRule
{
    private const BindingFlags Constructors = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>The constructor parameters of <paramref name="types"/> that take a concrete service: <c>Type(parameter: Service)</c>.</summary>
    public static IReadOnlyList<string> Concrete(IEnumerable<Type> types) =>
    [
        .. types
            .Where(t => t.IsClass && !ProductionTypes.IsGenerated(t) && !IsRecord(t))
            .SelectMany(t => t.GetConstructors(Constructors).Where(c => !c.IsPrivate).SelectMany(c => c.GetParameters()).Select(p => (Type: t, Parameter: p)))
            .SelectMany(x => Taken(x.Parameter.ParameterType).Where(s => s != x.Type && s != x.Type.DeclaringType && IsConcreteService(s))
                .Select(s => $"{ProductionTypes.NameOf(x.Type)}({x.Parameter.Name}: {s.Name})"))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>Whether <paramref name="type"/> is a class of ours that is a service and not abstract.</summary>
    public static bool IsConcreteService(Type type) =>
        type.IsClass && !type.IsAbstract && !typeof(Delegate).IsAssignableFrom(type) && ProductionTypes.IsOurs(type.Assembly)
        && !ProductionTypes.IsGenerated(type) && OptionalDependencyRule.IsService(type);

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.Public) is not null;

    // The type and what it carries: a list's item, a factory's result, a lazy value; a logger's category is left out.
    private static IEnumerable<Type> Taken(Type type)
    {
        var element = type.IsArray ? type.GetElementType() : null;
        if (element is not null)
        {
            return Taken(element);
        }

        if (!type.IsGenericType)
        {
            return [type];
        }

        var definition = type.GetGenericTypeDefinition();
        if (definition.FullName?.StartsWith("Microsoft.Extensions.Logging.ILogger`", StringComparison.Ordinal) == true)
        {
            return [];
        }

        return [type, .. type.GetGenericArguments().SelectMany(Taken)];
    }
}
