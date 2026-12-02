namespace TMConcept.Providers.Common;

/// <summary>Tells the screen how a chat call goes: sent, the answer growing (at most every few hundred milliseconds), done.</summary>
public interface IChatProgressReporter
{
    /// <summary>The request was sent.</summary>
    void Sent();

    /// <summary>The answer grew to <paramref name="textLength"/> characters; <paramref name="text"/> gives it when it is shown.</summary>
    void Line(int textLength, Func<string> text);

    /// <summary>The answer grew; <paramref name="visibleText"/> gives the part to show.</summary>
    void Line(Func<string> visibleText);

    /// <summary>The answer is complete.</summary>
    void Done(string text);
}
