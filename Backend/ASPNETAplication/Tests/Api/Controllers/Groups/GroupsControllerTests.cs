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
using Backend.Api.Controllers.Groups;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Moq;
using Tests.Application;
using System.Text.Json;
using Backend.Application.Groups.DTOs;
using Backend.Application.Problems.DTOs;
using NUnit.Framework;

namespace Tests.Api.Controllers.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GroupsControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private GroupsController CreateController(bool authenticated = true) => new(_sender.Object)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = authenticated ? new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim("sub", "7") },
                    "test")) : new ClaimsPrincipal()
            }
        }
    };

    [Test]
    public async Task GetGroupsDispatchesExpectedRequest()
    {
        var expected = new GetGroupsQuery(7);
        IReadOnlyList<GroupDto> response = new[] { new GroupDto(73, "sample", "sample", "sample", 73) };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetGroups(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetGroupsRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).GetGroups(Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task CreateGroupDispatchesExpectedRequest()
    {
        var request = BuildCreateGroupRequest();
        var expected = new CreateGroupCommand(7, "Group", "Desc");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().CreateGroup(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<ObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(201));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Группа создана"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void CreateGroupRejectsMissingUser()
    {
        var request = BuildCreateGroupRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).CreateGroup(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetGroupDispatchesExpectedRequest()
    {
        var expected = new GetGroupQuery(7, 11);
        var response = new GroupDto(73, "sample", "sample", "sample", 73);

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetGroup(11, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdateGroupDispatchesExpectedRequest()
    {
        var request = new UpdateGroupRequest
        {
            Name = " Group ",
            Description = " Desc "
        };
        var expected = new UpdateGroupCommand(7, 11, "Group", "Desc");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().UpdateGroup(11, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Данные изменены"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeleteGroupDispatchesExpectedRequest()
    {
        var expected = new DeleteGroupCommand(7, 11);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().DeleteGroup(11, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Группа удалена"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void DeleteGroupRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).DeleteGroup(11, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetMembersDispatchesExpectedRequest()
    {
        var expected = new GetMembersQuery(7, 11);
        IReadOnlyList<MemberDto> response = new[] { new MemberDto(73, "sample", "sample") };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetMembers(11, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeleteMemberDispatchesExpectedRequest()
    {
        var expected = new DeleteMemberCommand(7, 11, 44);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().DeleteMember(11, 44, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Участник удалён из группы"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdateMemberRoleDispatchesExpectedRequest()
    {
        var request = CreateUpdateMemberRoleRequest();
        var expected = new UpdateMemberRoleCommand(7, 11, 44, "Manager");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().UpdateMemberRole(11, 44, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Роль измененена"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void UpdateMemberRoleRejectsMissingUser()
    {
        var request = CreateUpdateMemberRoleRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).UpdateMemberRole(11, 44, request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetInvitationsDispatchesExpectedRequest()
    {
        var expected = new GetInvitationsQuery(7, 11);
        IReadOnlyList<InvitationDto> response = new[] { new InvitationDto(73, "sample", 73, "sample") };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetInvitations(11, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task CreateInvitationDispatchesExpectedRequest()
    {
        var request = new CreateInvitationRequest
        {
            MaxUses = 13,
            Role = "Student"
        };
        var expected = new CreateInvitationCommand(7, 11, 13, "Student");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().CreateInvitation(11, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<ObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(201));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Ссылка создана"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeleteInvitationDispatchesExpectedRequest()
    {
        var expected = new DeleteInvitationCommand(7, 11, 55);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().DeleteInvitation(11, 55, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Ссылка удалена"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task ResolveInvitationDispatchesExpectedRequest()
    {
        var request = CreateResolveInvitationRequest();
        var expected = new ResolveInvitationQuery("invitation");
        var response = new ResolveInvitationResponse(
            "sample",
            new InvitationGroupDto(73, "sample", "sample", 73));

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().ResolveInvitation(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void ResolveInvitationRejectsMissingUser()
    {
        var request = CreateResolveInvitationRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).ResolveInvitation(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task JoinGroupDispatchesExpectedRequest()
    {
        var request = CreateJoinGroupRequest();
        var expected = new JoinGroupCommand(7, "invitation");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().JoinGroup(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Вы присоединились к группе"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void JoinGroupRejectsMissingUser()
    {
        var request = CreateJoinGroupRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).JoinGroup(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetGroupResultsDispatchesExpectedRequest()
    {
        var expected = new GetGroupResultsQuery(7, 11);
        var response = CreateGroupResults();

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetGroupResults(11, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    private static CreateGroupRequest BuildCreateGroupRequest() => new()
    {
        Name = " Group ",
        Description = " Desc "
    };

    private static UpdateMemberRoleRequest CreateUpdateMemberRoleRequest() => new()
    {
        Role = "Manager"
    };

    private static ResolveInvitationRequest CreateResolveInvitationRequest() => new()
    {
        Link = " invitation "
    };

    private static JoinGroupRequest CreateJoinGroupRequest() => new()
    {
        Link = " invitation "
    };

    private static GroupResultsDto CreateGroupResults()
    {
        var response = new GroupResultsDto(
            new GroupResultsSummaryDto(73, 73, 73),
            new[]
            {
                new GroupResultsContestDto(
                    73,
                    "sample",
                    new[]
                    {
                        new GroupResultsContestProblemDto(
                            73,
                            "sample",
                            new ProblemSummaryDto(73, "sample", "sample"),
                            73)
                    })
            },
            new[]
            {
                new GroupResultsStudentDto(
                    73,
                    "sample",
                    new[] { new GroupResultsStudentResultDto(73, 73, "sample", 73, true) })
            });

        return response;
    }
}
