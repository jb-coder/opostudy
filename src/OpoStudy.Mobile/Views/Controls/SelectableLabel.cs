namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// A <see cref="Label"/> whose text the user can select and copy (e.g. the SQL of a practical case statement).
/// MAUI has no such property, so on Android <c>SelectableLabelSupport</c> turns it on for this type.
/// </summary>
public sealed class SelectableLabel : Label
{
}
