namespace OpoStudy.Mobile.Core.Tests;

/// <summary>Runs its tests alone, after the parallel ones: they subscribe to a static event.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class StaticErrorEventGroup
{
    public const string Name = "StaticErrorEvent";
}
