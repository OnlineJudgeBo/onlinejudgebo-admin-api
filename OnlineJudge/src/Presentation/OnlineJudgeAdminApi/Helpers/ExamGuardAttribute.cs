using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OnlineJudgeAdmin.Core.Application.Services.Implementations;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;

namespace OnlineJudgeAdminApi.Helpers;

// On public endpoints of a contest (argument contestId, or a body with ContestId): refuses with 403 and
// an ExamRefusal while the contest runs as an exam and this request breaks its rules (ExamAccessService).
[AttributeUsage(AttributeTargets.Method)]
public sealed class ExamGuardAttribute : Attribute, IAsyncActionFilter
{
    public const string DeviceHeader = "X-Exam-Device";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var contestId = ContestIdOf(context.ActionArguments);
        if (contestId is > 0)
        {
            var http = context.HttpContext;
            var user = http.RequestServices.GetRequiredService<UserClaimsHelper>().TryGetUserContextRole();
            var siteId = user?.SiteId ?? (context.ActionArguments.TryGetValue("siteId", out var site) && site is int value ? value : 1);
            var access = new ExamAccessService(http.RequestServices.GetRequiredService<IContestsRepository>());
            var refusal = await access.CheckAsync(siteId, contestId.Value, user, ClientIpHelper.GetClientIp(http), http.Request.Headers[DeviceHeader].FirstOrDefault());
            if (refusal is not null)
            {
                context.Result = new ObjectResult(refusal) { StatusCode = StatusCodes.Status403Forbidden };
                return;
            }
        }

        await next();
    }

    private static int? ContestIdOf(IDictionary<string, object?> arguments)
    {
        if (arguments.TryGetValue("contestId", out var value) && value is int id)
        {
            return id;
        }

        return arguments.Values
            .Select(argument => argument?.GetType().GetProperty("ContestId")?.GetValue(argument))
            .OfType<int>()
            .FirstOrDefault(id => id > 0) is var found and > 0 ? found : null;
    }
}
