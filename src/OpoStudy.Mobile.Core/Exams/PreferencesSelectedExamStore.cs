using System.Text.Json;

using OpoStudy.Mobile.Core.Reminders;

namespace OpoStudy.Mobile.Core.Exams;

/// <summary><see cref="ISelectedExamStore"/> over <see cref="IPreferencesStore"/>. Unreadable values count as no selection.</summary>
public sealed class PreferencesSelectedExamStore(IPreferencesStore preferences) : ISelectedExamStore
{
    internal const string Key = "exam.selected";

    public SelectedExam? Find(string userId)
    {
        ArgumentNullException.ThrowIfNull(userId);

        var json = preferences.GetString(Key);
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            var stored = JsonSerializer.Deserialize(json, SelectedExamJsonContext.Default.StoredSelectedExam);
            return stored is { UserId: not null, ExamName: not null } && stored.UserId == userId
                ? new SelectedExam(stored.ExamId, stored.ExamName)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Save(string userId, Guid examId, string examName)
    {
        ArgumentNullException.ThrowIfNull(userId);
        ArgumentNullException.ThrowIfNull(examName);

        preferences.SetString(
            Key,
            JsonSerializer.Serialize(new StoredSelectedExam(userId, examId, examName), SelectedExamJsonContext.Default.StoredSelectedExam));
    }

    public void Clear() => preferences.Remove(Key);
}
