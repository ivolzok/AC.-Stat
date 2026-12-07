using Backend.Api.DTOs.Groups;
using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.CreateGroup;
using Backend.Application.Groups.Commands.CreateInvitation;
using Backend.Application.Groups.Commands.DeleteGroup;
using Backend.Application.Groups.Commands.DeleteInvitation;
using Backend.Application.Groups.Commands.DeleteMember;
using Backend.Application.Groups.Commands.JoinGroup;
using Backend.Application.Groups.Commands.UpdateGroup;
using Backend.Application.Groups.Commands.UpdateMemberRole;
using Backend.Application.Groups.Queries.GetGroup;
using Backend.Application.Groups.Queries.GetGroups;
using Backend.Application.Groups.Queries.GetInvitations;
using Backend.Application.Groups.Queries.GetMembers;
using Backend.Application.Groups.Queries.ResolveInvitation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Groups;

[ApiController]
[Route("api/v1/groups")]
[Authorize]
public sealed class GroupsController : ControllerBase
{
    private readonly ISender _sender;

    public GroupsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetGroups(CancellationToken ct)
    {
        var query = new GetGroupsQuery(GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup(
        [FromBody] CreateGroupRequest request,
        CancellationToken ct)
    {
        var command = new CreateGroupCommand(GetCurrentUserId(), request.Name, request.Description);

        await _sender.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "Группа создана"
        });
    }

    [HttpGet("{groupId:int}")]
    public async Task<IActionResult> GetGroup([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetGroupQuery(GetCurrentUserId(), groupId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("{groupId:int}")]
    public async Task<IActionResult> UpdateGroup(
        [FromRoute] int groupId,
        [FromBody] UpdateGroupRequest request,
        CancellationToken ct)
    {
        var command = new UpdateGroupCommand(
            GetCurrentUserId(),
            groupId,
            request.Name,
            request.Description);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Данные изменены"
        });
    }

    [HttpDelete("{groupId:int}")]
    public async Task<IActionResult> DeleteGroup([FromRoute] int groupId, CancellationToken ct)
    {
        var command = new DeleteGroupCommand(GetCurrentUserId(), groupId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Группа удалена"
        });
    }

    [HttpGet("{groupId:int}/members")]
    public async Task<IActionResult> GetMembers([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetMembersQuery(GetCurrentUserId(), groupId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpDelete("{groupId:int}/members/{userId:int}")]
    public async Task<IActionResult> DeleteMember(
        [FromRoute] int groupId,
        [FromRoute] int userId,
        CancellationToken ct)
    {
        var command = new DeleteMemberCommand(GetCurrentUserId(), groupId, userId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Участник удалён из группы"
        });
    }

    [HttpPut("{groupId:int}/members/{userId:int}")]
    public async Task<IActionResult> UpdateMemberRole(
        [FromRoute] int groupId,
        [FromRoute] int userId,
        [FromBody] UpdateMemberRoleRequest request,
        CancellationToken ct)
    {
        var command = new UpdateMemberRoleCommand(GetCurrentUserId(), groupId, userId, request.Role);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Роль измененена"
        });
    }

    [HttpGet("{groupId:int}/invites")]
    public async Task<IActionResult> GetInvitations([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetInvitationsQuery(GetCurrentUserId(), groupId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost("{groupId:int}/invites")]
    public async Task<IActionResult> CreateInvitation(
        [FromRoute] int groupId,
        [FromBody] CreateInvitationRequest request,
        CancellationToken ct)
    {
        var command = new CreateInvitationCommand(
            GetCurrentUserId(),
            groupId,
            request.MaxUses!.Value,
            request.Role);

        await _sender.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "Ссылка создана"
        });
    }

    [HttpDelete("{groupId:int}/invites/{inviteId:int}")]
    public async Task<IActionResult> DeleteInvitation(
        [FromRoute] int groupId,
        [FromRoute] int inviteId,
        CancellationToken ct)
    {
        var command = new DeleteInvitationCommand(GetCurrentUserId(), groupId, inviteId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Ссылка удалена"
        });
    }

    [HttpPost("invites/resolve")]
    public async Task<IActionResult> ResolveInvitation(
        [FromBody] ResolveInvitationRequest request,
        CancellationToken ct)
    {
        GetCurrentUserId();

        var query = new ResolveInvitationQuery(request.Link);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost("invites/join")]
    public async Task<IActionResult> JoinGroup(
        [FromBody] JoinGroupRequest request,
        CancellationToken ct)
    {
        var command = new JoinGroupCommand(GetCurrentUserId(), request.Link);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Вы присоединились к группе"
        });
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirst("sub")?.Value;

        if (!int.TryParse(value, out var userId) || userId <= 0)
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");

        return userId;
    }
}
