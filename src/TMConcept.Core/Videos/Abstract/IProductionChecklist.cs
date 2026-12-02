namespace TMConcept.Core.Videos;

/// <summary>The contract of <see cref="ProductionChecklist"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IProductionChecklist
{
    /// <summary>The gaps of <paramref name="facts"/>, required ones first.</summary>
    IReadOnlyList<ProductionGap> Gaps(ChecklistFacts facts);

    /// <summary>"Produce" is off: a required gap is open (optional ones never turn it off, skipped or not).</summary>
    bool Blocks(IReadOnlyList<ProductionGap> gaps);

    /// <summary>The gaps still shown: required ones always, optional ones until they are skipped (by code).</summary>
    IReadOnlyList<ProductionGap> Open(IReadOnlyList<ProductionGap> gaps, IReadOnlySet<string> skipped);

    /// <summary>The key a skip is kept under (the code, with the detail when there is one).</summary>
    string Key(ProductionGap gap);

    /// <summary>
    /// A music gap of <paramref name="gaps"/> that was skipped: the video is made without its template's music (this video's snapshot only; the
    /// template keeps its file). True when the snapshot was changed. Only a source whose music is the user's own file has such a gap (S2:
    /// <see cref="Music.IMusicSourceHandler.UserFile"/>).
    /// </summary>
    bool WithoutMusic(Styles.IMusicSettings? snapshot, IReadOnlyList<ProductionGap> gaps, IReadOnlySet<string> skipped, Music.IMusicSourceCatalog sources);
}
