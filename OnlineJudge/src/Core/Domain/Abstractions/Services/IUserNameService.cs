using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Domain.Abstractions.Services;

public interface IUserNameService
{
    Task HideAsync(CurrentUser currentUser, string userId, string? reason);

    Task<string> ChooseAsync(CurrentUser currentUser, string newUserId);

    Task<bool> IsPendingAsync(string userId);
}
