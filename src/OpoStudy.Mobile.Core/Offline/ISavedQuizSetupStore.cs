namespace OpoStudy.Mobile.Core.Offline;

/// <summary>Saved custom quiz configurations of the signed-in user. Without a session nothing is read.</summary>
public interface ISavedQuizSetupStore
{
    /// <summary>Most recently used first (never used last), then by name.</summary>
    Task<IReadOnlyList<SavedQuizSetup>> ListAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Saves the configuration, trimming its name. Throws <see cref="SavedQuizSetupException"/> if a rule fails.</summary>
    Task AddAsync(SavedQuizSetup setup, CancellationToken cancellationToken = default);

    Task RenameAsync(Guid id, string name, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task MarkUsedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Deletes every configuration of the user, for every exam.</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken cancellationToken = default);
}