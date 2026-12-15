using Backend.Api.DTOs.Groups;
using Backend.Api.Extensions;
using Backend.Application.Groups.Commands.CreateGroup;
using Backend.Application.Groups.Commands.CreateInvitation;
using Backend.Application.Groups.Commands.DeleteGroup;
using Backend.Application.Groups.Commands.DeleteInvitation;
using Backend.Application.Groups.Commands.DeleteMember;
using Backend.Application.Groups.Commands.JoinGroup;
using Backend.Application.Groups.Commands.UpdateGroup;
using Backend.Application.Groups.Commands.UpdateMemberRole;
using Backend.Application.Groups.Queries.GetGroup;
using Backend.Application.Groups.Queries.GetGroupResults;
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
        var query = new GetGroupsQuery(User.GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup(
        [FromBody] CreateGroupRequest request,
        CancellationToken ct)
    {
        var command = new CreateGroupCommand(
            User.GetCurrentUserId(), 
            request.Name.Trim(), 
            request.Description.Trim());

        await _sender.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "Группа создана"
        });
    }

    [HttpGet("{groupId:int}")]
    public async Task<IActionResult> GetGroup([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetGroupQuery(User.GetCurrentUserId(), groupId);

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
            User.GetCurrentUserId(),
            groupId,
            request.Name.Trim(),
            request.Description.Trim());

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Данные изменены"
        });
    }

    [HttpDelete("{groupId:int}")]
    public async Task<IActionResult> DeleteGroup([FromRoute] int groupId, CancellationToken ct)
    {
        var command = new DeleteGroupCommand(User.GetCurrentUserId(), groupId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Группа удалена"
        });
    }

    [HttpGet("{groupId:int}/members")]
    public async Task<IActionResult> GetMembers([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetMembersQuery(User.GetCurrentUserId(), groupId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpDelete("{groupId:int}/members/{userId:int}")]
    public async Task<IActionResult> DeleteMember(
        [FromRoute] int groupId,
        [FromRoute] int userId,
        CancellationToken ct)
    {
        var command = new DeleteMemberCommand(User.GetCurrentUserId(), groupId, userId);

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
        var command = new UpdateMemberRoleCommand(User.GetCurrentUserId(), groupId, userId, request.Role);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Роль измененена"
        });
    }

    [HttpGet("{groupId:int}/invites")]
    public async Task<IActionResult> GetInvitations([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetInvitationsQuery(User.GetCurrentUserId(), groupId);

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
            User.GetCurrentUserId(),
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
        var command = new DeleteInvitationCommand(User.GetCurrentUserId(), groupId, inviteId);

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
        User.GetCurrentUserId();

        var query = new ResolveInvitationQuery(request.Link.Trim());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost("invites/join")]
    public async Task<IActionResult> JoinGroup(
        [FromBody] JoinGroupRequest request,
        CancellationToken ct)
    {
        var command = new JoinGroupCommand(User.GetCurrentUserId(), request.Link.Trim());

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Вы присоединились к группе"
        });
    }
    
    [HttpGet("{groupId:int}/results")]
    public async Task<IActionResult> GetGroupResults(
        [FromRoute] int groupId,
        CancellationToken ct)
    {
        var query = new GetGroupResultsQuery(User.GetCurrentUserId(), groupId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }
}
