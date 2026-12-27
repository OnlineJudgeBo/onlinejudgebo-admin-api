using System.Security.Cryptography;
using System.Text.RegularExpressions;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;
using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Application.Services.Implementations;

// An administrator hides an inappropriate username; its owner then chooses a new one (see
// UserRepository.HideUserNameAsync). Both steps send the user an email.
public class UserNameService : IUserNameService
{
    public const string PlaceholderPrefix = "oculto_";

    private readonly IUserRepository _users;
    private readonly IAccountEmailService _emails;

    public UserNameService(IUserRepository users, IAccountEmailService emails)
    {
        _users = users;
        _emails = emails;
    }

    public async Task HideAsync(CurrentUser currentUser, string userId, string? reason)
    {
        if (currentUser.Role != UserRolesEnum.Administrador)
            throw new UnauthorizedAccessException("Solo un administrador puede ocultar nombres de usuario.");
        if (string.Equals(currentUser.UserId, userId, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("No puedes ocultar tu propio nombre de usuario.");

        var contact = await _users.GetContactAsync(userId, currentUser.SiteId)
            ?? throw new KeyNotFoundException($"El usuario {userId} no existe en este sitio.");
        if (await _users.GetPendingRenameAsync(contact.UserId) != null)
            throw new ArgumentException("Este usuario ya está oculto y aún no eligió un nombre nuevo.");

        string placeholder;
        do
            placeholder = PlaceholderPrefix + RandomNumberGenerator.GetInt32(100000, 1000000);
        while (await _users.UserIdExists(placeholder, ""));

        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()[..Math.Min(reason.Trim().Length, 255)];
        await _users.HideUserNameAsync(contact.UserId, placeholder, currentUser.SiteId, reason, currentUser.UserId);
        await _emails.SendNameHiddenAsync(currentUser.SiteId, contact.Email ?? "", contact.UserId, reason);
    }

    public async Task<string> ChooseAsync(CurrentUser currentUser, string newUserId)
    {
        var pending = await _users.GetPendingRenameAsync(currentUser.UserId)
            ?? throw new ArgumentException("Tu nombre de usuario no necesita cambios.");

        newUserId = (newUserId ?? "").Trim();
        // Same rule as registration and the admin's profile edit.
        if (!Regex.IsMatch(newUserId, "^[A-Za-z0-9_]{3,20}$"))
            throw new ArgumentException("El nombre de usuario debe tener de 3 a 20 caracteres: letras, números o guion bajo.");
        if (newUserId.StartsWith(PlaceholderPrefix, StringComparison.OrdinalIgnoreCase)
            || string.Equals(newUserId, pending.OldUserId, StringComparison.OrdinalIgnoreCase)
            || await _users.IsHiddenNameAsync(newUserId))
            throw new ArgumentException("Ese nombre de usuario no está disponible. Elige otro.");
        if (await _users.UserIdExists(newUserId, ""))
            throw new ArgumentException($"El nombre de usuario {newUserId} ya está en uso.");

        // The nick comes back unless it repeated the hidden name.
        var nick = string.IsNullOrWhiteSpace(pending.OldNick) || pending.OldNick.Contains(pending.OldUserId, StringComparison.OrdinalIgnoreCase)
            ? newUserId
            : pending.OldNick;
        await _users.CompleteRenameAsync(currentUser.UserId, newUserId, nick, currentUser.SiteId);

        var contact = await _users.GetContactAsync(newUserId, currentUser.SiteId);
        await _emails.SendNameChangedAsync(currentUser.SiteId, contact?.Email ?? "", newUserId);
        return newUserId;
    }

    public async Task<bool> IsPendingAsync(string userId) => await _users.GetPendingRenameAsync(userId) != null;
}
