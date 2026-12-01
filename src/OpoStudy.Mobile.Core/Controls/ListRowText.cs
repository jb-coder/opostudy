namespace OpoStudy.Mobile.Core.Controls;

/// <summary>Pure formatting of the <c>ListRow</c> control.</summary>
public static class ListRowText
{
    /// <summary>Description for the reader: "Title. Detail", or just the title when there is no detail.</summary>
    public static string Description(string? title, string? detail)
    {
        var t = title?.Trim() ?? string.Empty;
        var d = detail?.Trim() ?? string.Empty;
        if (d.Length == 0)
        {
            return t;
        }

        return t.Length == 0 ? d : $"{t}. {d}";
    }
}
