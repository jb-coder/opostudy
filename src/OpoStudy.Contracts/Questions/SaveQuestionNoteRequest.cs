namespace OpoStudy.Contracts.Questions;

/// <summary>Saves the user's note on a question. An empty, blank or <c>null</c> <paramref name="Text"/> deletes it; <paramref name="UpdatedAt"/> is when the user edited it (the latest edit wins).</summary>
public sealed record SaveQuestionNoteRequest(string? Text, DateTimeOffset UpdatedAt);
