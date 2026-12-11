namespace OpoStudy.Api.Features.Flashcards;

/// <summary>
/// How many candidates a deck scans (section <c>Flashcards</c>). Eligibility is a C# rule that cannot be translated to SQL,
/// so the candidates are scanned in memory in batches of <see cref="ScanBatchSize"/>, at most <see cref="MaxScanPasses"/> times.
/// </summary>
internal sealed class FlashcardsOptions
{
    public const string SectionName = "Flashcards";

    public int ScanBatchSize { get; set; } = 500;

    public int MaxScanPasses { get; set; } = 4;
}
