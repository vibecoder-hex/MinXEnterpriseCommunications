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
        var result = await _authService.Login(dto);
        if (result.IsSuccess)
            return Ok(new { Token = result.Value });

        return result.ErrorType == ErrorType.NotFound
            ? NotFound(new { result.Error })
            : BadRequest(new { result.Error });
    }
}
