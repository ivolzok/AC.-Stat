using MediatR;

namespace Backend.Application.Groups.Commands.DeleteGroup;

internal sealed class DeleteGroupHandler : IRequestHandler<DeleteGroupCommand>
{
    public Task Handle(DeleteGroupCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}