namespace TMConcept.Core.Images;

/// <summary>
/// A text written over a picture by the program (plan 0.1.93: the model draws the cover's picture, the program writes its words, so every
/// letter is right). <see cref="Background"/> is the drawn picture (any size: it is scaled to fill <see cref="Width"/>×<see cref="Height"/>
/// and cut in the middle), <see cref="Output"/> the JPEG written, <see cref="Text"/> the words as written (their case is kept: a Turkish
/// "ı" never turns into a dotted capital), <see cref="Zone"/> the band they go in, <see cref="Language"/> the language they are written in
/// (it picks a font that draws its script: <see cref="Styles.IStyleResolver.CoverFont"/>).
/// </summary>
public sealed record TextLayerRequest(string Background, string Output, int Width, int Height, string Text, TextZone Zone, string Language)
    : ITextLayerRequest;
