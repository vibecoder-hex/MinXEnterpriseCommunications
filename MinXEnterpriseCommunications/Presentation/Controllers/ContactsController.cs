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
        return result switch
        {
            Guid contactUuid => StatusCode(StatusCodes.Status201Created, new { ContactUuid = contactUuid }),
            InvalidContact invalid => BadRequest(new { Error = invalid.Error }),
            ContactUserNotFound notFound => NotFound(new { Error = notFound.Error }),
            ContactAlreadyExists existing => Conflict(new { Error = existing.Error })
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
        return result switch
        {
            Guid => NoContent(),
            ContactNotFound notFound => NotFound(new { Error = notFound.Error })
        };
    }
}
