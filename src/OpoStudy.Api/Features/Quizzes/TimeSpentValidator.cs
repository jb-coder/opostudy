using OpoStudy.Contracts.MockExams;

namespace OpoStudy.Api.Features.Quizzes;

/// <summary>Validates the optional <c>timeSpentMs</c> field of the answer requests. The cap is applied by the domain.</summary>
internal static class TimeSpentValidator
{
    public const string ErrorMessage = "El tiempo de respuesta no puede ser negativo.";

    /// <summary>Valid when <paramref name="timeSpentMs"/> is null or not negative.</summary>
    public static bool IsValid(int? timeSpentMs) => timeSpentMs is null or >= 0;

    /// <summary>Maps the time of every answer that has one by question; <c>false</c> if any is negative.</summary>
    public static bool TryBuildMap(IEnumerable<MockExamAnswer> answers, out Dictionary<Guid, int> map)
    {
        map = [];
        foreach (var answer in answers)
        {
            if (!IsValid(answer.TimeSpentMs))
            {
                return false;
            }

            if (answer.TimeSpentMs is { } value)
            {
                map[answer.QuestionId] = value;
            }
        }

        return true;
    }
}
