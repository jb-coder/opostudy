using Microsoft.Extensions.Logging;

namespace OpoStudy.Mobile.Platforms.Android.Widgets;

internal static partial class StudyWidgetLog
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not open Home from the widget ({ExceptionType})")]
    public static partial void NavigationFailed(ILogger logger, Exception exception, string? exceptionType);
}
