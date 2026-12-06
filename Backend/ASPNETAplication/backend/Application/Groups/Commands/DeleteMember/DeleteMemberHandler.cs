using MediatR;

namespace Backend.Application.Groups.Commands.DeleteMember;

internal sealed class DeleteMemberHandler : IRequestHandler<DeleteMemberCommand>
{
    public Task Handle(DeleteMemberCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}