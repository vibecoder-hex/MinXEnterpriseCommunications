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
public class ContactsController : ControllerBase
{
    private readonly IContactQueryService _contactQueryService;
    private readonly IContactCommandService _contactCommandService;

    public ContactsController(IContactQueryService contactQueryService, IContactCommandService contactCommandService)
    {
        _contactQueryService = contactQueryService;
        _contactCommandService = contactCommandService;
    }

    [HttpGet]
    public async Task<IActionResult> GetContacts(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerUuid))
            return Unauthorized();

        return Ok(await _contactQueryService.GetContacts(ownerUuid, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> AddContact([FromBody] AddContactDto dto, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerUuid))
            return Unauthorized();

        var result = await _contactCommandService.AddContact(ownerUuid, dto.UserUuid, cancellationToken);
        if (result.IsSuccess)
            return StatusCode(StatusCodes.Status201Created, new { ContactUuid = result.Value });

        return result.ErrorType switch
        {
            ErrorType.NotFound => NotFound(new { result.Error }),
            ErrorType.Conflict => Conflict(new { result.Error }),
            _ => BadRequest(new { result.Error })
        };
    }

    [HttpDelete("{contactUuid:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteContact(Guid contactUuid, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerUuid))
            return Unauthorized();

        var result = await _contactCommandService.DeleteContact(contactUuid, ownerUuid, cancellationToken);
        return result.IsSuccess
            ? NoContent()
            : NotFound(new { result.Error });
    }
}
