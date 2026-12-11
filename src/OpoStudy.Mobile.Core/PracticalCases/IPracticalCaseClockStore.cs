namespace OpoStudy.Mobile.Core.PracticalCases;

/// <summary>Local clock of practical cases (by case id, or by quiz id for the test format), kept per signed-in user.</summary>
public interface IPracticalCaseClockStore
{
    /// <summary>The saved clock, or <c>null</c> when there is none, it is corrupt or nobody is signed in.</summary>
    PracticalCaseClock? Find(Guid id);

    /// <summary>Saves the clock. Without a signed-in user it does nothing.</summary>
    void Save(Guid id, PracticalCaseClock clock);

    void Delete(Guid id);

    /// <summary>The last choice of the countdown switch (<c>false</c> if never chosen).</summary>
    bool GetCountdownDefault();

    void SetCountdownDefault(bool enabled);
}
