using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Pools;
using MediatR;

namespace Backend.Application.Pools.Commands.CreatePool;

internal sealed class CreatePoolHandler : IRequestHandler<CreatePoolCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPoolRepository _poolRepository;
    private readonly IMyProblemRepository _myProblemRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IMyProblemToPoolRepository _myProblemToPoolRepository;
    private readonly ITagToPoolRepository _tagToPoolRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreatePoolHandler(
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

    public async Task Handle(CreatePoolCommand request, CancellationToken ct)
    {
        await CheckTeacherAsync(request.UserId, ct);
        
        var name = request.Name?.Trim();
        var description = request.Description?.Trim();
        PoolCommandValidation.ValidateDetails(name, description);
        PoolCommandValidation.ValidateTags(request.TagsId);
        PoolCommandValidation.ValidateMyProblems(request.MyProblemsId);
        
        var exists = await _poolRepository.ExistsByNameAsync(request.UserId, name, null, ct);
        if (exists)
            throw new RequestException(RequestError.Conflict, "Пул с таким названием уже существует");

        await CheckReferencesAsync(request.UserId, request.TagsId, request.MyProblemsId, ct);

        var pool = new Pool(request.UserId, name, description);
        _poolRepository.Add(pool, ct);

        foreach (var tagId in request.TagsId)
            _tagToPoolRepository.Add(new TagToPool(tagId, pool), ct);

        for (var position = 0; position < request.MyProblemsId.Count; position++)
        {
            var myProblemId = request.MyProblemsId[position];
            _myProblemToPoolRepository.Add(new MyProblemToPool(myProblemId, pool, position), ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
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
