using System.Text.Json.Serialization;

namespace SqmsApp.Models;

/// <summary>The JsonConverter makes the API show "InProgress" instead of 2.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueryStatus
{
    Submitted,
    Assigned,
    InProgress,
    Resolved,
    Closed
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueryPriority
{
    Low,
    Medium,
    High
}

/// <summary>Role names used in the Role column and in [Authorize(Roles = ...)].</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Student = "Student";
}
