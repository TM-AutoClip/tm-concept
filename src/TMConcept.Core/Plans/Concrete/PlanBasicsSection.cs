namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's opening (0.1.33): the bases a scene stands on, the overlay actions, the camera and the rules every plan keeps. 0.1.71: the
/// subtitles' bottom follows the frame (<see cref="PlanPromptContext.TextBottom"/>) and a historical state is shown with pins and paths, not by
/// colouring the modern country of today's borders.
/// </summary>
public sealed class PlanBasicsSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 10;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context) => string.Create(C, $"""
        You plan an animated explainer video that an app draws. For every scene choose what it stands on ("base") and write its beats:
        at most one per narration sentence, each with an optional camera move and overlay actions. The app draws everything; you only
        write JSON.
        Bases:
        - "image": the scene's generated picture (only for a scene that has one). Put anchors on the things the overlays point at, with
          "find" = what to look for in the picture in English ("the rope bridge") and your best guess of "x", "y" as fractions (0 left /
          top to 1 right / bottom).
        - "map": a map the app draws from real country borders. Give "region" [west, south, east, north] in degrees and anchors with the
          real "lon"/"lat" of places. Use it for journeys, routes, borders, battles, trade and spread.
        - "diagram": labelled boxes ("nodes" with x, y as fractions of the frame) and "links" between them. Use it for systems,
          processes, the parts of a machine, comparisons and timelines.
        - "title": a short statement or number card ("title").
        A scene that has a picture keeps "image" unless a map or a diagram explains it much better.
        Actions: "path" (from -> to through "via", a route that draws on; "walker" person/army/ship/caravan/rider/dot travels on it;
        "dashed" for an uncertain route), "arrow" (straight from -> to), "pin" (at, label), "label" (at, text), "highlight" (at, size),
        "country" (ISO 3166-1 alpha-3 code, map scenes only), "counter" (at, fromValue -> value, suffix), "text" (a short statement).
        The map's borders are today's: colour a country only when the scene means that modern country; for a historical state, empire,
        tribe or old region use pins, labels, highlights and paths at its real places instead (the Ottoman Empire is not today's Turkey).
        Camera of a beat: "focus" = an anchor or node id to centre ("" = the whole frame), "zoom" 1 to 2.2, "ease" = how it moves.
        Rules: every action points at anchors or nodes of its own scene; labels have at most three words and are in the video's
        language; keep the bottom free for subtitles (no anchor or node lower than y {context.TextBottom:0.##}); at most three actions per beat;
        every action shows what its sentence says; places, coordinates, dates and numbers must be real; one background (the same
        map region, the same diagram, title cards) fills at most 40% of the video; no beat repeats the shot before it with nothing new,
        and no scene opens on the shot the scene before ended on.

        """);
}
