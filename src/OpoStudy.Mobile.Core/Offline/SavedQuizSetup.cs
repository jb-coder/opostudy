using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Core.Offline;

/// <summary>
/// A named configuration of the custom quiz screen, kept only on the device.
/// <paramref name="TopicIds"/> is <c>null</c> when it covers the whole exam.
/// </summary>
public sealed record SavedQuizSetup(
    Guid Id,
    Guid ExamId,
    string Name,
    IReadOnlyList<Guid>? TopicIds,
    CustomQuizFilterChoice Filter,
    int QuestionCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastUsedAt);

/// <summary>A saved configuration broke a rule (name, duplicates or limit). The message is for the user.</summary>
public sealed class SavedQuizSetupException(string message) : Exception(message)
{
    public const int MaxNameLength = 40;

    public const int MaxPerExam = 20;

    public const string InvalidName = "El nombre debe tener entre 1 y 40 caracteres.";

    public const string DuplicateName = "Ya tienes una configuración con ese nombre.";

    public const string TooMany = "Puedes guardar hasta 20 configuraciones. Borra alguna para guardar otra.";
}