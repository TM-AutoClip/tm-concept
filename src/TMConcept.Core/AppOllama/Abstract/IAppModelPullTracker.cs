using System.Globalization;
using TMConcept.Core.Tools;

namespace TMConcept.Core.AppOllama;

/// <summary>The contract of <see cref="AppModelPullTracker"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IAppModelPullTracker
{
    /// <summary>The share received so far (0–1).</summary>
    double Share { get; }

    /// <summary>Takes one progress line and gives the overall progress.</summary>
    ToolProgress Add(AppModelPullProgress line);
}
