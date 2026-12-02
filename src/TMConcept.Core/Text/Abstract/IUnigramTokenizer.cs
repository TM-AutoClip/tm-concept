using System.Text;
using System.Text.Json;

namespace TMConcept.Core.Text;

/// <summary>The contract of <see cref="UnigramTokenizer"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IUnigramTokenizer
{
    /// <summary>Most tokens per text (the model's maximum sequence length).</summary>
    int MaxTokens { get; }

    /// <summary>Id of the unknown piece.</summary>
    int Unknown { get; }

    /// <summary>Id of &lt;s&gt;.</summary>
    int Start { get; }

    /// <summary>Id of &lt;/s&gt;.</summary>
    int End { get; }

    /// <summary>The ids of <paramref name="text"/> with &lt;s&gt; and &lt;/s&gt;.</summary>
    long[] Encode(string text);
}
