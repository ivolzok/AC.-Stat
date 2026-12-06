using MediatR;

namespace Backend.Application.Groups.Commands.DeleteInvitation;

internal sealed class DeleteInvitationHandler : IRequestHandler<DeleteInvitationCommand>
{
    public Task Handle(DeleteInvitationCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}