namespace OnlineJudgeAdmin.Core.Domain.Abstractions.Services;

// Notices about the user's own account (new role, hidden username). Never throws: a mail failure is logged
// and the action that caused it stays done.
public interface IAccountEmailService
{
    Task SendRoleGrantedAsync(int siteId, string userId, string roleName, string grantedBy);

    Task SendNameHiddenAsync(int siteId, string email, string oldUserId, string? reason);

    Task SendNameChangedAsync(int siteId, string email, string newUserId);
}
