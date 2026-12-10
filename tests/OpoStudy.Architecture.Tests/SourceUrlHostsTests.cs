using OpoStudy.Domain.Questions;
using OpoStudy.Mobile.Core.Content;

using Shouldly;

namespace OpoStudy.Architecture.Tests;

public sealed class SourceUrlHostsTests
{
    [Fact]
    public void AllowedHosts_MobileCopyAndDomainPolicy_AreEqual() =>
        SourceLinkTexts.AllowedHosts.ShouldBe(SourceUrlPolicy.AllowedHosts, ignoreOrder: true);
}
