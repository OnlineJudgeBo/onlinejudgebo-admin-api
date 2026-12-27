using Moq;
using OnlineJudgeAdmin.Core.Application.Services.Implementations;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;
using OnlineJudgeAdmin.Core.Domain.Models;
using Xunit;

public class UserNameServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IAccountEmailService> _emails = new();

    private UserNameService Service => new(_users.Object, _emails.Object);

    private static CurrentUser As(UserRolesEnum role, string id = "admin") => new() { UserId = id, SiteId = 2, Role = role };

    [Fact]
    public async Task Hide_RenamesToAPlaceholderAndEmails()
    {
        _users.Setup(item => item.GetContactAsync("badname", 2)).ReturnsAsync(new UserContact("badname", "b@x.com", "Bad"));

        await Service.HideAsync(As(UserRolesEnum.Administrador), "badname", "  lenguaje ofensivo ");

        _users.Verify(item => item.HideUserNameAsync("badname", It.Is<string>(name => name.StartsWith("oculto_") && name.Length == 13), 2, "lenguaje ofensivo", "admin"));
        _emails.Verify(item => item.SendNameHiddenAsync(2, "b@x.com", "badname", "lenguaje ofensivo"));
    }

    [Theory]
    [InlineData(UserRolesEnum.Docente)]
    [InlineData(UserRolesEnum.Auxiliar)]
    [InlineData(UserRolesEnum.Invitado)]
    public async Task Hide_OnlyAdministrators(UserRolesEnum role)
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Service.HideAsync(As(role), "badname", null));
        _users.Verify(item => item.HideUserNameAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Hide_AlreadyHidden_IsRefused()
    {
        _users.Setup(item => item.GetContactAsync("oculto_123456", 2)).ReturnsAsync(new UserContact("oculto_123456", null, "Usuario oculto"));
        _users.Setup(item => item.GetPendingRenameAsync("oculto_123456")).ReturnsAsync(new PendingRename { UserId = "oculto_123456" });

        await Assert.ThrowsAsync<ArgumentException>(() => Service.HideAsync(As(UserRolesEnum.Administrador), "oculto_123456", null));
    }

    private void Pending(string oldNick) => _users.Setup(item => item.GetPendingRenameAsync("oculto_123456"))
        .ReturnsAsync(new PendingRename { OldUserId = "badname", UserId = "oculto_123456", OldNick = oldNick });

    [Theory]
    [InlineData("Juan Perez", "Juan Perez")]
    [InlineData("el BADNAME", "juan_p")]
    [InlineData("", "juan_p")]
    public async Task Choose_RenamesKeepsACleanNickAndEmails(string oldNick, string expectedNick)
    {
        Pending(oldNick);
        _users.Setup(item => item.GetContactAsync("juan_p", 2)).ReturnsAsync(new UserContact("juan_p", "j@x.com", expectedNick));

        Assert.Equal("juan_p", await Service.ChooseAsync(As(UserRolesEnum.Invitado, "oculto_123456"), " juan_p "));

        _users.Verify(item => item.CompleteRenameAsync("oculto_123456", "juan_p", expectedNick, 2));
        _emails.Verify(item => item.SendNameChangedAsync(2, "j@x.com", "juan_p"));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("con espacio")]
    [InlineData("oculto_999999")]
    [InlineData("BadName")]
    [InlineData("tomado")]
    [InlineData("reservado")]
    public async Task Choose_RefusesInvalidTakenOrReservedNames(string name)
    {
        Pending("x");
        _users.Setup(item => item.UserIdExists("tomado", "")).ReturnsAsync(true);
        _users.Setup(item => item.IsHiddenNameAsync("reservado")).ReturnsAsync(true);

        await Assert.ThrowsAsync<ArgumentException>(() => Service.ChooseAsync(As(UserRolesEnum.Invitado, "oculto_123456"), name));
        _users.Verify(item => item.CompleteRenameAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Choose_WithoutHiddenName_IsRefused()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service.ChooseAsync(As(UserRolesEnum.Invitado, "ana"), "ana2"));
    }
}
