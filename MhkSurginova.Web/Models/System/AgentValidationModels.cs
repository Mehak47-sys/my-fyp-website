namespace MhkSurginova.Web.Models.System;

public sealed record RegisteredPage(
    string Key,
    string Title,
    string Path,
    string Controller,
    string Action,
    IReadOnlyDictionary<string, string>? RouteValues,
    string Group,
    bool IncludeInPrimaryNavigation,
    bool IncludeInAdminNavigation);

public sealed record ValidationCheckResult(bool Passed, string Title, string Detail);

public sealed class ValidationAgentReport
{
    public string AgentName { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public IReadOnlyList<ValidationCheckResult> Checks { get; init; } = Array.Empty<ValidationCheckResult>();

    public bool Passed => Checks.All(check => check.Passed);
}

public sealed class ValidationDashboardViewModel
{
    public DateTimeOffset GeneratedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public IReadOnlyList<ValidationAgentReport> Reports { get; init; } = Array.Empty<ValidationAgentReport>();

    public IReadOnlyList<RegisteredPage> RegisteredPages { get; init; } = Array.Empty<RegisteredPage>();

    public bool AllPassed => Reports.All(report => report.Passed);
}
