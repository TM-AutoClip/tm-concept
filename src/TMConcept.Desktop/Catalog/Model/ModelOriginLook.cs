namespace TMConcept.Desktop.Catalog;

/// <summary>
/// What the model lists say about a model of one <see cref="Core.Models.ModelOrigin"/> (0.1.65, B10 of the code layout report: before, the
/// step list's label, the notes' "where it runs" line and the "not offered now" reason were each an if-chain on the origin). Data only; the
/// one table is <see cref="ModelOriginLooks"/>, a new origin is a new row.
/// </summary>
/// <param name="WhereKey">The notes' "where it runs" line (an online provider's line takes the provider's name as <c>{0}</c>).</param>
/// <param name="FreeKey">The label's "free" words after the name; null = a paid provider: the label shows the provider and its price.</param>
/// <param name="ShowsCardClass">The label names the model's graphics card class.</param>
/// <param name="InstallPrefix">The component code prefix whose install state the label shows ("not installed"); null = none shown.</param>
/// <param name="UnavailableKey">Why a saved model of this origin is not offered now; null = the catalog's or the language's reason.</param>
public sealed record ModelOriginLook(string WhereKey, string? FreeKey, bool ShowsCardClass, string? InstallPrefix, string? UnavailableKey) : IModelOriginLook;
