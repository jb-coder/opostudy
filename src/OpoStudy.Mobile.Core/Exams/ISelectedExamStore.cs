namespace OpoStudy.Mobile.Core.Exams;

/// <summary>The exam the user chose, remembered on the device between sessions.</summary>
public sealed record SelectedExam(Guid ExamId, string ExamName);

/// <summary>Stores the selected exam together with the user it belongs to.</summary>
public interface ISelectedExamStore
{
    /// <summary>The saved exam of <paramref name="userId"/>; null when there is none, it cannot be read or it belongs to another user.</summary>
    SelectedExam? Find(string userId);

    void Save(string userId, Guid examId, string examName);

    void Clear();
}
