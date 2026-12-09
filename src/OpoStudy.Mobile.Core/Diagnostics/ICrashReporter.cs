namespace OpoStudy.Mobile.Core.Diagnostics;

/// <summary>Sends crash reports to the platform backend (Firebase Crashlytics on Android).</summary>
public interface ICrashReporter
{
    /// <summary>False in Debug builds or without <c>google-services.json</c>: every other member does nothing.</summary>
    bool IsAvailable { get; }

    /// <summary>Turns collection on or off. Turning it off also deletes the pending reports.</summary>
    void SetCollectionEnabled(bool enabled);

    /// <summary>Sets the Firebase uid attached to the reports; <c>null</c> clears it. Never an email or a name.</summary>
    void SetUserId(string? userId);

    /// <summary>Records a handled but unexpected exception as non-fatal.</summary>
    void RecordNonFatal(Exception exception);
}
