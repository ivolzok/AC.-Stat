using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Pools.DTOs;
using Backend.Domain.Entities.Contests;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Contests.Commands.CreateContest;

internal sealed class CreateContestHandler : IRequestHandler<CreateContestCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IContestRepository _contestRepository;
    private readonly IContestProblemRepository _contestProblemRepository;
    private readonly IPoolRepository _poolRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateContestHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IContestRepository contestRepository,
        IContestProblemRepository contestProblemRepository,
        IPoolRepository poolRepository,
        IUnitOfWork unitOfWork)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _contestRepository = contestRepository;
        _contestProblemRepository = contestProblemRepository;
        _poolRepository = poolRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CreateContestCommand request, CancellationToken ct)
    {
        await CheckManagerAsync(request.UserId, request.GroupId, ct);
        
        var name = request.Name?.Trim();
        var description = request.Description?.Trim();

        ContestCommandValidation.ValidateDetails(
            name, description, request.StartsAt, request.EndsAt);
        ContestCommandValidation.ValidateProblems(request.Problems);
        
        var exists = await _contestRepository.ExistsByNameAsync(request.GroupId, name, null, ct);
        if (exists)
            throw new RequestException(RequestError.Conflict, "Контест с таким названием уже существует");

        var pool = await _poolRepository.GetPoolDetailsAsync(request.UserId, request.PoolId, ct);
        if (pool is null)
            throw new RequestException(RequestError.NotFound, "Пулл не найден в ваших пуллах");

        var pointsById = request.Problems.ToDictionary(problem => problem.MyProblemId, problem => problem.Points);
        ValidatePoolProblems(pool, pointsById);

        var contest = new Contest(
            request.GroupId, name, description, request.StartsAt, request.EndsAt);

        _contestRepository.Add(contest, ct);
        AddContestProblems(contest, pool, pointsById, ct);

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task CheckManagerAsync(int userId, int groupId, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(groupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(userId, groupId, ct);
        if (member is null)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        if (member.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Только менеджер может создать контест");
    }

    private static void ValidatePoolProblems(
        PoolDetailsDto pool,
        IReadOnlyDictionary<int, int> pointsById)
    {
        if (pool.MyProblems.Count == 0)
            throw new RequestException(RequestError.Validation, 
                "Нельзя создать контест из пустого пулла", field: "pool.problems");

        if (pointsById.Count != pool.MyProblems.Count ||
            pool.MyProblems.Any(problem => !pointsById.ContainsKey(problem.Id)))
        {
            throw new RequestException(RequestError.Validation,
                "Список задач должен полностью соответствовать выбранному пуллу", field: "pool.problems");
        }
    }

    private void AddContestProblems(
        Contest contest,
        PoolDetailsDto pool,
        IReadOnlyDictionary<int, int> pointsById,
        CancellationToken ct)
    {
        for (var position = 0; position < pool.MyProblems.Count; position++)
        {
            var myProblem = pool.MyProblems[position];

            var contestProblem = new ContestProblem(
                contest,
                myProblem.Problem.Id,
                position,
                myProblem.Rate,
                pointsById[myProblem.Id],
                myProblem.Tags);

            _contestProblemRepository.Add(contestProblem, ct);
        }
    }
}
