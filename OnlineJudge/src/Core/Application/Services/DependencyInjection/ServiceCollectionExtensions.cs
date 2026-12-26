using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineJudgeAdmin.Core.Application.Services.Implementations;
using OnlineJudgeAdmin.Core.Application.Services.Implementations.IdeIntegration;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;

namespace OnlineJudgeAdmin.Core.Application.Services.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IProblemService, ProblemService>();
        services.AddScoped<IProblemPackageService, ProblemPackageService>();
        services.AddScoped<ITopicService, TopicService>();
        services.AddScoped<IProblemClassifierService, ProblemClassifierService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IContestService, ContestService>();
        services.AddScoped<IContestPackageService, ContestPackageService>();
        services.AddScoped<IProblemScoringService, ProblemScoringService>();
        services.AddScoped<IProblemReviewService, ProblemReviewService>();
        services.AddScoped<IOlympiadTaskImportService, OlympiadTaskImportService>();
        services.AddScoped<IContestSimilarityService, ContestSimilarityService>();
        services.AddScoped<IContestMachinesService, ContestMachinesService>();
        services.AddScoped<IMachinesPanelService, MachinesPanelService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IProgrammingLanguageService, ProgrammingLanguageService>();
        services.AddScoped<IBlockRuleService, BlockRuleService>();
        services.AddScoped<ISiteService, SiteService>();
        services.AddScoped<IContestClarificationService, ContestClarificationService>();
        services.AddScoped<IFileManagerService, FileManagerService>();
        services.AddScoped<IProblemFilesService, ProblemFilesService>();
        services.AddScoped<IBocaImportService, BocaImportService>();
        services.AddScoped<IStatiscService, StaticsServices>();
        services.AddScoped<IJudgeService, JudgeService>();
        services.AddScoped<ISolutionService, SolutionService>();
        services.AddScoped<IAcademicService, AcademicService>();
        services.AddScoped<ILearningPathService, LearningPathService>();
        services.AddScoped<IPasswordRecoveryEmailService, PasswordRecoveryEmailService>();
        services.AddScoped<IWelcomeEmailService, WelcomeEmailService>();
        services.AddScoped<IAccountEmailService, AccountEmailService>();
        services.AddScoped<IUserNameService, UserNameService>();
        services.AddScoped<IPublicService, PublicService>();
        services.AddScoped<IPublicAuthService, PublicAuthService>();
        services.AddScoped<IIdeLanguageDefinitionService, IdeLanguageDefinitionService>();
        services.AddScoped<IIdeContextService, IdeContextService>();
        services.AddScoped<IIdeSubmissionService, IdeSubmissionService>();
        services.AddScoped<IScheduleService, ScheduleService>();
        return services;
    }
}
