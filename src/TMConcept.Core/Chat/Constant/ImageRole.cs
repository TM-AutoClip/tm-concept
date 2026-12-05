namespace TMConcept.Core.Chat;

/// <summary>
/// What an image sent to a chat model shows (plan 0.1.95): the person image guard (<see cref="Security.IPersonImageGuard"/>) reads it, so
/// every <see cref="ImagePart"/> names its role where it is made (the record has no default role). New values are added at the end.
/// </summary>
public enum ImageRole
{
    /// <summary>A picture the app or a model made (a scene picture, a frame of the rendered video): no real person's photo.</summary>
    Content = 0,

    /// <summary>A page of a document the user added (a scanned or rendered PDF page) read for its text.</summary>
    Page = 1,

    /// <summary>
    /// A photo whose subject is a person or a face (a reference of a real person): never sent to a free-tier model by default, and never to
    /// a model whose terms forbid it.
    /// </summary>
    Person = 2,
}
