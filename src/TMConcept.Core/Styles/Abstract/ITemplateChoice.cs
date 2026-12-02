namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="TemplateChoice"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITemplateChoice
{
    /// <summary>The template's id; null = none chosen (nothing is produced until one is).</summary>
    Guid? TemplateId { get; }
}
