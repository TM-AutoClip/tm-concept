using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary><see cref="IProviderSignIns"/> over every registered <see cref="IProviderSignIn"/>, asked in their order.</summary>
public sealed class ProviderSignIns(IEnumerable<IProviderSignIn> signIns) : IProviderSignIns
{
    private readonly IReadOnlyList<IProviderSignIn> _signIns = signIns.ToList();

    /// <inheritdoc />
    public async Task<IProviderSignIn?> SignedInAsync(string provider, CancellationToken cancellationToken)
    {
        foreach (var signIn in _signIns.Where(s => s.Provider == provider))
        {
            if (await signIn.IsSignedInAsync(cancellationToken).ConfigureAwait(false))
            {
                return signIn;
            }
        }

        return null;
    }
}
