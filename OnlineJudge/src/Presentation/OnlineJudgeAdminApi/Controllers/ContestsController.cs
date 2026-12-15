using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Services;
using OnlineJudgeAdmin.Core.Domain.Models;
using OnlineJudgeAdminApi.DataTransferObjects;
using OnlineJudgeAdminApi.Helpers;

namespace OnlineJudgeAdminApi.Controllers;

[ApiController]
[Route("/api/[controller]")]
[Authorize(Roles = AuthorizationRoles.AdministradorDocenteAuxiliar)]
public class ContestsController : ControllerBase
{
    private readonly IContestService _contestService;
    private readonly UserClaimsHelper _userClaimsHelper;
    private readonly IMapper _mapper;
    private readonly CurrentUser _currentUser;

    public ContestsController(IContestService contestService, UserClaimsHelper userClaimsHelper, IMapper mapper)
    {
        _contestService = contestService ?? throw new ArgumentNullException(nameof(contestService));
        _userClaimsHelper = userClaimsHelper ?? throw new ArgumentNullException(nameof(userClaimsHelper));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _currentUser = _userClaimsHelper.GetUserContextRole();
    }

    [HttpGet()]
    public async Task<IActionResult> GetAllContestAsync([FromQuery] bool includePromoted = false, [FromQuery] bool includeDeleted = false)
    {
        return Ok(await _contestService.GetAllContestAsync(_currentUser, includePromoted, includeDeleted));
    }

    [HttpGet("{contestId:int}")]
    public async Task<IActionResult> GetContestById(int contestId)
    {
        return Ok(await _contestService.GetContestById(contestId, _currentUser.SiteId));
    }

    [HttpPost]
    public async Task<IActionResult> CreateContestAsync(ContestForCreation problemForCreation)
    {
        Contest problem = _mapper.Map<Contest>(problemForCreation);
        var claimsIdentity = User.Identity as ClaimsIdentity;
        var userIdClaim = claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier);
        string userIdCreator = userIdClaim?.Value;
        return Ok(await _contestService.CreateContestAsync(userIdCreator, problem, problemForCreation.ManualUserList, _currentUser.SiteId));
    }

    [HttpPut("{contestId:int}")]
    public async Task<IActionResult> UpdateContestAsync(int contestId, ContestForUpdate contestForUpdate)
    {
        Contest contest = _mapper.Map<Contest>(contestForUpdate);
        contest.ContestId = contestId;
        return Ok(await _contestService.UpdateContestAsync(contestId, contest, contestForUpdate.ManualUserList, _currentUser.SiteId));
    }

    // Lets staff fill the exam lab IPs from the lab itself: this is the public IP the server sees.
    [HttpGet("client-ip")]
    public IActionResult GetClientIp()
    {
        return Ok(new { ip = ClientIpHelper.GetClientIp(HttpContext) });
    }

    // Polled by the admin to pop up refused exam attempts; without since it only returns the current time.
    [HttpGet("exam-alerts")]
    public async Task<IActionResult> GetExamAlertsAsync([FromQuery] DateTime? since)
    {
        return Ok(await _contestService.GetExamAlertsAsync(since, _currentUser));
    }

    [HttpGet("{contestId:int}/exam-monitor")]
    public async Task<IActionResult> GetExamMonitorAsync(int contestId)
    {
        return Ok(await _contestService.GetExamMonitorAsync(contestId, _currentUser));
    }

    [HttpDelete("{contestId:int}/exam-sessions/{userId}")]
    public async Task<IActionResult> ReleaseExamSessionAsync(int contestId, string userId)
    {
        await _contestService.ReleaseExamSessionAsync(contestId, userId, _currentUser);
        return NoContent();
    }

    // Without device: every session of the user.
    [HttpPost("{contestId:int}/exam-sessions/{userId}/logout")]
    public async Task<IActionResult> LogOutExamUserAsync(int contestId, string userId, [FromQuery] string? device)
    {
        await _contestService.LogOutExamUserAsync(contestId, userId, device, _currentUser);
        return NoContent();
    }

    [HttpPut("{contestId:int}/promote")]
    public async Task<IActionResult> PromoteContestAsync(int contestId)
    {
        await _contestService.PromoteContestAsync(contestId, _currentUser.SiteId);
        return Ok();
    }

    [HttpDelete("{contestId:int}")]
    [Authorize(Roles = AuthorizationRoles.Administrador)]
    public async Task<IActionResult> DeleteContestAsync(int contestId)
    {
        await _contestService.DeleteContestAsync(contestId, _currentUser.SiteId);
        return NoContent();
    }

    [HttpPut("{contestId:int}/restore")]
    [Authorize(Roles = AuthorizationRoles.Administrador)]
    public async Task<IActionResult> RestoreContestAsync(int contestId)
    {
        await _contestService.RestoreContestAsync(contestId, _currentUser.SiteId);
        return NoContent();
    }
}
