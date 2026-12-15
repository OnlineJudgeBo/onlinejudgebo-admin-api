using FluentValidation;
using OnlineJudgeAdmin.Core.Application.Services.Helpers;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;
using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Application.Services.Implementations;
public class ContestService : IContestService
{
    private readonly IContestsRepository _contestRepository;
    private readonly IProblemRepository _problemRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPrivilegeRepository _privilegeRepository;
    private readonly IValidator<Problem> _userValidation;
    private static readonly string[] UserListSeparators = new[] { ",", "\r\n", "\n", "\r" };

    public ContestService(
        IContestsRepository topicRepository,
        IProblemRepository problemRepository,
        IPrivilegeRepository privilegeRepository,
        IUserRepository userRepository,
        IValidator<Problem> ProblemValidation)
    {
        _contestRepository = topicRepository ?? throw new ArgumentNullException(nameof(topicRepository));
        _problemRepository = problemRepository ?? throw new ArgumentNullException(nameof(problemRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _privilegeRepository = privilegeRepository ?? throw new ArgumentException(null, nameof(privilegeRepository));
        _userValidation = ProblemValidation ?? throw new ArgumentNullException(nameof(ProblemValidation));
    }

    public async Task<IEnumerable<Contest>> GetAllContestAsync(CurrentUser userContextRole, bool includePromoted = false, bool includeDeleted = false)
    {
        if (userContextRole.Role is UserRolesEnum.Administrador or UserRolesEnum.Docente)
        {
            return await _contestRepository.GetContestsByUserIdDocenteRoleAsync(userContextRole.UserId, showAllContest: true, userContextRole.SiteId, includePromoted, includeDeleted);
        }

        if (userContextRole.Role == UserRolesEnum.Auxiliar)
        {
            return await _contestRepository.GetContestsByAuxiliarRoleAsync(userContextRole.UserId, userContextRole.SiteId, includePromoted, includeDeleted);
        }

        return await _contestRepository.GetContestsByUserIdDocenteRoleAsync(userContextRole.UserId, showAllContest: false, userContextRole.SiteId, includePromoted, includeDeleted);
    }

    public async Task<Contest> GetContestById(int contestId, int siteId)
    {
        return await _contestRepository.GetContestByIdAsync(contestId, siteId);
    }

    public async Task<Contest> CreateContestAsync(string userIdCreator, Contest contest, string manualUserList, int siteId)
    {
        EnsureContestMetadata(contest);
        int numeration = 0;
        foreach (var problem in contest.ContestProblems)
        {
            problem.Num = numeration++;
        }

        contest.ContestUsers ??= new List<ContestUser>();

        HashSet<string> uniqueUserIds = new HashSet<string>();
        uniqueUserIds.Add(userIdCreator);
        foreach (var existingUser in contest.ContestUsers)
        {
            uniqueUserIds.Add(existingUser.UserId);
        }

        foreach (var userId in ParseManualUserList(manualUserList))
        {
            uniqueUserIds.Add(userId);
        }

        contest.ContestUsers.Clear();
        foreach (var userId in uniqueUserIds)
        {
            if (await _userRepository.GetUserById(userId, siteId) != null)
            {
                contest.ContestUsers.Add(new ContestUser
                {
                    UserId = userId,
                    IsOwner = userId == userIdCreator
                });
            }
        }

        Contest contestCreated = await _contestRepository.CreateContestAsync(contest, siteId);
        return await _contestRepository.GetContestByIdAsync(contestCreated.ContestId, siteId);
    }

    public async Task<Contest> UpdateContestAsync(int contestId, Contest contest, string manualUserList, int siteId)
    {
        var existingContest = await _contestRepository.GetContestByIdAsync(contestId, siteId);

        if (contestId == 0)
        {
            throw new ArgumentNullException(nameof(contestId));
        }

        if (existingContest == null)
        {
            throw new ApplicationException("Contest does not exist.");
        }

        EnsureContestMetadata(contest);
        int numeration = 0;
        foreach (var problem in contest.ContestProblems)
        {
            problem.Num = numeration;
            numeration++;
        }

        contest.ContestUsers ??= new List<ContestUser>();

        HashSet<string> uniqueUserIds = new HashSet<string>();

        foreach (var userId in ParseManualUserList(manualUserList))
        {
            uniqueUserIds.Add(userId);
        }

        contest.ContestUsers.Clear();
        foreach (var userId in uniqueUserIds)
        {
            if (await _userRepository.GetUserById(userId, siteId) != null)
            {
                contest.ContestUsers.Add(new ContestUser
                {
                    UserId = userId,
                    IsOwner = false,
                    SiteId = siteId,
                });
            }
        }

        return await _contestRepository.UpdateContestAsync(contestId, contest, siteId);
    }

    public async Task PromoteContestAsync(int contestId, int siteId)
    {
        var existingContest = await _contestRepository.GetContestByIdAsync(contestId, siteId);

        if (contestId == 0)
        {
            throw new ArgumentNullException(nameof(contestId));
        }

        if (existingContest == null)
        {
            throw new ApplicationException("Contest does not exist.");
        }
        List<int> problemIdList = new List<int>();
        foreach (var problem in existingContest.ContestProblems)
        {
            problemIdList.Add(problem.ProblemId ?? 0);
        }
        await _contestRepository.PromoteContestAsync(contestId, siteId);
        await _problemRepository.PromoteProblemAsync(problemIdList);
    }

    // Soft delete: the contest and its submissions stay in the database.
    public Task DeleteContestAsync(int contestId, int siteId)
    {
        return _contestRepository.SetContestDefunctAsync(contestId, siteId, DefunctStates.Deleted);
    }

    // Comes back hidden (link only), so restoring never publishes it by surprise.
    public Task RestoreContestAsync(int contestId, int siteId)
    {
        return _contestRepository.SetContestDefunctAsync(contestId, siteId, DefunctStates.Hidden);
    }

    private static IEnumerable<string> ParseManualUserList(string? manualUserList)
    {
        return (manualUserList ?? string.Empty)
            .Split(UserListSeparators, StringSplitOptions.RemoveEmptyEntries)
            .Select(userId => userId.Trim())
            .Where(userId => !string.IsNullOrWhiteSpace(userId));
    }

    public async Task<ExamMonitorResponse> GetExamMonitorAsync(int contestId, CurrentUser currentUser)
    {
        var contest = await _contestRepository.GetContestByIdAsync(contestId, currentUser.SiteId)
            ?? throw new KeyNotFoundException("Concurso no encontrado.");

        if (!contest.IsExam)
        {
            throw new InvalidOperationException("El concurso no está marcado como examen.");
        }

        var activity = await _contestRepository.GetExamActivityAsync(contestId, currentUser.SiteId, contest.StartTime, contest.EndTime);
        var similar = await _contestRepository.GetSimilarityAsync(contestId, currentUser.SiteId);
        var monitor = ExamActivityAnalyzer.Analyze(contest, activity, DateTime.Now, similar);
        monitor.Sessions = await _contestRepository.GetExamSessionsAsync(contestId, currentUser.SiteId);
        monitor.Events = (await _contestRepository.GetExamEventsAsync(contestId, currentUser.SiteId))
            .OrderByDescending(item => item.LastAt).ToList();
        monitor.Actions = await _contestRepository.GetExamActionsAsync(contestId, currentUser.SiteId);
        return monitor;
    }

    // Unties a student from the browser they started the exam in, so the next one they open takes over.
    public async Task ReleaseExamSessionAsync(int contestId, string userId, CurrentUser currentUser)
    {
        _ = await _contestRepository.GetContestByIdAsync(contestId, currentUser.SiteId)
            ?? throw new KeyNotFoundException("Concurso no encontrado.");
        await _contestRepository.DeleteExamSessionAsync(contestId, currentUser.SiteId, userId);
        await _contestRepository.AddExamActionAsync(contestId, currentUser.SiteId, userId, ExamActions.Release, currentUser.UserId);
    }

    // Administrators and assistants hear about every running exam of the site; a teacher about the ones they created.
    public Task<ExamAlertsResponse> GetExamAlertsAsync(DateTime? since, CurrentUser currentUser)
    {
        var allContests = currentUser.Role is UserRolesEnum.Administrador or UserRolesEnum.Auxiliar;
        return _contestRepository.GetExamAlertsAsync(currentUser.SiteId, currentUser.UserId, allContests, since);
    }

    // Logs a user out of the PHP client: one browser (its exam_device cookie) or, with no device, all of them.
    public async Task LogOutExamUserAsync(int contestId, string userId, string? device, CurrentUser currentUser)
    {
        _ = await _contestRepository.GetContestByIdAsync(contestId, currentUser.SiteId)
            ?? throw new KeyNotFoundException("Concurso no encontrado.");
        device = (device ?? string.Empty).Trim();
        if (device.Length != 0 && !System.Text.RegularExpressions.Regex.IsMatch(device, "^[a-f0-9]{32}$"))
        {
            throw new ArgumentException("Dispositivo inválido.");
        }
        await _contestRepository.KickSessionsAsync(currentUser.SiteId, userId, device);
        await _contestRepository.AddExamActionAsync(contestId, currentUser.SiteId, userId,
            device.Length == 0 ? ExamActions.LogoutAll : ExamActions.LogoutDevice, currentUser.UserId);
    }

    private static void EnsureContestMetadata(Contest contest)
    {
        contest.ExamLabIps = ExamActivityAnalyzer.NormalizeLabIps(contest.ExamLabIps);
        // The track is the category the official contests are grouped by (OBI, ICPC_BOLIVIA, ...); the
        // admin may name new ones.
        contest.Track = string.IsNullOrWhiteSpace(contest.Track) ? "GENERAL" : contest.Track.Trim();
        contest.Level = string.IsNullOrWhiteSpace(contest.Level) ? "PRACTICE" : contest.Level;

        // contest.title is varchar(255); longer titles fail in the database with a 500.
        if (contest.Title?.Length > 255)
        {
            throw new ArgumentException("El título del concurso no puede tener más de 255 caracteres.");
        }

        // contest.track is varchar(32).
        if (contest.Track.Length > 32)
        {
            throw new ArgumentException("La categoría del concurso no puede tener más de 32 caracteres.");
        }

        if (contest.Level != "REGIONAL"
            && contest.Level != "NATIONAL"
            && contest.Level != "PRACTICE"
            && contest.Level != "TRAINING")
        {
            throw new ArgumentException("El nivel del concurso debe ser REGIONAL, NATIONAL, PRACTICE o TRAINING.");
        }
    }
}
