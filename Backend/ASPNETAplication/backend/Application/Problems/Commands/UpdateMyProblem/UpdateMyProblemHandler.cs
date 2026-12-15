using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Problems;
using MediatR;

namespace Backend.Application.Problems.Commands.UpdateMyProblem;

internal sealed class UpdateMyProblemHandler : IRequestHandler<UpdateMyProblemCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IMyProblemRepository _myProblemRepository;
    private readonly ITagRepository _tagRepository;
    private readonly ITagToMyProblemRepository _tagToMyProblemRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMyProblemHandler(
        IUserRepository userRepository,
        IMyProblemRepository myProblemRepository,
        ITagRepository tagRepository,
        ITagToMyProblemRepository tagToMyProblemRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _myProblemRepository = myProblemRepository;
        _tagRepository = tagRepository;
        _tagToMyProblemRepository = tagToMyProblemRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateMyProblemCommand request, CancellationToken ct)
    {
        await CheckTeacherAsync(request.UserId, ct);

        ProblemCommandValidation.ValidateRate(request.Rate);
        ProblemCommandValidation.ValidateTags(request.TagsId, requireAtLeastOne: false);

        var myProblem = await _myProblemRepository.GetByIdAsync(request.UserId, request.MyProblemId, ct);
        if (myProblem is null)
            throw new RequestException(RequestError.NotFound, "Задача не найдена в вашем архиве");

        await CheckTagsAsync(request.TagsId, ct);
        
        myProblem.UpdateRate(request.Rate);

        await UpdateTags(request.TagsId, myProblem, ct);

        _myProblemRepository.MarkUpdated(myProblem);

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task UpdateTags(
        IReadOnlyList<int> tagsId, 
        MyProblem myProblem, 
        CancellationToken ct)
    {
        var currentTags = await _tagToMyProblemRepository.GetByMyProblemIdAsync(myProblem.Id, ct);
        var currentTagIds = currentTags.Select(tag => tag.TagId).ToHashSet();
        var newTagIds = tagsId.ToHashSet();

        foreach (var tag in currentTags)
        {
            if (!newTagIds.Contains(tag.TagId))
                _tagToMyProblemRepository.Remove(tag);
        }

        foreach (var tagId in newTagIds)
        {
            if (!currentTagIds.Contains(tagId))
                _tagToMyProblemRepository.Add(new TagToMyProblem(tagId, myProblem.Id), ct);
        }
    }
    
    private async Task CheckTagsAsync(IReadOnlyList<int> tagsId, CancellationToken ct)
    {
        var allTagsExist = await _tagRepository.AllTagsExistAsync(tagsId, ct);
        if (!allTagsExist)
            throw new RequestException(RequestError.Validation, "Тег не найден", field: "tagsId");
    }
    
    private async Task CheckTeacherAsync(int userId, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(userId, ct);
        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");
    }
}