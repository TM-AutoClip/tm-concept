namespace TMConcept.Storage.Database;

/// <summary>
/// How one kind of value is stored in a column (0.1.83, code layout): the type the app uses and the type written to the file. EF Core's
/// <c>ValueConverter</c> already has both members, so its subclasses of ours take this contract without new code.
/// </summary>
internal interface IColumnConverter
{
    /// <summary>The type the app uses.</summary>
    Type ModelClrType { get; }

    /// <summary>The type written to the column.</summary>
    Type ProviderClrType { get; }
}
