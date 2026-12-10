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
            var profileResult = await _userQueryService.GetProfile(username);
            return profileResult switch
            {
                UserProfileDto profile => Ok(profile),
                UserNotFound notFound => NotFound(new { Error = notFound }),
                _ => BadRequest("Unknown error")
            };
        }
        return Unauthorized("User does not found in http context");
    }

    [Authorize]
    [HttpGet("/api/SearchUsers")]
    public async Task<IActionResult> SearchUsers([FromQuery] string username, CancellationToken cancellationToken)
    {
        var searchResult = await _userQueryService.SearchUsersByUsername(username, cancellationToken);
        return searchResult switch
        {
            List<UserSearchItemDto> users => Ok(users),
            InvalidUserSearch invalidSearch => BadRequest(new { Error = invalidSearch.Error }),
            _ => BadRequest("Unknown error")
        };
    }

    [HttpPost]
    public async Task<IActionResult> AddUser([FromBody] AddUserDto dto)
    {
        var addResult = await _userCommandService.AddUser(dto);
        return addResult switch
        {
            UserProfileDto profile => StatusCode(StatusCodes.Status201Created, profile),
            IsExists isExists => Conflict(new { Error = $"{isExists.Error} {isExists.Username}" }),
            IncorrectPassword incorrectPassword => BadRequest(new { Error = incorrectPassword }),
            _ => BadRequest("Unknown error")
        };
    }
}
