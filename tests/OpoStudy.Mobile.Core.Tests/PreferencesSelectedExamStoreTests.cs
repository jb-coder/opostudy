using OpoStudy.Mobile.Core.Exams;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class PreferencesSelectedExamStoreTests
{
    private const string StorageKey = "exam.selected";

    private readonly FakePreferencesStore _preferences = new();

    private PreferencesSelectedExamStore CreateSut() => new(_preferences);

    [Fact]
    public void Find_AfterSave_ReturnsTheExam()
    {
        var examId = Guid.NewGuid();
        var sut = CreateSut();

        sut.Save("u1", examId, "Programador C1");

        sut.Find("u1").ShouldBe(new SelectedExam(examId, "Programador C1"));
    }

    [Fact]
    public void Find_NothingSaved_ReturnsNull() =>
        CreateSut().Find("u1").ShouldBeNull();

    [Fact]
    public void Find_SavedByAnotherUser_ReturnsNull()
    {
        var sut = CreateSut();
        sut.Save("u1", Guid.NewGuid(), "Programador C1");

        sut.Find("u2").ShouldBeNull();
    }

    [Fact]
    public void Find_CorruptJson_ReturnsNull()
    {
        _preferences.Values[StorageKey] = "{not json";

        CreateSut().Find("u1").ShouldBeNull();
    }

    [Fact]
    public void Save_Executed_WritesCamelCaseJson()
    {
        var examId = Guid.NewGuid();

        CreateSut().Save("u1", examId, "X");

        var json = _preferences.Values[StorageKey];
        json.ShouldContain("\"userId\":\"u1\"");
        json.ShouldContain("\"examName\":\"X\"");
    }

    [Fact]
    public void Clear_AfterSave_RemovesTheSelection()
    {
        var sut = CreateSut();
        sut.Save("u1", Guid.NewGuid(), "Programador C1");

        sut.Clear();

        sut.Find("u1").ShouldBeNull();
    }
}