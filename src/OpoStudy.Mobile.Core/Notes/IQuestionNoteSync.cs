namespace OpoStudy.Mobile.Core.Notes;

/// <summary>Sends the pending notes and brings the server's ones. One operation at a time. It never logs user ids or note texts.</summary>
public interface IQuestionNoteSync
{
    /// <summary>
    /// Sends every pending note of the user, oldest edit first, and stops at the first connectivity or retryable error.
    /// Returns whether notes are still pending. It does not throw (except for the caller's cancellation).
    /// </summary>
    Task<bool> FlushAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the notes that are not pending with the server's list. Connectivity errors are ignored.
    /// It does not throw (except for the caller's cancellation).
    /// </summary>
    Task PullAsync(CancellationToken cancellationToken = default);
}
