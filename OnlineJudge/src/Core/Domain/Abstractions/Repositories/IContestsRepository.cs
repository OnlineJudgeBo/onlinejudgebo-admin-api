using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;

public interface IContestsRepository
{
    public Task<IEnumerable<Contest>> GetContestsByUserIdDocenteRoleAsync(string userId, bool showAllContest, int siteId, bool includePromoted = false, bool includeDeleted = false);
    public Task<IEnumerable<Contest>> GetContestsByAuxiliarRoleAsync(string userId, int siteId, bool includePromoted = false, bool includeDeleted = false);
    public Task<Contest> CreateContestAsync(Contest contest, int site_id);
    public Task<Contest> GetContestByIdAsync(int contestId, int siteId);
    public Task<Contest> UpdateContestAsync(int contestId, Contest contest, int siteId);
    public Task<Contest> PromoteContestAsync(int contestId, int siteId);
    public Task SetContestDefunctAsync(int contestId, int siteId, string defunct);
    public Task<ExamActivity> GetExamActivityAsync(int contestId, int siteId, DateTime start, DateTime end);
    public Task<Contest?> GetActiveExamForUserAsync(string userId, int siteId, DateTime now);
    public Task<IReadOnlyCollection<ContestSimilarityItem>> GetSimilarityAsync(int contestId, int siteId);
    public Task<IReadOnlyCollection<ExamSessionItem>> GetExamSessionsAsync(int contestId, int siteId);
    public Task<IReadOnlyCollection<ExamEventItem>> GetExamEventsAsync(int contestId, int siteId);
    public Task<int> DeleteExamSessionAsync(int contestId, int siteId, string userId);
    public Task<int> KickSessionsAsync(int siteId, string userId, string device);
    public Task<string?> GetRunningExamLabIpsAsync(int contestId);
    public Task<ExamDeviceRow?> TieExamDeviceAsync(int contestId, int siteId, string userId, string device, string ip);
    public Task<int> CountExamAttemptAsync(int contestId, int siteId, string userId, string ip, string device, string reason);
    public Task<bool> IsSessionKickedAsync(int siteId, string userId, string device, long issuedAtUnix);
    public Task<int> AddExamActionAsync(int contestId, int siteId, string userId, string action, string doneBy);
    public Task<IReadOnlyCollection<ExamActionItem>> GetExamActionsAsync(int contestId, int siteId);
    public Task<ExamAlertsResponse> GetExamAlertsAsync(int siteId, string userId, bool allContests, DateTime? since);
    public Task<IReadOnlyCollection<ContestSubmissionExportItem>> GetSubmissionsForExportAsync(int contestId, int siteId);
}
