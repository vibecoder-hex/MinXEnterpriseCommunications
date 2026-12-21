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

    [HttpGet("Groups")]
    public async Task<IActionResult> GetGroupChats(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        return Ok(await _chatQueryService.GetGroupChats(userUuid, cancellationToken));
    }

    [HttpPost("Groups")]
    public async Task<IActionResult> CreateGroupChat([FromBody] CreateGroupChatDto dto)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _chatCommandService.CreateGroupChat(userUuid, dto.UserUuids, dto.Name);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new { ChatUuid = result.Value })
            : BadRequest(new { result.Error });
    }

    [HttpPost("Private")]
    public async Task<IActionResult> OpenPrivateChat([FromBody] OpenPrivateChatDto dto)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _chatCommandService.OpenPrivateChat(userUuid, dto.Username);
        if (result.IsSuccess)
            return Ok(result.Value);

        return result.ErrorType == ErrorType.NotFound
            ? NotFound(new { result.Error })
            : BadRequest(new { result.Error });
    }

    [HttpDelete("{chatUuid:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteChat(Guid chatUuid, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _chatCommandService.DeleteChat(chatUuid, userUuid, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : NotFound(new { result.Error });
    }

    [HttpGet("{chatUuid:guid}/Messages")]
    public async Task<IActionResult> GetMessages(Guid chatUuid, [FromQuery] Guid? before,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userUuid))
            return Unauthorized();

        var result = await _chatQueryService.GetMessages(chatUuid, userUuid, before, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(new { result.Error });
    }
}
