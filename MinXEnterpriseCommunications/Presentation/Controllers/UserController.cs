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
    private readonly IUserManagementService _userManager;
    
    public UserController(IUserManagementService userManager)
    {
        _userManager = userManager;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        string? username = HttpContext.User.FindFirst(ClaimTypes.Name)?.Value;
        if (!string.IsNullOrEmpty(username))
        {
            var profileResult = await _userManager.GetProfile(username);
            return profileResult switch
            {
                UserProfileDto profile => Ok(profile),
                UserNotFound notFound => NotFound(new { Error = notFound }),
                _ => BadRequest("Unknown error")
            };
        }
        return Unauthorized("User does not found in http context");
    }
}