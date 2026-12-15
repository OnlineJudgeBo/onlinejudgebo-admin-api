using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Domain.Abstractions.Services;

public interface IContestService
{
    public Task<IEnumerable<Contest>> GetAllContestAsync(CurrentUser userContextRole, bool includePromoted = false, bool includeDeleted = false);
    public Task<Contest> CreateContestAsync(string userId, Contest contest, string ManualUserList, int siteId);
    public Task<Contest> GetContestById(int contestId, int siteId);
    public Task<Contest> UpdateContestAsync(int contestId, Contest contest, string ManualUserList, int siteId);
    public Task PromoteContestAsync(int contestId, int siteId);
    public Task DeleteContestAsync(int contestId, int siteId);
    public Task RestoreContestAsync(int contestId, int siteId);
    public Task<ExamMonitorResponse> GetExamMonitorAsync(int contestId, CurrentUser currentUser);
    public Task ReleaseExamSessionAsync(int contestId, string userId, CurrentUser currentUser);
    public Task<ExamAlertsResponse> GetExamAlertsAsync(DateTime? since, CurrentUser currentUser);
    public Task LogOutExamUserAsync(int contestId, string userId, string? device, CurrentUser currentUser);
}
