namespace SqmsApp.Models;

public enum QueryStatus
{
    Submitted,
    Assigned,
    InProgress,
    Resolved,
    Closed
}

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
