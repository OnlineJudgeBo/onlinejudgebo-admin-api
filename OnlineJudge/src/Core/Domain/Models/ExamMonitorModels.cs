namespace OnlineJudgeAdmin.Core.Domain.Models;

// One login or submission of a contest participant, with the IP it came from.
public sealed record ExamActivityEvent(string UserId, string Ip, DateTime Time, string Source);

public sealed class ExamActivity
{
    public IReadOnlyCollection<string> ParticipantUserIds { get; init; } = Array.Empty<string>();

    public IReadOnlyDictionary<string, string> Nicks { get; init; } = new Dictionary<string, string>();

    public IReadOnlyCollection<ExamActivityEvent> Events { get; init; } = Array.Empty<ExamActivityEvent>();
}

public static class ExamActivitySources
{
    public const string Login = "login";
    public const string Submission = "submission";
}

public static class ExamAlertCodes
{
    public const string OutsideLab = "OUTSIDE_LAB";
    public const string ConcurrentUse = "CONCURRENT_USE";
    public const string MultipleIps = "MULTIPLE_IPS";
    public const string SharedIp = "SHARED_IP";
    public const string SimilarCode = "SIMILAR_CODE";
}

public sealed class ExamMonitorResponse
{
    public int ContestId { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public IReadOnlyCollection<string> LabIps { get; set; } = Array.Empty<string>();

    public DateTime GeneratedAt { get; set; }

    public IReadOnlyCollection<ExamMonitorAlert> Alerts { get; set; } = Array.Empty<ExamMonitorAlert>();

    public IReadOnlyCollection<ExamMonitorParticipant> Participants { get; set; } = Array.Empty<ExamMonitorParticipant>();

    // The browser each student is tied to (exam_session) and the attempts the PHP client refused (exam_event).
    public IReadOnlyCollection<ExamSessionItem> Sessions { get; set; } = Array.Empty<ExamSessionItem>();

    public IReadOnlyCollection<ExamEventItem> Events { get; set; } = Array.Empty<ExamEventItem>();

    public IReadOnlyCollection<ExamActionItem> Actions { get; set; } = Array.Empty<ExamActionItem>();
}

public static class ExamActions
{
    public const string Release = "release";
    public const string LogoutAll = "logout_all";
    public const string LogoutDevice = "logout_device";
}

// A student released or logged out by staff from the exam monitor.
public sealed class ExamActionItem
{
    public string UserId { get; set; } = string.Empty;

    // One of ExamActions.
    public string Action { get; set; } = string.Empty;

    public string DoneBy { get; set; } = string.Empty;

    public DateTime DoneAt { get; set; }
}

// Refused attempts of running exams newer than Since, for the admin's pop-up notice.
public sealed class ExamAlertsResponse
{
    // Database time of the query: the next poll asks for attempts after it.
    public DateTime Now { get; set; }

    public IReadOnlyCollection<ExamAlertItem> Items { get; set; } = Array.Empty<ExamAlertItem>();
}

public sealed class ExamAlertItem
{
    public int ContestId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string Ip { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public int Attempts { get; set; }

    public DateTime LastAt { get; set; }
}

// Why a student may not open a running exam from this request (same rules as the PHP ExamLabMiddleware).
public sealed class ExamRefusal
{
    public string Code { get; set; } = "EXAM_LOCKED";

    // "outside_lab" or "other_session".
    public string Reason { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string Ip { get; set; } = string.Empty;
}

public sealed class RunningExamRow
{
    public string LabIps { get; set; } = string.Empty;
}

public sealed class ExamDeviceRow
{
    public string Device { get; set; } = string.Empty;

    public string Ip { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }
}

public sealed class ExamSessionItem
{
    public string UserId { get; set; } = string.Empty;

    public string Ip { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }

    public DateTime LastSeen { get; set; }
}

public sealed class ExamEventItem
{
    // Empty for a visitor who was not logged in.
    public string UserId { get; set; } = string.Empty;

    public string Ip { get; set; } = string.Empty;

    // "outside_lab" or "other_session".
    public string Reason { get; set; } = string.Empty;

    // exam_device cookie of the browser; empty when unknown.
    public string Device { get; set; } = string.Empty;

    public int Attempts { get; set; }

    public DateTime FirstAt { get; set; }

    public DateTime LastAt { get; set; }
}

public sealed class ExamMonitorAlert
{
    public string Code { get; set; } = string.Empty;

    // "high" or "medium".
    public string Severity { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public IReadOnlyCollection<string> UserIds { get; set; } = Array.Empty<string>();

    public IReadOnlyCollection<string> Ips { get; set; } = Array.Empty<string>();
}

public sealed class ExamMonitorParticipant
{
    public string UserId { get; set; } = string.Empty;

    public string Nick { get; set; } = string.Empty;

    public IReadOnlyCollection<string> AlertCodes { get; set; } = Array.Empty<string>();

    public IReadOnlyCollection<ExamMonitorIpUsage> Ips { get; set; } = Array.Empty<ExamMonitorIpUsage>();
}

public sealed class ExamMonitorIpUsage
{
    public string Ip { get; set; } = string.Empty;

    public bool IsLab { get; set; }

    public int Logins { get; set; }

    public int Submissions { get; set; }

    public DateTime FirstSeen { get; set; }

    public DateTime LastSeen { get; set; }
}
