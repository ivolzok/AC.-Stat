using MediatR;

namespace Backend.Application.Groups.Commands.UpdateMemberRole;

internal sealed class UpdateMemberRoleHandler : IRequestHandler<UpdateMemberRoleCommand>
{
    public Task Handle(UpdateMemberRoleCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}