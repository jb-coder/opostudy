namespace OpoStudy.Mobile.Core.Diagnostics;

/// <summary>User preference: whether crash reports are sent. On by default.</summary>
public interface ICrashReportSettings
{
    bool Enabled { get; set; }
}
