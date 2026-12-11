namespace OpoStudy.Mobile.Core.Notes;

/// <summary>
/// The notes of the signed-in user (<c>IAuthService.UserId</c>) in the local database. The app always reads notes from here, online or not;
/// a change is saved as pending and sent in the background (see <see cref="IQuestionNoteSync"/>). Without a session nothing is read or written.
/// </summary>
public interface IQuestionNoteStore
{
    /// <summary>Raised with the question id after a note is saved or deleted.</summary>
    event EventHandler<Guid>? Changed;

    /// <summary>The text of the note, or <c>null</c> when the question has none.</summary>
    Task<string?> GetAsync(Guid questionId, CancellationToken cancellationToken = default);

    /// <summary>The notes of those questions by question id; questions without a note are not in the dictionary.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetManyAsync(IReadOnlyCollection<Guid> questionIds, CancellationToken cancellationToken = default);

    /// <summary>The notes of the exam, most recently edited first.</summary>
    Task<IReadOnlyList<LocalQuestionNote>> ListAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>How many notes the user has in the exam.</summary>
    Task<int> CountAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the note of the question as pending to send. The text is trimmed; empty or <c>null</c> deletes the note.
    /// Throws <see cref="QuestionNoteException"/> when the text is too long or the note would be the 2001st.
    /// </summary>
    Task SaveAsync(QuestionNoteDraft draft, string? text, CancellationToken cancellationToken = default);

    /// <summary>Notes (or deletions) of the user not yet sent.</summary>
    Task<int> PendingCountAsync(CancellationToken cancellationToken = default);

    /// <summary>Deletes every local note of the user (when the account is deleted, when there is no session to read the id from).</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default);
}
