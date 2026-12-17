using System.Net;
using OnlineJudgeAdmin.Core.Application.Services.Helpers;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Application.Services.Implementations;

// The exam rules of the PHP ExamLabMiddleware for API clients (the React site): while a real exam runs,
// only the lab IPs get in, and each student is tied to the first browser (X-Exam-Device) that opened it.
// Every refusal is counted in exam_event for the monitor. Staff are never refused.
public class ExamAccessService
{
    private static readonly IPNetwork DockerNetwork = IPNetwork.Parse("172.16.0.0/12");
    private readonly IContestsRepository _contests;

    public ExamAccessService(IContestsRepository contests)
    {
        _contests = contests ?? throw new ArgumentNullException(nameof(contests));
    }

    public static bool IsDevice(string? device) => device is { Length: 32 } && device.All(Uri.IsHexDigit) && device == device.ToLowerInvariant();

    public async Task<ExamRefusal?> CheckAsync(int siteId, int contestId, CurrentUser? user, string ip, string? device)
    {
        if (user?.Role is UserRolesEnum.Administrador or UserRolesEnum.Docente or UserRolesEnum.Auxiliar)
        {
            return null;
        }

        var labIps = await _contests.GetRunningExamLabIpsAsync(contestId);
        if (labIps is null)
        {
            return null;
        }

        device = IsDevice(device) ? device! : string.Empty;
        var userId = user?.UserId ?? string.Empty;
        IReadOnlyList<IPNetwork> lab;
        try
        {
            lab = ExamActivityAnalyzer.ParseLabIps(labIps);
        }
        catch (ArgumentException)
        {
            lab = Array.Empty<IPNetwork>();
        }

        // 0.0.0.0 or a Docker address means the real client IP is unknown: refusing it would lock out the whole lab.
        var known = IPAddress.TryParse(ip, out var address) && ip != "0.0.0.0" && !DockerNetwork.Contains(address!);
        if (lab.Count > 0 && known && !lab.Any(network => network.Contains(address!)))
        {
            await _contests.CountExamAttemptAsync(contestId, siteId, userId, ip, device, "outside_lab");
            return new ExamRefusal
            {
                Reason = "outside_lab",
                Ip = ip,
                Message = "No puedes ingresar desde esta computadora. El examen solo se puede dar desde: " + string.Join(", ", ExamActivityAnalyzer.SplitLabIps(labIps)),
            };
        }

        // ponytail: a client that sends no device (not the React site) only gets the lab check.
        if (user is null || device.Length == 0)
        {
            return null;
        }

        var session = await _contests.TieExamDeviceAsync(contestId, siteId, userId, device, ip);
        if (session is null || session.Device == device)
        {
            return null;
        }

        await _contests.CountExamAttemptAsync(contestId, siteId, userId, ip, device, "other_session");
        return new ExamRefusal
        {
            Reason = "other_session",
            Ip = ip,
            Message = $"Este examen ya se abrió con tu cuenta en otra computadora o navegador (desde las {session.StartedAt:HH:mm}, IP {session.Ip}). "
                + "Solo se permite un navegador por estudiante: otro navegador, una ventana de incógnito o borrar los datos del sitio cuentan como otra computadora.",
        };
    }
}
