using Avalonia;

namespace TMConcept.Desktop.Controls;

/// <summary>What <see cref="AdaptiveSplitPanel"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IAdaptiveSplitPanel
{
    /// <summary>The narrowest width at which the children stand side by side.</summary>
    double Breakpoint { get; set; }

    /// <summary>The first child's share of the width when side by side (0–1).</summary>
    double Ratio { get; set; }

    /// <summary>The first child's share of the height when stacked (0–1).</summary>
    double StackedRatio { get; set; }

    /// <summary>When stacked, the first child takes only the height it needs (at most <see cref="StackedRatio"/>); the second one the rest.</summary>
    bool FitFirst { get; set; }

    /// <summary>Below this height the children stand side by side whatever the width (0 = never).</summary>
    double WideBelowHeight { get; set; }

    /// <summary>The gap between the children, across or down.</summary>
    double Spacing { get; set; }

    /// <summary>Whether the children stand side by side at <paramref name="width"/> (an unbounded width counts as wide).</summary>
    bool IsWideAt(double width);

    /// <summary>Whether the children stand side by side in <paramref name="size"/> (wide enough, or too low to stack).</summary>
    bool IsWideAt(Size size);
}
