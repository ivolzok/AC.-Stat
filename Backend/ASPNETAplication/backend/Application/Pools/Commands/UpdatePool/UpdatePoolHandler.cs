using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Pools;
using MediatR;

namespace Backend.Application.Pools.Commands.UpdatePool;

internal sealed class UpdatePoolHandler : IRequestHandler<UpdatePoolCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPoolRepository _poolRepository;
    private readonly IMyProblemRepository _myProblemRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IMyProblemToPoolRepository _myProblemToPoolRepository;
    private readonly ITagToPoolRepository _tagToPoolRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdatePoolHandler(
        IUserRepository userRepository,
        IPoolRepository poolRepository,
        IMyProblemRepository myProblemRepository,
        ITagRepository tagRepository,
        IMyProblemToPoolRepository myProblemToPoolRepository,
        ITagToPoolRepository tagToPoolRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _poolRepository = poolRepository;
        _myProblemRepository = myProblemRepository;
        _tagRepository = tagRepository;
        _myProblemToPoolRepository = myProblemToPoolRepository;
        _tagToPoolRepository = tagToPoolRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdatePoolCommand request, CancellationToken ct)
    {
        await CheckTeacherAsync(request.UserId, ct);
        
        var name = request.Name?.Trim();
        var description = request.Description?.Trim();
        PoolCommandValidation.ValidateDetails(name, description);
        PoolCommandValidation.ValidateTags(request.TagsId);
        PoolCommandValidation.ValidateMyProblems(request.MyProblemsId);

        var pool = await _poolRepository.GetByIdAsync(request.UserId, request.PoolId, ct);
        if (pool is null)
            throw new RequestException(RequestError.NotFound, "Пулл не найден в ваших пуллах");
        
        var exists = await _poolRepository.ExistsByNameAsync(request.UserId, name, pool.Id, ct);
        if (exists)
            throw new RequestException(RequestError.Conflict, "Пул с таким названием уже существует");

        await CheckReferencesAsync(request.UserId, request.TagsId, request.MyProblemsId, ct);

        pool.UpdateDetails(name, description);

        await UpdateTagsAsync(pool.Id, request.TagsId, ct);
        await UpdateMyProblemsAsync(pool.Id, request.MyProblemsId, ct);

        _poolRepository.MarkUpdated(pool);

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task UpdateTagsAsync(int poolId, IReadOnlyList<int> tagsId, CancellationToken ct)
    {
        var currentTags = await _tagToPoolRepository.GetByPoolIdAsync(poolId, ct);
        var currentTagIds = currentTags.Select(tag => tag.TagId).ToHashSet();
        var newTagIds = tagsId.ToHashSet();

        foreach (var tag in currentTags)
        {
            if (!newTagIds.Contains(tag.TagId))
                _tagToPoolRepository.Remove(tag);
        }

        foreach (var tagId in newTagIds)
        {
            if (!currentTagIds.Contains(tagId))
                _tagToPoolRepository.Add(new TagToPool(tagId, poolId), ct);
        }
    }

    private async Task UpdateMyProblemsAsync(int poolId, IReadOnlyList<int> myProblemsId, CancellationToken ct)
    {
        var currentMyProblems = await _myProblemToPoolRepository.GetByPoolIdAsync(poolId, ct);
        var currentById = currentMyProblems.ToDictionary(relation => relation.MyProblemId);
        var newMyProblemIds = myProblemsId.ToHashSet();

        foreach (var relation in currentMyProblems)
        {
            if (!newMyProblemIds.Contains(relation.MyProblemId))
                _myProblemToPoolRepository.Remove(relation);
        }

        for (var position = 0; position < myProblemsId.Count; position++)
        {
            var myProblemId = myProblemsId[position];

            if (currentById.TryGetValue(myProblemId, out var relation))
            {
                if (relation.Position != position)
                    relation.UpdatePosition(position);
            }
            else
            {
                _myProblemToPoolRepository.Add(new MyProblemToPool(myProblemId, poolId, position), ct);
            }
        }
    }

    private async Task CheckTeacherAsync(int userId, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(userId, ct);
        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к пуллам");
    }

    private async Task CheckReferencesAsync(
        int userId,
        IReadOnlyList<int> tagsId,
        IReadOnlyList<int> myProblemsId,
        CancellationToken ct)
    {
        var allTagsExist = await _tagRepository.AllTagsExistAsync(tagsId, ct);
        if (!allTagsExist)
            throw new RequestException(RequestError.Validation, "Тег не найден", field: "tagsId");

        var allMyProblemsExist = await _myProblemRepository.AllMyProblemsExistAsync(userId, myProblemsId, ct);
        if (!allMyProblemsExist)
            throw new RequestException(RequestError.NotFound, "Задача не найдена в вашем архиве");
    }
}