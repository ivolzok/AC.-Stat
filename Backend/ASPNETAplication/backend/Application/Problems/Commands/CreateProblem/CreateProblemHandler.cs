using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Parsers;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Application.Services;
using Backend.Application.ServicesDTOs;
using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Problems.Commands.CreateProblem;

internal sealed class CreateProblemHandler : IRequestHandler<CreateProblemCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IProblemRepository _problemRepository;
    private readonly IMyProblemRepository _myProblemRepository;
    private readonly ITagRepository _tagRepository;
    private readonly ITagToProblemRepository _tagToProblemRepository;
    private readonly ITagToMyProblemRepository _tagToMyProblemRepository;
    private readonly IProblemLinkService _problemLinkService;
    private readonly IProblemRateService _problemRateService;
    private readonly IProblemStatementParserFactory _parserFactory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateProblemHandler> _logger;

    public CreateProblemHandler(
        IUserRepository userRepository,
        IProblemRepository problemRepository,
        IMyProblemRepository myProblemRepository,
        ITagRepository tagRepository,
        ITagToProblemRepository tagToProblemRepository,
        ITagToMyProblemRepository tagToMyProblemRepository,
        IProblemLinkService problemLinkService,
        IProblemRateService problemRateService,
        IProblemStatementParserFactory parserFactory,
        IUnitOfWork unitOfWork,
        ILogger<CreateProblemHandler> logger)
    {
        _userRepository = userRepository;
        _problemRepository = problemRepository;
        _myProblemRepository = myProblemRepository;
        _tagRepository = tagRepository;
        _tagToProblemRepository = tagToProblemRepository;
        _tagToMyProblemRepository = tagToMyProblemRepository;
        _problemLinkService = problemLinkService;
        _problemRateService = problemRateService;
        _parserFactory = parserFactory;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Handle(CreateProblemCommand request, CancellationToken ct)
    {
        await CheckTeacherAsync(request.UserId, ct);
        
        var link =  request.Link?.Trim();
        Validate(link, request.Rate, request.TagsId);
        
        if (link is null || !_problemLinkService.TryParse(link, out var platform, out var platformProblemId))
            throw new RequestException(RequestError.Validation, "Некорректная ссылка", field: "link");

        await CheckTagsAsync(request.TagsId, ct);

        var problem = await _problemRepository.GetByPlatformIdAsync(platform, platformProblemId, ct);
        if (problem is null)
        {
            problem = await CreateProblemAsync(request, link, platform, platformProblemId, ct);
        }
        else
        {
            var exists = await _myProblemRepository.ExistsAsync(request.UserId, problem.Id, ct);
            if (exists)
                throw new RequestException(RequestError.Conflict, "Вы уже добавили эту задачу в свой архив");
        }

        CreateMyProblem(request, problem, ct);

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private void CreateMyProblem(CreateProblemCommand request, Problem problem, CancellationToken ct)
    {
        var myProblem = new MyProblem(request.UserId, problem, request.Rate);

        _myProblemRepository.Add(myProblem, ct);

        foreach (var tagId in request.TagsId)
            _tagToMyProblemRepository.Add(new TagToMyProblem(tagId, myProblem), ct);
    }

    private async Task<Problem> CreateProblemAsync(
        CreateProblemCommand request,
        string link,
        PlatformType platform, 
        int platformProblemId,
        CancellationToken ct)
    {
        var parsedProblem = await ParseProblemAsync(link, platform, platformProblemId, ct);

        var rate = _problemRateService.CalculateRate(platform, parsedProblem.Difficulty);
        var statement = ProblemStatementSerializer.Serialize(parsedProblem.Statement);

        var problem = new Problem(platformProblemId, platform, parsedProblem.Name,
                                  parsedProblem.Url, statement, rate);

        _problemRepository.Add(problem, ct);

        foreach (var tagId in request.TagsId)
            _tagToProblemRepository.Add(new TagToProblem(tagId, problem), ct);
        
        return problem;
    }

    private async Task<ProblemDto> ParseProblemAsync(
        string link,
        PlatformType platform,
        int platformProblemId,
        CancellationToken ct)
    {
        var parser = _parserFactory.GetParser(platform);
        ProblemDto parsedProblem;
        try
        {
            parsedProblem = await parser.Parse(link, ct);
        }
        catch (HttpRequestException ex)
        {
            ct.ThrowIfCancellationRequested();
            _logger.LogWarning(
                "Problem HTTP request failed. Platform: {Platform}; ProblemId: {ProblemId}; StatusCode: {StatusCode}; Error: {Error}; Cause: {CauseType}",
                platform, platformProblemId, (int?)ex.StatusCode, ex.HttpRequestError,
                ex.GetBaseException().GetType().FullName);
            throw ProblemLoadFailed();
        }
        catch (IOException ex)
        {
            ct.ThrowIfCancellationRequested();
            _logger.LogWarning("Problem download I/O failed. Platform: {Platform}; ProblemId: {ProblemId}; Cause: {CauseType}",
                platform, platformProblemId, ex.GetBaseException().GetType().FullName);
            throw ProblemLoadFailed();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Problem request timed out or was canceled by the HTTP client. Platform: {Platform}; ProblemId: {ProblemId}",
                platform, platformProblemId);
            throw ProblemLoadFailed();
        }

        ct.ThrowIfCancellationRequested();

        if (ProblemInvalid(parsedProblem, platformProblemId, link))
        {
            _logger.LogWarning("Parsed problem failed validation. Platform: {Platform}; ProblemId: {ProblemId}",
                platform, platformProblemId);
            throw ProblemLoadFailed();
        }

        return parsedProblem;
    }

    private static bool ProblemInvalid(ProblemDto parsedProblem, int platformProblemId, string link)
        => parsedProblem is null ||
           parsedProblem.Id != platformProblemId ||
           string.IsNullOrWhiteSpace(parsedProblem.Name) ||
           parsedProblem.Name.Length > Problem.MaxNameLength ||
           string.IsNullOrWhiteSpace(parsedProblem.Url) ||
           parsedProblem.Url.Length > Problem.MaxLinkLength ||
           !string.Equals(parsedProblem.Url, link, StringComparison.Ordinal) ||
           !IsValidStatement(parsedProblem.Statement);


    private static bool IsValidStatement(ProblemStatement? statement)
    {
        return statement is not null &&
            !string.IsNullOrWhiteSpace(statement.Statement) &&
            statement.TimeLimit is not null &&
            statement.MemoryLimit is not null &&
            statement.Input is not null &&
            statement.Output is not null &&
            statement.ExampleExplanation is not null &&
            statement.Notes is not null &&
            statement.Examples is not null &&
            statement.Examples.All(example => example is not null &&
                example.Input is not null && example.Output is not null);
    }

    private static RequestException ProblemLoadFailed() => new(
        RequestError.ServiceUnavailable,
        "Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже",
        title: "Не удалось загрузить задачу");

    private async Task CheckTagsAsync(IReadOnlyList<int> tagsId, CancellationToken ct)
    {
        var allTagsExist = await _tagRepository.AllTagsExistAsync(tagsId, ct);
        if (!allTagsExist)
            throw new RequestException(RequestError.Validation, "Тег не найден", field: "tagsId");
    }

    private static void Validate(string link, int rate, IReadOnlyList<int> tagsId)
    {
        ProblemCommandValidation.ValidateLink(link);
        ProblemCommandValidation.ValidateRate(rate);
        ProblemCommandValidation.ValidateTags(tagsId, requireAtLeastOne: true);
    }
    
    private async Task CheckTeacherAsync(int userId, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(userId, ct);
        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");
    }
}