using System.Collections.Concurrent;

using OpoStudy.Contracts.Offline;
using OpoStudy.Contracts.Questions;
using OpoStudy.Mobile.Core.Notes;
using OpoStudy.Mobile.Core.Offline;

namespace OpoStudy.Mobile.Core.Search;

/// <summary>
/// In-memory search over the offline copy: a question matches when every word of the search is the prefix of some word of its
/// statement, options, explanation or local note. The normalized words of each exam are cached until the version of the copy changes.
/// </summary>
public sealed class OfflineQuestionSearch(IOfflineContentStore content, IQuestionNoteStore notes) : IOfflineQuestionSearch
{
    /// <summary>Words that are not searched (the same short list as the server's Spanish configuration drops).</summary>
    private static readonly HashSet<string> StopWords =
        ["de", "la", "el", "los", "las", "y", "o", "en", "a", "un", "una", "del", "al", "por", "para", "con", "que", "se"];

    private readonly ConcurrentDictionary<Guid, ExamIndex> _indexes = new();

    public async Task<QuestionSearchResponse?> SearchAsync(Guid examId, string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        var offline = await content.GetAsync(examId, cancellationToken);
        if (offline is null)
        {
            return null;
        }

        var queryWords = SearchTextNormalizer.Words(text)
            .Where(w => (w.Length >= QuestionSearchTexts.MinLength || IsNumber(w)) && !StopWords.Contains(w))
            .Distinct()
            .ToArray();
        if (queryWords.Length == 0)
        {
            return new QuestionSearchResponse([], false);
        }

        var index = GetIndex(offline);
        var noteWords = await ReadNoteWordsAsync(examId, cancellationToken);

        var matches = new List<(IndexedQuestion Question, int Score)>();
        foreach (var question in index.Questions)
        {
            noteWords.TryGetValue(question.Question.Id, out var ownNoteWords);
            if (queryWords.All(q => HasPrefix(question.Words, q) || (ownNoteWords is not null && HasPrefix(ownNoteWords, q))))
            {
                matches.Add((question, queryWords.Count(q => HasPrefix(question.StatementWords, q))));
            }
        }

        var ordered = matches
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Question.Topic.Number)
            .ThenBy(m => m.Question.Position)
            .ToList();
        var results = ordered.Take(QuestionSearchTexts.MaxResults).Select(m => ToResult(m.Question)).ToList();
        return new QuestionSearchResponse(results, ordered.Count > QuestionSearchTexts.MaxResults);
    }

    /// <summary>
    /// A query word matches a word it is a prefix of; a number (e.g. the "5" of "RAID 5", which is kept even with one digit)
    /// only matches the same number, so "5" does not find "50" or "2015".
    /// </summary>
    private static bool HasPrefix(string[] words, string prefix)
    {
        var number = IsNumber(prefix);
        foreach (var word in words)
        {
            if (number ? word == prefix : word.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNumber(string word) => word.Length > 0 && word.All(char.IsAsciiDigit);

    private static QuestionSearchResultResponse ToResult(IndexedQuestion indexed)
    {
        var question = indexed.Question;
        return new QuestionSearchResultResponse(
            question.Id,
            indexed.Topic.Id,
            indexed.Topic.Number,
            indexed.Topic.Title,
            question.Statement,
            [.. question.Options.OrderBy(o => o.Order).Select(o => new QuestionSearchOptionResponse(o.Id, o.Text, o.IsCorrect))],
            string.IsNullOrWhiteSpace(question.Explanation) ? null : question.Explanation,
            string.IsNullOrWhiteSpace(question.LegalReference) ? null : question.LegalReference,
            question.SourceUrl);
    }

    private async Task<Dictionary<Guid, string[]>> ReadNoteWordsAsync(Guid examId, CancellationToken cancellationToken)
    {
        var all = await notes.ListAsync(examId, cancellationToken);
        return all.ToDictionary(n => n.QuestionId, n => Distinct(SearchTextNormalizer.Words(n.Text)));
    }

    private ExamIndex GetIndex(OfflineContentResponse offline)
    {
        if (_indexes.TryGetValue(offline.ExamId, out var cached) && cached.Version == offline.Version)
        {
            return cached;
        }

        var questions = new List<IndexedQuestion>();
        var position = 0;
        foreach (var topic in offline.Topics)
        {
            foreach (var question in topic.Questions)
            {
                var statement = SearchTextNormalizer.Words(question.Statement);
                var all = statement
                    .Concat(question.Options.SelectMany(o => SearchTextNormalizer.Words(o.Text)))
                    .Concat(SearchTextNormalizer.Words(question.Explanation));
                questions.Add(new IndexedQuestion(topic, question, position++, Distinct(statement), Distinct(all)));
            }
        }

        var index = new ExamIndex(offline.Version, questions);
        _indexes[offline.ExamId] = index;
        return index;
    }

    private static string[] Distinct(IEnumerable<string> words) => [.. words.Distinct()];

    private sealed record IndexedQuestion(
        OfflineTopicResponse Topic,
        OfflineQuestionResponse Question,
        int Position,
        string[] StatementWords,
        string[] Words);

    private sealed record ExamIndex(string Version, IReadOnlyList<IndexedQuestion> Questions);
}
