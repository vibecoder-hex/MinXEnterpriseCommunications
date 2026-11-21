using Microsoft.AspNetCore.Mvc;
using MinXEnterpriseCommunications.Presentation.Models;

namespace MinXEnterpriseCommunications.Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController : ControllerBase
{
    [HttpPost]
    public IActionResult Login([FromBody] LoginDto loginDto)
    {
        return Ok(loginDto);
    }
}