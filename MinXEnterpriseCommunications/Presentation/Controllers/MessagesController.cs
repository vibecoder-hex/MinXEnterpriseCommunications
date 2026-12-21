using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinXEnterpriseCommunications.Application.Interfaces;

namespace MinXEnterpriseCommunications.Presentation.Controllers;

[Authorize]
[ApiController]
[Route("/api/Chats/{chatUuid:guid}/[controller]")]
public class MessagesController : ControllerBase
{
    private readonly IMessageQueryService _messageQueryService;

    public MessagesController(IMessageQueryService messageQueryService)
    {
        _messageQueryService = messageQueryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages(Guid chatUuid, [FromQuery] Guid? before,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _messageQueryService.GetMessages(chatUuid, userUuid, before, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(new { result.Error });
    }
}
