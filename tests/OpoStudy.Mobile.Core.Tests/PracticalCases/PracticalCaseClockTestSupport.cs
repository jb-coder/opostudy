using OpoStudy.Mobile.Core.PracticalCases;

namespace OpoStudy.Mobile.Core.Tests.PracticalCases;

/// <summary>In-memory <see cref="IPracticalCaseClockStore"/>.</summary>
internal sealed class FakeClockStore : IPracticalCaseClockStore
{
    public Dictionary<Guid, PracticalCaseClock> Clocks { get; } = [];

    public bool CountdownDefault { get; set; }

    public PracticalCaseClock? Find(Guid id) => Clocks.GetValueOrDefault(id);

    public void Save(Guid id, PracticalCaseClock clock) => Clocks[id] = clock;

    public void Delete(Guid id) => Clocks.Remove(id);

    public bool GetCountdownDefault() => CountdownDefault;

    public void SetCountdownDefault(bool enabled) => CountdownDefault = enabled;
}
