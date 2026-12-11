using System.Text.Json.Serialization;

namespace OpoStudy.Mobile.Core.PracticalCases;

/// <summary>Source-generated JSON metadata for the practical case draft and clock (no reflection).</summary>
[JsonSerializable(typeof(PracticalCaseDraft))]
[JsonSerializable(typeof(PracticalCaseClock))]
internal sealed partial class PracticalCaseDraftJsonContext : JsonSerializerContext;
