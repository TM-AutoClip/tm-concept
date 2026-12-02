using Avalonia;

namespace TMConcept.Desktop.Controls;

/// <summary>What <see cref="AspectBox"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IAspectBox
{
    /// <summary>Height ÷ width.</summary>
    double Ratio { get; set; }

    /// <summary>The size for <paramref name="width"/> within <paramref name="height"/> (an unbounded width keeps the child's own size).</summary>
    Size SizeFor(double width, double height);
}
