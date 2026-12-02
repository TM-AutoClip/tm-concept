using TMConcept.Core.Channels;
using TMConcept.Core.References;
using TMConcept.Core.Speech;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.ProfileForm;

/// <summary>
/// The words of a "Kanaldan esinlen" draft (0.1.53; big classes 2: a part of <see cref="ChannelInspirationViewModel"/>), in the interface
/// language: the names it suggests, the plain channel content written from the numbers, the notes on what was measured and what is not sure,
/// the template's tempo line and a step of the look.
/// </summary>
public interface IChannelDraftText
{
    /// <summary>The channel's name, or "unnamed channel" when the listing has none.</summary>
    string ChannelName(ChannelInspiration inspiration);

    /// <summary>The new profile's suggested name ("&lt;channel&gt; esinli"), cut to the longest profile name.</summary>
    string ProfileName(string channel);

    /// <summary>The template draft's suggested name, cut to the longest template name.</summary>
    string TemplateName(string channel);

    /// <summary>The channel content drafted from the numbers alone (format, length, tempo), until the model writes one.</summary>
    string Numbers(ChannelInspiration inspiration);

    /// <summary>What was listed and measured and what the draft is not sure about, one line each.</summary>
    IReadOnlyList<string> Notes(ChannelInspiration inspiration, bool fetchPhoto);

    /// <summary>"Tempo: Tight · 4.2 cuts in 10 s · camera on 45 % of shots".</summary>
    string TemplateSummary(ReferenceTempoProfile tempo, NarrationTempo suggested);

    /// <summary>The line of a step of the look ("Sample 2 of 3", "Reading the channel").</summary>
    string Step(ChannelProgress progress);
}
