using SqmsApp.Models;

namespace SqmsApp.Api;

/// <summary>Turns text from the API (a query string or a JSON body) into the status enum, accepting only real status names.</summary>
public static class ApiEnums
{
    public static string StatusNames => string.Join(", ", Enum.GetNames<QueryStatus>());
    public static string PriorityNames => string.Join(", ", Enum.GetNames<QueryPriority>());

    /// <summary>
    /// Accepts the five status names (case does not matter, "In Progress" is fine too).
    /// Numbers such as "3" or "99" are NOT accepted, only the names.
    /// </summary>
    public static bool TryParseStatus(string? text, out QueryStatus status)
    {
        status = default;
        var key = Normalize(text);
        if (key.Length == 0) return false;

        foreach (var value in Enum.GetValues<QueryStatus>())
        {
            if (Normalize(value.ToString()) == key)
            {
                status = value;
                return true;
            }
        }
        return false;
    }

    public static bool TryParsePriority(string? text, out QueryPriority priority)
    {
        priority = default;
        var key = Normalize(text);
        if (key.Length == 0) return false;

        foreach (var value in Enum.GetValues<QueryPriority>())
        {
            if (Normalize(value.ToString()) == key)
            {
                priority = value;
                return true;
            }
        }
        return false;
    }

    // Keep only letters, lower-case: "In Progress", "in-progress" and "InProgress" all become "inprogress".
    private static string Normalize(string? text) =>
        string.IsNullOrWhiteSpace(text) ? string.Empty : new string(text.Where(char.IsLetter).ToArray()).ToLowerInvariant();
}
