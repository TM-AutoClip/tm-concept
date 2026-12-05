using System.Reflection;
using System.Reflection.Emit;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Plan 0.1.89 (orientation prep): a job's direction and target length are read only through <c>IJobShape</c>. This rule finds every method
/// body that calls the getter of <see cref="IProfile.Format"/>, <see cref="IProfile.TargetSecondsVertical"/> or
/// <see cref="IProfile.TargetSecondsHorizontal"/> (on <see cref="Profile"/> or <see cref="IProfile"/>; plan 0.1.90 split the one length into
/// one per direction). It reads the compiled IL, not the source text, so any variable name, a property pattern
/// (<c>profile is { TargetSeconds: &gt; 0 }</c>), a lambda, an expression tree (an EF query: <c>ldtoken</c> of the getter), a local function
/// and an async method are all seen; a finding is named after the
/// outermost hand-written type (a closure or a state machine counts as the class it was written in). Writing the fields (the setters) is
/// not a read.
/// </summary>
internal static class JobShapeReadRule
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly string[] Getters =
        ["get_" + nameof(IProfile.Format), "get_" + nameof(IProfile.TargetSecondsVertical), "get_" + nameof(IProfile.TargetSecondsHorizontal)];

    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => f.GetValue(null)).OfType<OpCode>().ToDictionary(o => o.Value);

    /// <summary>
    /// The reads in <paramref name="types"/> (nested and tool-made types included: they hold the lambdas and async bodies) as
    /// <c>OuterType: Profile.get_TargetSecondsVertical</c>, each once, in order.
    /// </summary>
    public static IReadOnlyList<string> Reads(IEnumerable<Type> types) =>
        [.. types.SelectMany(t => t.GetMethods(Members).Cast<MethodBase>().Concat(t.GetConstructors(Members)))
            .SelectMany(m => Called(m).Where(IsShapeGetter).Select(c => ProductionTypes.NameOf(Outermost(m.DeclaringType!)) + ": " + c.DeclaringType!.Name + "." + c.Name))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    private static bool IsShapeGetter(MethodBase method) =>
        (method.DeclaringType == typeof(Profile) || method.DeclaringType == typeof(IProfile)) && Getters.Contains(method.Name, StringComparer.Ordinal);

    private static Type Outermost(Type type)
    {
        var outer = type;
        while (outer.DeclaringType is { } parent)
        {
            outer = parent;
        }

        return outer;
    }

    /// <summary>
    /// The methods <paramref name="method"/>'s body calls (call, callvirt, newobj, ldftn, ldvirtftn) or takes the token of (ldtoken: an
    /// expression tree names a property's getter so, 0.1.89 review); none when it has no body.
    /// </summary>
    private static IEnumerable<MethodBase> Called(MethodBase method)
    {
        byte[]? il;
        try
        {
            il = method.GetMethodBody()?.GetILAsByteArray();
        }
        catch (InvalidOperationException)
        {
            il = null;
        }

        if (il is null)
        {
            yield break;
        }

        var typeArgs = method.DeclaringType is { IsGenericType: true } owner ? owner.GetGenericArguments() : null;
        var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
        var at = 0;
        while (at < il.Length)
        {
            var value = il[at] == 0xFE ? unchecked((short)(0xFE00 | il[at + 1])) : (short)il[at];
            at += il[at] == 0xFE ? 2 : 1;
            var code = OpCodesByValue[value];
            if (code.OperandType is OperandType.InlineMethod or OperandType.InlineTok
                && Resolve(method.Module, BitConverter.ToInt32(il, at), typeArgs, methodArgs) is { } called)
            {
                yield return called;
            }

            at += OperandSize(code.OperandType, il, at);
        }
    }

    /// <summary>The method a call or a token names; null for a type or a field token (ldtoken of those is never a getter).</summary>
    private static MethodBase? Resolve(Module module, int token, Type[]? typeArgs, Type[]? methodArgs)
    {
        try
        {
            return module.ResolveMember(token, typeArgs, methodArgs) as MethodBase;
        }
        catch (ArgumentException)
        {
            // A generic member the open context cannot close: never one of the profile's two getters.
            return null;
        }
    }

    private static int OperandSize(OperandType operand, byte[] il, int at) => operand switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, at)),
        _ => 4,
    };
}
