namespace OnlineJudgeAdmin.Core.Domain.Models;

public record UserContact(string UserId, string? Email, string Nick);

// A hidden username waiting for its owner to choose a new one (user_rename row).
public class PendingRename
{
    public string OldUserId { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string OldNick { get; set; } = string.Empty;
}

public class HideUserNameRequest
{
    public string? Reason { get; set; }
}

public class ChooseUserNameRequest
{
    public string UserId { get; set; } = string.Empty;
}
