using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Presentation.Controllers;

[ApiController]
[Route("/api/[controller]")]
public class UserController : ControllerBase
{
    private readonly IUserQueryService _userQueryService;
    private readonly IUserCommandService _userCommandService;
    
    public UserController(IUserQueryService userQueryService, IUserCommandService userCommandService)
    {
        _userQueryService = userQueryService;
        _userCommandService = userCommandService;
    }

    [Authorize]
    [HttpGet]
    [HttpGet("Profile")]
    public async Task<IActionResult> Profile()
    {
        string? username = HttpContext.User.FindFirst(ClaimTypes.Name)?.Value;
        if (!string.IsNullOrEmpty(username))
        {
            var result = await _userQueryService.GetProfile(username);
            return result.IsSuccess
                ? Ok(result.Value)
                : NotFound(new { Error = new { Username = username, result.Error } });
        }
        return Unauthorized("User does not found in http context");
    }

    [Authorize]
    [HttpGet("/api/SearchUsers")]
    public async Task<IActionResult> SearchUsers([FromQuery] string username, CancellationToken cancellationToken)
    {
        var result = await _userQueryService.SearchUsersByUsername(username, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(new { result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> AddUser([FromBody] AddUserDto dto)
    {
        var result = await _userCommandService.AddUser(dto);
        if (result.IsSuccess)
            return StatusCode(StatusCodes.Status201Created, result.Value);

        return result.ErrorType == ErrorType.Conflict
            ? Conflict(new { result.Error })
            : BadRequest(new { Error = new { result.Error } });
    }
}
