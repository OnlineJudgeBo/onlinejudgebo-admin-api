using FluentValidation;
using System.Text.RegularExpressions;
using OnlineJudgeAdmin.Core.Application.Services.Helpers;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;
using OnlineJudgeAdmin.Core.Domain.Models;

namespace OnlineJudgeAdmin.Core.Application.Services.Implementations;
public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IValidator<Problem> _userValidation;

    public UserService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IValidator<Problem> userValidator)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _roleRepository = roleRepository ?? throw new ArgumentNullException(nameof(roleRepository));
        _userValidation = userValidator ?? throw new ArgumentNullException(nameof(userValidator));
    }

    public async Task<IEnumerable<User>> GetAllUserProfilesAsync(CurrentUser currentUser, int siteId)
    {
        EnsureUserManager(currentUser, siteId);
        return await _userRepository.GetAllUsersProfilesAsync(siteId);
    }

    public async Task<bool> CheckUsernameAvailable(UserProfile userProfile, int siteId)
    {
        return await _userRepository.CheckUsernameAvailable(userProfile, siteId);
    }

    public async Task<bool> CheckUserEmailAvailable(UserProfile userProfile, int siteId)
    {
        return await _userRepository.CheckUserEmailAvailable(userProfile, siteId);
    }

    public async Task<IEnumerable<User>> SearchUserProfilesAsync(CurrentUser currentUser, string searchTerm, int siteId)
    {
        EnsureUserManager(currentUser, siteId);
        return await _userRepository.SearchUserProfilesAsync(searchTerm, siteId);
    }

    public async Task<UserProfile> UpdateUserProfile(CurrentUser currentUser, User userToUpdate, string userId, int siteId)
    {
        EnsureSameSite(currentUser, siteId);
        if (!string.Equals(currentUser.UserId, userId, StringComparison.Ordinal)
            && currentUser.Role is not UserRolesEnum.Administrador and not UserRolesEnum.Auxiliar)
            throw new UnauthorizedAccessException("Only the user themself, an administrator, or an assistant can update the profile.");

        userToUpdate.UserId = userToUpdate.UserId?.Trim();
        if (userToUpdate.UserId != userId)
        {
            // Same rule as public registration (PublicService.Register).
            if (string.IsNullOrEmpty(userToUpdate.UserId) || !Regex.IsMatch(userToUpdate.UserId, "^[A-Za-z0-9_]{3,20}$"))
                throw new ArgumentException("El nombre de usuario debe tener de 3 a 20 caracteres: letras, números o guion bajo.");
            if (await _userRepository.UserIdExists(userToUpdate.UserId, userId))
                throw new ArgumentException($"El nombre de usuario {userToUpdate.UserId} ya está en uso.");

            await _userRepository.UpdateUser(userToUpdate, userId, siteId);
        }
        userToUpdate.UserProfile.UserId = userToUpdate.UserId;
        return await _userRepository.UpdateUserProfile(userToUpdate.UserProfile, siteId);
    }

    public async Task ChangePassword(CurrentUser currentUser, string password, string userId, int siteId)
    {
        EnsureSameSite(currentUser, siteId);
        if (!string.Equals(currentUser.UserId, userId, StringComparison.Ordinal)
            && currentUser.Role is not UserRolesEnum.Administrador and not UserRolesEnum.Auxiliar)
        {
            throw new UnauthorizedAccessException("Only the user themself, an administrator, or an assistant can change the password.");
        }

        string passwordEncrypt = GeneratePasswordHash(password);
        await _userRepository.ChangePassword(passwordEncrypt, userId, siteId);
    }

    public async Task DeleteRoleAsync(CurrentUser currentUser, string userId, int roleId, int siteId)
    {
        EnsureSameSite(currentUser, siteId);
        // Teachers may take away Docente and Auxiliar, never Administrador (same rule as RolesController).
        var roleName = (await _roleRepository.GetAllRolesAsync()).FirstOrDefault(role => role.RoleId == roleId)?.RoleName;
        var teacherRole = currentUser.Role == UserRolesEnum.Docente
            && roleName is nameof(UserRolesEnum.Docente) or nameof(UserRolesEnum.Auxiliar);
        if (currentUser.Role != UserRolesEnum.Administrador && !teacherRole)
        {
            throw new UnauthorizedAccessException("Only administrators can delete this role.");
        }

        await _userRepository.DeleteRoleAsync(userId, roleId, siteId);
    }

    public async Task DeleteUserAsync(CurrentUser currentUser, string userId, int siteId)
    {
        EnsureSameSite(currentUser, siteId);
        if (currentUser.Role != UserRolesEnum.Administrador)
        {
            throw new UnauthorizedAccessException("Only administrators can delete users.");
        }

        await _userRepository.DeleteUserAsync(userId, siteId);
    }

    private static void EnsureSameSite(CurrentUser currentUser, int siteId)
    {
        ArgumentNullException.ThrowIfNull(currentUser);
        if (siteId <= 0 || currentUser.SiteId != siteId)
            throw new UnauthorizedAccessException("The user does not belong to the requested site.");
    }

    private static void EnsureUserManager(CurrentUser currentUser, int siteId)
    {
        EnsureSameSite(currentUser, siteId);
        if (currentUser.Role is not UserRolesEnum.Administrador and not UserRolesEnum.Auxiliar and not UserRolesEnum.Docente)
            throw new UnauthorizedAccessException("Only administrators, assistants, or teachers can view users.");
    }

    private static string GeneratePasswordHash(string password)
    {
        return LegacyPasswordHash.Generate(password);
    }
}
