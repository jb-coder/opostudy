using System.Net;
using System.Net.Sockets;
using System.Text;

using OpoStudy.Mobile.Core.Api;
using OpoStudy.Mobile.Core.Auth;

using Refit;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests;

/// <summary>Non-parallel: <c>UnexpectedErrorObserved</c> is static, so concurrent tests would see each other's events.</summary>
[Collection(StaticErrorEventGroup.Name)]
public sealed class ApiErrorMessagesTests
{
    [Fact]
    public async Task From_ProblemDetailsWithDetail_ReturnsDetail()
    {
        var exception = await CreateApiExceptionAsync(
            HttpStatusCode.BadRequest, """{"title":"Solicitud no válida","detail":"El tema no existe."}""");

        ApiErrorMessages.From(exception).ShouldBe("El tema no existe.");
    }

    [Fact]
    public async Task From_ProblemDetailsWithOnlyTitle_ReturnsTitle()
    {
        var exception = await CreateApiExceptionAsync(HttpStatusCode.NotFound, """{"title":"No encontrado"}""");

        ApiErrorMessages.From(exception).ShouldBe("No encontrado");
    }

    [Fact]
    public async Task From_ApiExceptionWithoutBody_ReturnsServerError()
    {
        var exception = await CreateApiExceptionAsync(HttpStatusCode.InternalServerError, null);

        ApiErrorMessages.From(exception).ShouldBe(ApiErrorMessages.ServerError);
    }

    [Fact]
    public async Task From_ApiExceptionWithNonJsonBody_ReturnsServerError()
    {
        var exception = await CreateApiExceptionAsync(HttpStatusCode.BadGateway, "<html>Bad gateway</html>");

        ApiErrorMessages.From(exception).ShouldBe(ApiErrorMessages.ServerError);
    }

    [Fact]
    public void From_HttpRequestException_ReturnsUnreachable() =>
        ApiErrorMessages.From(new HttpRequestException()).ShouldBe(ApiErrorMessages.Unreachable);

    [Fact]
    public void From_TaskCanceledException_ReturnsTimeout() =>
        ApiErrorMessages.From(new TaskCanceledException()).ShouldBe(ApiErrorMessages.Timeout);

    [Fact]
    public void From_TimeoutException_ReturnsTimeout() =>
        ApiErrorMessages.From(new TimeoutException()).ShouldBe(ApiErrorMessages.Timeout);

    [Fact]
    public void From_OtherException_ReturnsUnexpected() =>
        ApiErrorMessages.From(new InvalidOperationException("secret detail")).ShouldBe(ApiErrorMessages.Unexpected);

    [Fact]
    public void From_TaskCanceledWrappedInOtherException_ReturnsTimeout() =>
        ApiErrorMessages.From(new InvalidOperationException("wrapper", new TaskCanceledException("x", new TimeoutException())))
            .ShouldBe(ApiErrorMessages.Timeout);

    [Fact]
    public void From_HttpRequestExceptionWrappedByOther_ReturnsUnreachable() =>
        ApiErrorMessages.From(new InvalidOperationException("wrapper", new HttpRequestException()))
            .ShouldBe(ApiErrorMessages.Unreachable);

    [Fact]
    public void From_InnerSocketException_ReturnsUnreachable() =>
        ApiErrorMessages.From(new InvalidOperationException("wrapper", new SocketException()))
            .ShouldBe(ApiErrorMessages.Unreachable);

    [Fact]
    public void From_InnerIOException_ReturnsUnreachable() =>
        ApiErrorMessages.From(new InvalidOperationException("wrapper", new IOException("connection reset")))
            .ShouldBe(ApiErrorMessages.Unreachable);

    [Fact]
    public void From_AggregateWithConnectionError_ReturnsUnreachable() =>
        ApiErrorMessages.From(new AggregateException(new InvalidOperationException(), new HttpRequestException()))
            .ShouldBe(ApiErrorMessages.Unreachable);

    [Fact]
    public void From_AggregateWithUnknownErrors_ReturnsUnexpected() =>
        ApiErrorMessages.From(new AggregateException(new InvalidOperationException())).ShouldBe(ApiErrorMessages.Unexpected);

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task From_ServerErrorWithProblemDetails_ReturnsServerError(HttpStatusCode status)
    {
        var exception = await CreateApiExceptionAsync(status, """{"title":"Proxy","detail":"internal stack"}""");

        ApiErrorMessages.From(exception).ShouldBe(ApiErrorMessages.ServerError);
    }

    [Fact]
    public void From_UnclassifiedException_RaisesUnexpectedErrorObserved()
    {
        var observed = new List<Exception>();
        var exception = new InvalidOperationException("boom");
        void Handler(Exception e) => observed.Add(e);
        ApiErrorMessages.UnexpectedErrorObserved += Handler;
        try
        {
            ApiErrorMessages.From(exception);
        }
        finally
        {
            ApiErrorMessages.UnexpectedErrorObserved -= Handler;
        }

        observed.ShouldBe([exception]);
    }

    [Fact]
    public void From_ThrowingSubscriber_DoesNotThrowAndReturnsUnexpected()
    {
        var observed = new List<Exception>();
        var exception = new InvalidOperationException("boom");
        static void Throwing(Exception e) => throw new InvalidOperationException("subscriber");
        void Recording(Exception e) => observed.Add(e);
        ApiErrorMessages.UnexpectedErrorObserved += Throwing;
        ApiErrorMessages.UnexpectedErrorObserved += Recording;
        try
        {
            ApiErrorMessages.From(exception).ShouldBe(ApiErrorMessages.Unexpected);
        }
        finally
        {
            ApiErrorMessages.UnexpectedErrorObserved -= Throwing;
            ApiErrorMessages.UnexpectedErrorObserved -= Recording;
        }

        observed.ShouldBe([exception]);
    }

    [Fact]
    public void IsUnexpected_UnclassifiedException_IsTrue() =>
        ApiErrorMessages.IsUnexpected(new InvalidOperationException("boom")).ShouldBeTrue();

    [Fact]
    public void IsUnexpected_ExpectedFailures_IsFalse()
    {
        ApiErrorMessages.IsUnexpected(new OperationCanceledException()).ShouldBeFalse();
        ApiErrorMessages.IsUnexpected(new HttpRequestException("down")).ShouldBeFalse();
        ApiErrorMessages.IsUnexpected(new AggregateException(new TaskCanceledException())).ShouldBeFalse();
    }

    [Fact]
    public async Task From_ClassifiedOrCancelledExceptions_DoNotRaiseUnexpectedErrorObserved()
    {
        var apiException = await CreateApiExceptionAsync(HttpStatusCode.InternalServerError, null);
        Exception[] exceptions =
        [
            new HttpRequestException(),
            new TaskCanceledException(),
            new OperationCanceledException(),
            apiException,
            new FirebaseAuthException("INVALID_PASSWORD"),
        ];
        var raised = 0;
        void Handler(Exception e) => raised++;
        ApiErrorMessages.UnexpectedErrorObserved += Handler;
        try
        {
            foreach (var exception in exceptions)
            {
                ApiErrorMessages.From(exception);
            }
        }
        finally
        {
            ApiErrorMessages.UnexpectedErrorObserved -= Handler;
        }

        raised.ShouldBe(0);
    }

    private static async Task<ApiException> CreateApiExceptionAsync(HttpStatusCode status, string? body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/v1/version");
        using var response = new HttpResponseMessage(status);
        if (body is not null)
        {
            response.Content = new StringContent(body, Encoding.UTF8, "application/problem+json");
        }

        return await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings());
    }
}