namespace TMConcept.Core.Music;

/// <summary>
/// How an asked length is made by a model (music 1, 2 Dec 2026, the developer's "60 sn seçiliyken 20 sn üretip bırakıyor"; plan K21): one piece
/// when the model makes it at once, otherwise pieces of at most the model's longest, joined by a cross-fade, cut to exactly the asked length.
/// Words are never sung twice (a sung piece is one piece) and a model whose pieces are whole paid songs is not joined (a longer video loops
/// it). Pure: no file, no process.
/// </summary>
public interface IMusicLengthPlanner
{
    /// <summary>The plan of <paramref name="seconds"/> with a model of <paramref name="abilities"/>; <paramref name="sung"/> = the piece sings words.</summary>
    MusicLengthPlan Plan(IMusicAbilities abilities, int seconds, bool sung);
}
