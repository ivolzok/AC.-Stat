using MediatR;

namespace Backend.Application.Groups.Commands.UpdateGroup;

internal sealed class UpdateGroupHandler : IRequestHandler<UpdateGroupCommand>
{
    public Task Handle(UpdateGroupCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}