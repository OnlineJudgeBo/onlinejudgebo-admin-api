using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OnlineJudgeAdmin.Core.Application.Services.Helpers;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Infrastructure;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;
using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Application.Services.Implementations;

public class AccountEmailService : IAccountEmailService
{
    private static readonly Dictionary<string, string> RoleDescriptions = new()
    {
        [nameof(UserRolesEnum.Administrador)] = "Ahora puedes administrar el sitio: usuarios, problemas y concursos.",
        [nameof(UserRolesEnum.Docente)] = "Ahora puedes crear concursos y exámenes, usar el monitor de examen y dar el rol de Auxiliar a tus ayudantes.",
        [nameof(UserRolesEnum.Auxiliar)] = "Ahora puedes ayudar en los concursos: ver envíos, responder aclaraciones y usar el monitor de examen.",
    };

    private readonly IConfiguration _configuration;
    private readonly ILogger<AccountEmailService> _logger;
    private readonly IEmailSender _sender;
    private readonly IUserRepository _users;

    public AccountEmailService(IConfiguration configuration, ILogger<AccountEmailService> logger, IEmailSender sender, IUserRepository users)
    {
        _configuration = configuration;
        _logger = logger;
        _sender = sender;
        _users = users;
    }

    public async Task SendRoleGrantedAsync(int siteId, string userId, string roleName, string grantedBy)
    {
        var email = (await _users.GetContactAsync(userId, siteId))?.Email;

        await SendAsync(siteId, email, userId, $"Ahora eres {roleName} en {AppName(siteId)}",
            $"Hola {userId}:",
            $"{grantedBy} te dio el rol {roleName} en {AppName(siteId)}.",
            RoleDescriptions.GetValueOrDefault(roleName, "Ya puedes usar las nuevas opciones del panel."),
            AdminUrl(siteId) is { } url ? $"Entra al panel de administración: {url}" : "Las nuevas opciones aparecen en el panel de administración.");
    }

    public Task SendNameHiddenAsync(int siteId, string email, string oldUserId, string? reason) =>
        SendAsync(siteId, email, oldUserId, $"Tu nombre de usuario en {AppName(siteId)} necesita un cambio",
            $"Hola:",
            $"Tu nombre de usuario \"{oldUserId}\" no es apropiado para {AppName(siteId)}, que usan estudiantes de todas las edades.",
            string.IsNullOrWhiteSpace(reason) ? null : $"Motivo: {reason.Trim()}",
            "Tu cuenta y todos tus envíos siguen intactos, pero mientras tanto tu nombre aparece como \"Usuario oculto\" y no puedes enviar soluciones.",
            $"Para arreglarlo, inicia sesión con tu usuario de siempre (o con este correo) y el sistema te pedirá elegir un nombre de usuario nuevo. Solo toma un minuto.",
            "Gracias por entender.");

    public Task SendNameChangedAsync(int siteId, string email, string newUserId) =>
        SendAsync(siteId, email, newUserId, $"Tu nuevo nombre de usuario en {AppName(siteId)}",
            $"Hola {newUserId}:",
            $"Listo, tu nombre de usuario ahora es \"{newUserId}\". Desde hoy inicia sesión con ese nombre (o con este correo); tu contraseña es la misma.",
            "Tu cuenta vuelve a estar visible y ya puedes enviar soluciones.");

    private string AppName(int siteId) => Setting(siteId, "AppName", "WelcomeEmail:AppName") ?? "Juez Virtual";

    private string? AdminUrl(int siteId) => Setting(siteId, "AdminUrl");

    private string? Setting(int siteId, string key, params string[] legacyKeys) => SiteEmailSettings.Get(_configuration, siteId, key, legacyKeys);

    private async Task SendAsync(int siteId, string? email, string toName, string subject, params string?[] paragraphs)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            _logger.LogInformation("Account email skipped: {User} has no email", toName);
            return;
        }

        var host = Setting(siteId, "Smtp:Host", "WelcomeEmail:SmtpHost", "PasswordRecovery:SmtpHost");
        var username = Setting(siteId, "Smtp:Username", "WelcomeEmail:SmtpUsername", "PasswordRecovery:SmtpUsername");
        var password = Setting(siteId, "Smtp:Password", "WelcomeEmail:SmtpPassword", "PasswordRecovery:SmtpPassword");
        var fromEmail = Setting(siteId, "Smtp:From:Email", "WelcomeEmail:FromEmail", "PasswordRecovery:FromEmail") ?? username;
        if (host == null || username == null || password == null || fromEmail == null)
        {
            _logger.LogWarning("Account email skipped: SMTP is not configured for site {SiteId}", siteId);
            return;
        }

        var port = int.TryParse(Setting(siteId, "Smtp:Port", "WelcomeEmail:SmtpPort", "PasswordRecovery:SmtpPort"), out var p) ? p : 465;
        var useSsl = !bool.TryParse(Setting(siteId, "Smtp:UseSsl", "WelcomeEmail:UseSsl", "PasswordRecovery:UseSsl"), out var ssl) || ssl;
        var fromName = Setting(siteId, "Smtp:From:Name", "WelcomeEmail:FromName", "PasswordRecovery:FromName") ?? AppName(siteId);

        var lines = paragraphs.Where(line => !string.IsNullOrWhiteSpace(line)).Cast<string>().ToList();
        var text = string.Join("\n\n", lines);
        var html = "<div style=\"font-family:Arial,sans-serif;color:#172033;max-width:600px;margin:auto;font-size:15px;line-height:1.6\">"
            + string.Concat(lines.Select(line => $"<p>{WebUtility.HtmlEncode(line)}</p>"))
            + $"<p style=\"color:#6a7385;font-size:12px\">Este es un correo automático de {WebUtility.HtmlEncode(AppName(siteId))}.</p></div>";

        try
        {
            await _sender.SendAsync(new EmailMessage(host, port, useSsl, username, password, fromEmail, fromName, email, toName, subject, text, html));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Account email to {User} failed", toName);
        }
    }
}
