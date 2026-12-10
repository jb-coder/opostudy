using System.Text.Json.Nodes;

namespace OpoStudy.Infrastructure.Tests.Content;

/// <summary>Writes a content tree into a temporary directory, deleted on dispose.</summary>
internal sealed class TempContent : IDisposable
{
    public TempContent()
    {
        Root = Path.Combine(Path.GetTempPath(), "opostudy-content-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public void Write(string relativePath, string json)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    public void WriteExam(string slug, params (string Slug, int Number)[] topics) =>
        Write($"exams/{slug}/exam.json", ExamJson(slug, topics));

    public void WriteTopic(string exam, string topic, params string[] questionJson) =>
        Write($"exams/{exam}/topics/{topic}.json", TopicJson(topic, questionJson));

    public void WritePracticalCase(string exam, string name, string json) =>
        Write($"exams/{exam}/practical-cases/{name}.json", json);

    /// <summary>A valid practical case with <paramref name="partCount"/> parts of two criteria each (3 + 2 points).</summary>
    public static string PracticalCaseJson(string key, int partCount = 2, int points = 3, string title = "Supuesto", string? section = null)
    {
        var parts = Enumerable.Range(0, partCount).Select(i => (JsonNode)new JsonObject
        {
            ["statement"] = "Apartado " + i,
            ["modelAnswer"] = "Respuesta modelo " + i,
            ["criteria"] = new JsonArray(
                new JsonObject { ["description"] = "Criterio A" + i, ["points"] = points },
                new JsonObject { ["description"] = "Criterio B" + i, ["points"] = 2 }),
        });
        var json = new JsonObject
        {
            ["key"] = key,
            ["title"] = title,
            ["statement"] = "Enunciado del supuesto",
            ["estimatedMinutes"] = 30,
            ["parts"] = new JsonArray([.. parts]),
        };
        if (section is not null)
        {
            json["section"] = section;
        }

        return json.ToJsonString();
    }

    /// <summary>A valid test practical case with <paramref name="questionCount"/> questions keyed <c>{key}/01</c>, <c>{key}/02</c>…</summary>
    public static string PracticalTestCaseJson(string key, int questionCount = 5, string? section = null, Func<int, string>? questionKey = null)
    {
        var questions = Enumerable.Range(1, questionCount)
            .Select(i => JsonNode.Parse(QuestionJson(questionKey?.Invoke(i) ?? $"{key}/{i:00}", statement: "¿Pregunta " + i + "?"))!);
        var json = new JsonObject
        {
            ["key"] = key,
            ["title"] = "Supuesto tipo test",
            ["statement"] = "Enunciado común del supuesto",
            ["estimatedMinutes"] = 30,
            ["questions"] = new JsonArray([.. questions]),
        };
        if (section is not null)
        {
            json["section"] = section;
        }

        return json.ToJsonString();
    }

    public void WriteOfficialExam(string exam, string slug, string json) =>
        Write($"exams/{exam}/official-exams/{slug}.json", json);

    /// <summary>
    /// A valid official exam: part 1 with 3 ordinary questions (1-3) and a reserve (101), part 2 with 2 ordinary (4-5) and a reserve (102),
    /// 6 as total pass score and the case "A" on question 4. Mutate the node to build invalid ones.
    /// </summary>
    public static JsonObject OfficialExamNode(string slug)
    {
        (int Number, int Part, bool Reserve)[] layout = [(1, 1, false), (2, 1, false), (3, 1, false), (101, 1, true), (4, 2, false), (5, 2, false), (102, 2, true)];
        var questions = layout.Select(q =>
        {
            var node = JsonNode.Parse(QuestionJson("ignored", statement: $"¿Pregunta {q.Number}?"))!.AsObject();
            node.Remove("key");
            var result = new JsonObject
            {
                ["number"] = q.Number,
                ["part"] = q.Part,
                ["reserve"] = q.Reserve,
                ["annulled"] = false,
            };
            if (q.Number == 4)
            {
                result["case"] = "A";
            }

            foreach (var (name, value) in node.ToArray())
            {
                node.Remove(name);
                result[name] = value;
            }

            result["outdatedNote"] = null;
            return (JsonNode)result;
        });
        return new JsonObject
        {
            ["slug"] = slug,
            ["title"] = "Examen oficial de prueba",
            ["organization"] = "Junta de Andalucía",
            ["callReference"] = "Acceso libre, OEP 2023",
            ["heldOn"] = "2025-02-22",
            ["durationMinutes"] = 60,
            ["passScore"] = 6,
            ["sources"] = new JsonArray(new JsonObject { ["label"] = "Cuestionario", ["url"] = "https://example.org/cuestionario.pdf" }),
            ["parts"] = new JsonArray(
                new JsonObject { ["number"] = 1, ["title"] = "Primera parte", ["ordinaryCount"] = 3, ["maxScore"] = 6, ["passScore"] = 2, ["penaltyDivisor"] = 3 },
                new JsonObject { ["number"] = 2, ["title"] = "Segunda parte", ["ordinaryCount"] = 2, ["maxScore"] = 4, ["penaltyDivisor"] = 3 }),
            ["cases"] = new JsonArray(new JsonObject { ["code"] = "A", ["title"] = "Supuesto A", ["statement"] = "Texto común del supuesto A" }),
            ["questions"] = new JsonArray([.. questions]),
        };
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);

    public static string ExamJson(string slug, params (string Slug, int Number)[] topics) =>
        new JsonObject
        {
            ["slug"] = slug,
            ["name"] = "Programador Informático",
            ["organization"] = "Diputación Provincial de Málaga",
            ["group"] = "C1",
            ["topics"] = new JsonArray([.. topics.Select(t => (JsonNode)new JsonObject
            {
                ["slug"] = t.Slug,
                ["number"] = t.Number,
                ["title"] = "Tema " + t.Number,
            })]),
        }.ToJsonString();

    public static string TopicJson(string topic, params string[] questionJson) =>
        new JsonObject
        {
            ["topic"] = topic,
            ["questions"] = new JsonArray([.. questionJson.Select(q => JsonNode.Parse(q))]),
        }.ToJsonString();

    /// <summary>A valid question with <paramref name="optionCount"/> options, the first <paramref name="correctCount"/> correct.</summary>
    public static string QuestionJson(string key, string statement = "¿Pregunta?", int optionCount = 3, int correctCount = 1, string? sourceUrl = null, string? sourceVerifiedOn = null)
    {
        var options = Enumerable.Range(0, optionCount)
            .Select(i => (JsonNode)new JsonObject { ["text"] = "Opción " + i, ["isCorrect"] = i < correctCount });
        var question = new JsonObject
        {
            ["key"] = key,
            ["statement"] = statement,
            ["options"] = new JsonArray([.. options]),
            ["explanation"] = "Porque sí.",
            ["legalReference"] = "CE, art. 1",
        };
        if (sourceUrl is not null)
        {
            question["sourceUrl"] = sourceUrl;
        }

        if (sourceVerifiedOn is not null)
        {
            question["sourceVerifiedOn"] = sourceVerifiedOn;
        }

        return question.ToJsonString();
    }
}