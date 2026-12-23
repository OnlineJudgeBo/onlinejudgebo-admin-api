using Moq;
using OnlineJudgeAdmin.Core.Application.Services.Implementations;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Domain.Models;
using Xunit;

public class ExamAccessServiceTests
{
    private const string DeviceA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string DeviceB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private readonly Mock<IContestsRepository> _contests = new();

    private ExamAccessService Service => new(_contests.Object);

    private static CurrentUser Student(string id = "ana") => new() { UserId = id, SiteId = 3, Role = UserRolesEnum.Invitado };

    private void RunningExam(string labIps) => _contests.Setup(item => item.GetRunningExamLabIpsAsync(7)).ReturnsAsync(labIps);

    [Fact]
    public async Task NotARunningExam_LetsEveryoneIn()
    {
        _contests.Setup(item => item.GetRunningExamLabIpsAsync(7)).ReturnsAsync((string?)null);

        Assert.Null(await Service.CheckAsync(3, 7, Student(), "9.9.9.9", DeviceA));
    }

    [Fact]
    public async Task OutsideTheLab_IsRefusedAndCounted_EvenWithoutLogin()
    {
        RunningExam("166.114.143.0/24");

        var refusal = await Service.CheckAsync(3, 7, null, "200.1.1.1", DeviceA);

        Assert.Equal("outside_lab", refusal!.Reason);
        Assert.Contains("166.114.143.0/24", refusal.Message);
        _contests.Verify(item => item.CountExamAttemptAsync(7, 3, "", "200.1.1.1", DeviceA, "outside_lab"), Times.Once);
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("172.18.0.5")]
    public async Task UnknownClientIp_IsNotRefusedByTheLabRule(string ip)
    {
        RunningExam("166.114.143.18");

        Assert.Null(await Service.CheckAsync(3, 7, null, ip, null));
    }

    [Fact]
    public async Task Staff_AreNeverRefused()
    {
        RunningExam("166.114.143.18");

        Assert.Null(await Service.CheckAsync(3, 7, new CurrentUser { UserId = "aux", SiteId = 3, Role = UserRolesEnum.Auxiliar }, "200.1.1.1", DeviceA));
        _contests.Verify(item => item.GetRunningExamLabIpsAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task FirstBrowser_KeepsTheExam_AndASecondOneIsRefused()
    {
        RunningExam("");
        _contests.Setup(item => item.TieExamDeviceAsync(7, 3, "ana", It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new ExamDeviceRow { Device = DeviceA, Ip = "166.114.143.18", StartedAt = new DateTime(2026, 12, 17, 8, 22, 0) });

        Assert.Null(await Service.CheckAsync(3, 7, Student(), "166.114.143.18", DeviceA));
        var refusal = await Service.CheckAsync(3, 7, Student(), "166.114.143.18", DeviceB);

        Assert.Equal("other_session", refusal!.Reason);
        Assert.Contains("08:22", refusal.Message);
        _contests.Verify(item => item.CountExamAttemptAsync(7, 3, "ana", "166.114.143.18", DeviceB, "other_session"), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-device")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task WithoutAValidDevice_OnlyTheLabRuleApplies(string? device)
    {
        RunningExam("");

        Assert.Null(await Service.CheckAsync(3, 7, Student(), "166.114.143.18", device));
        _contests.Verify(item => item.TieExamDeviceAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}
