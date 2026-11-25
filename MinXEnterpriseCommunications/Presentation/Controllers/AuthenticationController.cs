using Microsoft.AspNetCore.Mvc;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;
using MinXEnterpriseCommunications.Application;

namespace MinXEnterpriseCommunications.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _authService;

    public AuthenticationController(IAuthenticationService authService)
    {
        _authService = authService;
    }
    
    [HttpPost]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var loginResult = await _authService.Login(dto);
        return loginResult switch
        {
            string token => Ok(new { Token = token }),
            UserNotFound userNotFound => NotFound(new { Error = $"{userNotFound.Error} {userNotFound.Username}" }),
            IncorrectPassword incorrectPassword => BadRequest(new { Error = incorrectPassword.Error }),
            _ => BadRequest("Unknown error")
        };
    }
}