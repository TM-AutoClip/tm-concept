namespace TMConcept.Tests.Architecture;

/// <summary>
/// The interface rule (developer, 1 Dec 2026: "interface'e bağlanmayan sınıf kalmaz"): every class and record that is not static and not
/// tool-made implements, itself or through its base chain, at least one interface declared in one of our assemblies (TMConcept, TMConcept.*).
/// </summary>
internal static class InterfaceBindingRule
{
    /// <summary>The classes of <paramref name="types"/> that carry no interface of ours, by name.</summary>
    public static IReadOnlyList<string> Unbound(IEnumerable<Type> types) =>
    [
        .. types
            .Where(t => t.IsClass && !ProductionTypes.IsStatic(t) && !typeof(Delegate).IsAssignableFrom(t) && !ProductionTypes.IsGenerated(t))
            .Where(t => !t.GetInterfaces().Any(i => ProductionTypes.IsOurs(i.Assembly)))
            .Select(ProductionTypes.NameOf)
            .Order(StringComparer.Ordinal),
    ];
}
