using OpoStudy.Contracts.MockExams;
using OpoStudy.Domain.Quizzes;

namespace OpoStudy.Api.Features.Quizzes;

/// <summary>Parses the optional <c>confidence</c> field of the answer requests.</summary>
internal static class ConfidenceParser
{
    public const string ErrorMessage = "La confianza debe ser «Sure» o «Unsure».";

    /// <summary>Valid when <paramref name="value"/> is null or the name of an <see cref="AnswerConfidence"/>.</summary>
    public static bool TryParse(string? value, out AnswerConfidence? confidence)
    {
        confidence = null;
        if (value is null)
        {
            return true;
        }

        // Only the names are valid: Enum.TryParse would also accept numbers ("1") and flag lists ("Sure,Unsure").
        foreach (var name in Enum.GetNames<AnswerConfidence>())
        {
            if (string.Equals(name, value, StringComparison.OrdinalIgnoreCase))
            {
                confidence = Enum.Parse<AnswerConfidence>(name);
                return true;
            }
        }

        return false;
    }

    /// <summary>Parses a value that was already validated with <see cref="TryParse"/>; throws if it was not.</summary>
    public static AnswerConfidence? ParseValidated(string? value)
        => TryParse(value, out var confidence)
            ? confidence
            : throw new InvalidOperationException("The confidence was not validated before parsing it.");

    /// <summary>Validates the confidence of every answer and maps it by question; only the answers that have one are included.</summary>
    public static bool TryBuildMap(IEnumerable<MockExamAnswer> answers, out Dictionary<Guid, AnswerConfidence> map)
    {
        map = [];
        foreach (var answer in answers)
        {
            if (!TryParse(answer.Confidence, out var confidence))
            {
                return false;
            }

            if (confidence is { } value)
            {
                map[answer.QuestionId] = value;
            }
        }

        return true;
    }
}