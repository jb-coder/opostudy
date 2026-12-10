using System.Net;

namespace OpoStudy.Infrastructure.LegalChanges;

/// <summary>A call to the BOE API failed (HTTP error, timeout, network error) or its response has an unexpected format.</summary>
public sealed class BoeApiException : Exception
{
    public BoeApiException()
    {
    }

    public BoeApiException(string message)
        : base(message)
    {
    }

    public BoeApiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public BoeApiException(string message, HttpStatusCode? statusCode, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    /// <summary>HTTP status of the response, or <c>null</c> when there was none.</summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>The service asks to slow down or is unavailable: the run must stop instead of trying the next norm.</summary>
    public bool IsThrottling => StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable;
}
