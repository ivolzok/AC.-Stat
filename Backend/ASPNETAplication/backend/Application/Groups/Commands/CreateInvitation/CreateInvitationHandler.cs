using MediatR;

namespace Backend.Application.Groups.Commands.CreateInvitation;

internal sealed class CreateInvitationHandler : IRequestHandler<CreateInvitationCommand>
{
    public Task Handle(CreateInvitationCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}