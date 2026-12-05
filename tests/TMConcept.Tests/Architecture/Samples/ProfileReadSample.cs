using System.Linq.Expressions;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests.Architecture.Samples;

/// <summary>
/// Reads a job's shape from the profile itself, in a property pattern, in a lambda and in an expression tree (an EF query's shape: the getter
/// only by its token, 0.1.89 review): the job shape rule must catch all three getters.
/// </summary>
public sealed class ProfileReadSample : ISampleContract
{
    private static Expression<Func<IProfile, bool>> Long() => p => p.TargetSecondsHorizontal > 60;

    /// <inheritdoc />
    public int Value => Seconds(new Profile()) + Long().Parameters.Count;

    private static int Seconds(IProfile profile)
    {
        var tall = new Func<IProfile, bool>(p => p.Format == VideoFormat.Vertical);
        return profile is Profile { TargetSecondsVertical: > 0 } && tall(profile) ? 1 : 0;
    }
}
