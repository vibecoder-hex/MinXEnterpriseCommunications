using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinXEnterpriseCommunications.Application;
using MinXEnterpriseCommunications.Application.Interfaces;
using MinXEnterpriseCommunications.Application.Models;

namespace MinXEnterpriseCommunications.Presentation.Controllers;

[Authorize]
[ApiController]
[Route("/api/[controller]")]
public class ChatsController : ControllerBase
{
    private readonly IChatQueryService _chatQueryService;
    private readonly IChatCommandService _chatCommandService;

    public ChatsController(IChatQueryService chatQueryService, IChatCommandService chatCommandService)
    {
        _chatQueryService = chatQueryService;
        _chatCommandService = chatCommandService;
    }

    [HttpGet]
    public async Task<IActionResult> GetPrivateChats(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        return Ok(await _chatQueryService.GetPrivateChats(userUuid, cancellationToken));
    }

    [HttpPost("Private")]
    public async Task<IActionResult> OpenPrivateChat([FromBody] OpenPrivateChatDto dto)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _chatCommandService.OpenPrivateChat(userUuid, dto.Username);
        return result switch
        {
            PrivateChatDto chat => Ok(chat),
            UserNotFound notFound => NotFound(new { Error = notFound.Error }),
            InvalidChatParticipants invalid => BadRequest(new { Error = invalid.Error })
        };
    }

    [HttpGet("{chatUuid:guid}/Messages")]
    public async Task<IActionResult> GetMessages(Guid chatUuid, [FromQuery] Guid? before,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _chatQueryService.GetMessages(chatUuid, userUuid, before, cancellationToken);
        return result switch
        {
            MessagePageDto page => Ok(page),
            InvalidMessageCursor invalid => BadRequest(new { Error = invalid.Error })
        };
    }
}
