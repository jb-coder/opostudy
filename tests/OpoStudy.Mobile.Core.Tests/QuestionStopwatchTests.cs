using Microsoft.Extensions.Time.Testing;

using OpoStudy.Mobile.Core.Services;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

public sealed class QuestionStopwatchTests
{
    private readonly FakeTimeProvider _time = new();

    private QuestionStopwatch CreateSut() => new(_time);

    [Fact]
    public void Elapsed_NotStarted_IsZero() => CreateSut().Elapsed.ShouldBe(TimeSpan.Zero);

    [Fact]
    public void Elapsed_Running_CountsTheTime()
    {
        var sut = CreateSut();
        sut.Start();

        _time.Advance(TimeSpan.FromSeconds(12));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(12));
        sut.IsRunning.ShouldBeTrue();
    }

    [Fact]
    public void Pause_Running_KeepsTheTimeAndStopsCounting()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Pause();
        _time.Advance(TimeSpan.FromSeconds(60));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(5));
        sut.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public void Resume_AfterPause_ContinuesFromWhereItStopped()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));
        sut.Pause();
        _time.Advance(TimeSpan.FromSeconds(60));

        sut.Resume();
        _time.Advance(TimeSpan.FromSeconds(3));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(8));
    }

    [Fact]
    public void Pause_CalledTwice_DoesNotAddTimeTwice()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Pause();
        _time.Advance(TimeSpan.FromSeconds(5));
        sut.Pause();

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Resume_WhileRunning_DoesNotRestartTheInterval()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Resume();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Start_CalledTwice_DoesNotRestartTheInterval()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Reset_AfterTimeMeasured_ClearsAndStops()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Reset();
        _time.Advance(TimeSpan.FromSeconds(5));

        sut.Elapsed.ShouldBe(TimeSpan.Zero);
        sut.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public void Start_AfterReset_CountsFromZero()
    {
        var sut = CreateSut();
        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(5));
        sut.Reset();

        sut.Start();
        _time.Advance(TimeSpan.FromSeconds(2));

        sut.Elapsed.ShouldBe(TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData(1234.4, 1234)]
    [InlineData(1234.5, 1235)]
    [InlineData(0, 0)]
    public void ToMilliseconds_RoundsToWholeMilliseconds(double milliseconds, int expected) =>
        QuestionStopwatch.ToMilliseconds(TimeSpan.FromMilliseconds(milliseconds)).ShouldBe(expected);

    [Fact]
    public void ToMilliseconds_HugeDuration_IsCappedToIntMaxValue() =>
        QuestionStopwatch.ToMilliseconds(TimeSpan.FromDays(60)).ShouldBe(int.MaxValue);
}
