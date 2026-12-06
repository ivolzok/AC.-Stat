using MediatR;

namespace Backend.Application.Groups.Commands.CreateGroup;

internal sealed class CreateGroupHandler : IRequestHandler<CreateGroupCommand>
{
    public Task Handle(CreateGroupCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}