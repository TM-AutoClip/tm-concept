namespace TMConcept.Desktop.Guides;

/// <summary>One step of a step-by-step guide (plan 0.1.98): its heading and its text as language keys, and the page it is done on.</summary>
public interface IGuideStep
{
    /// <summary>The language key of the step's short heading.</summary>
    string TitleKey { get; }

    /// <summary>The language key of what to do in this step.</summary>
    string TextKey { get; }

    /// <summary>The page the step is done on (null = in this app).</summary>
    Uri? Link { get; }
}
