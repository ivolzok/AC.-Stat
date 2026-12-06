using MediatR;

namespace Backend.Application.Groups.Commands.JoinGroup;

internal sealed class JoinGroupHandler : IRequestHandler<JoinGroupCommand>
{
    public Task Handle(JoinGroupCommand request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}