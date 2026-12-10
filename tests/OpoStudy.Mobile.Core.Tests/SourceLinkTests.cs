using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using OpoStudy.Contracts.Quizzes;
using OpoStudy.Mobile.Core.Content;
using OpoStudy.Mobile.Core.Navigation;
using OpoStudy.Mobile.Core.Services;
using OpoStudy.Mobile.Core.ViewModels;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class SourceLinkTextsTests
{
    private const string Boe = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9";

    private const string EurLex = "https://eur-lex.europa.eu/legal-content/ES/TXT/?uri=CELEX:32016R0679";

    [Fact]
    public void Label_BoeHost_SaysVerEnElBoe()
    {
        SourceLinkTexts.Label(Boe).ShouldBe("Ver en el BOE");
        SourceLinkTexts.Description(Boe).ShouldBe("Ver en el BOE, enlace externo");
    }

    [Fact]
    public void Label_EurLexHost_SaysVerEnEurLex()
    {
        SourceLinkTexts.Label(EurLex).ShouldBe("Ver en EUR-Lex");
        SourceLinkTexts.Description(EurLex).ShouldBe("Ver en EUR-Lex, enlace externo");
    }

    [Fact]
    public void Hint_Always_AnnouncesTheBrowser() =>
        SourceLinkTexts.Hint.ShouldBe("Abre el artículo en el navegador");

    [Theory]
    [InlineData(Boe, true)]
    [InlineData(EurLex, true)]
    [InlineData("http://www.boe.es/x", false)]
    [InlineData("https://www.boe.es.evil.com/x", false)]
    [InlineData("https://user:pw@www.boe.es/x", false)]
    [InlineData("https://learn.microsoft.com/x", false)]
    [InlineData("intent://www.boe.es/x", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void TryGetUri_Url_OnlyAllowsHttpsOnAllowedHosts(string? url, bool expected) =>
        SourceLinkTexts.TryGetUri(url, out _).ShouldBe(expected);
}

public sealed class QuizSourceLinkTests
{
    private const string Boe = "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9";

    private static SummaryItem Failed(string? url) =>
        new(1, "Statement", false, "Explanation", "Ley 39/2015, art. 9", "A", "B", SourceUrl: url);

    [Fact]
    public void SummaryItem_FailedWithBoeUrl_ShowsTheLink()
    {
        var item = Failed(Boe);

        item.HasSourceUrl.ShouldBeTrue();
        item.SourceLinkText.ShouldBe("Ver en el BOE");
        item.SourceLinkDescription.ShouldBe("Ver en el BOE, enlace externo");
    }

    [Fact]
    public void SummaryItem_FailedWithEurLexUrl_SaysVerEnEurLex() =>
        Failed("https://eur-lex.europa.eu/legal-content/ES/TXT/?uri=CELEX:32016R0679").SourceLinkText.ShouldBe("Ver en EUR-Lex");

    [Fact]
    public void SummaryItem_WithoutUrl_HasNoLink() => Failed(null).HasSourceUrl.ShouldBeFalse();

    [Fact]
    public void SummaryItem_WithDisallowedUrl_HasNoLink() => Failed("http://www.boe.es/x").HasSourceUrl.ShouldBeFalse();

    [Fact]
    public void SummaryItem_CorrectAnswer_HasNoLink() =>
        (Failed(Boe) with { IsCorrect = true }).HasSourceUrl.ShouldBeFalse();

    [Fact]
    public void MockExamResultLine_WithUrl_ShowsTheLinkOnlyWithDetails()
    {
        var line = new MockExamResultLine(1, "S", "Incorrect", "Fallada", "y", "c", true, "E", "Fuente: R", SourceUrl: Boe);
        var correct = line with { ShowDetails = false };

        line.HasSourceUrl.ShouldBeTrue();
        line.SourceLinkText.ShouldBe("Ver en el BOE");
        correct.HasSourceUrl.ShouldBeFalse();
        (line with { SourceUrl = null }).HasSourceUrl.ShouldBeFalse();
    }
}
