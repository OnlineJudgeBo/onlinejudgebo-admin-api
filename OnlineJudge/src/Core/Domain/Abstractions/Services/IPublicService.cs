using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Domain.Abstractions.Services;

public interface IPublicService
{
    Task<PublicDashboardResponse> GetDashboardAsync(int siteId);

    Task<PublicProblemsResponse> GetProblemsAsync(int siteId, int page, int pageSize, string? searchTerm, int? year, string? contestTrack, string? source, string? tag, string? sortBy, int? contestId, CurrentUser? currentUser = null);

    Task<PublicProblemDetailResponse> GetProblemDetailAsync(int siteId, int problemId);

    Task<PublicProblemDetailResponse> GetContestProblemDetailAsync(int siteId, int contestId, string contestProblemId, CurrentUser? currentUser = null);

    Task<PublicProblemStatisticsResponse> GetProblemStatisticsAsync(int siteId, int problemId);

    Task<PublicProblemFiltersResponse> GetProblemFiltersAsync(int siteId);

    Task<PublicRankingResponse> GetRankingAsync(int siteId, int limit, string? scope);

    Task<PublicTopicsResponse> GetTopicsAsync(int siteId);

    Task<PublicContestsResponse> GetContestsAsync(int siteId, string? status, string? level, string? sortBy, int page, int pageSize, string? searchTerm, string? track = null, CurrentUser? currentUser = null);

    Task<ContestReportResponse> GetContestReportAsync(int siteId, int contestId, CurrentUser? currentUser = null);

    Task<bool> CanDownloadContestReportCsvAsync(CurrentUser currentUser, int siteId, int contestId);

    Task RegisterForContestAsync(CurrentUser currentUser, int siteId, int contestId);

    Task<IReadOnlyCollection<PublicLanguageItem>> GetLanguagesAsync();

    // The site that a domain opens, so one front deploy can serve every site.
    Task<PublicSiteResponse> GetSiteByHostAsync(string? host);

    // For the uptime monitor: the database answers and the judge is not stuck.
    Task<PublicHealthResponse> GetHealthAsync();

    Task<PublicSubmissionsResponse> GetSubmissionsAsync(int siteId, int page, int pageSize, int? contestId, int? problemId, string? userId, int? languageId, string? statusKey, CurrentUser? currentUser = null);

    Task<PublicSubmissionsResponse> GetOwnSubmissionsAsync(CurrentUser currentUser, int page, int pageSize);

    Task<PublicSubmissionsResponse> GetRecentSubmissionsAsync(int siteId, int page, int pageSize, int? contestId, long? courseId, CurrentUser? currentUser = null);

    Task<PublicOnlineUsersResponse> GetOnlineUsersAsync(int siteId, int windowMinutes);

    Task<IReadOnlyCollection<PublicSubmissionSourceCodeItem>> GetOwnSubmissionSourceCodesAsync(CurrentUser currentUser);

    Task<PublicSubmissionResponse> SubmitAsync(CurrentUser currentUser, PublicSubmissionRequest request);

    Task<PublicSubmissionStatusResponse> GetSubmissionStatusAsync(CurrentUser currentUser, int solutionId);
}
