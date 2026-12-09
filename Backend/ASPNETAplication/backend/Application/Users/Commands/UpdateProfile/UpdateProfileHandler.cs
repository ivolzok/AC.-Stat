using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using MediatR;

namespace Backend.Application.Users.Commands.UpdateProfile;

internal sealed class UpdateProfileHandler : IRequestHandler<UpdateProfileCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProfileHandler(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateProfileCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        var organization = request.Organization?.Trim();
        
        UserCommandValidation.ValidateProfile(name, organization);
        var status = UserCommandValidation.ParseStatus(request.Status);

        var user = await _userRepository.GetByIdAsync(request.CurrentUserId, ct);
        if (user is null)
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");

        user.ChangeName(name);
        user.ChangeOrganization(organization);
        user.ChangeStatus(status);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}