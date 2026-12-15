using Backend.Application.Problems.DTOs;
using Backend.Domain.Entities.Problems;

namespace Backend.Application.Interfaces.Repositories.Problems;

internal interface IMyProblemRepository
{
    Task<MyProblem?> GetByIdAsync(
        int userId,
        int myProblemId,
        CancellationToken ct);

    Task<bool> ExistsAsync(
        int userId,
        int problemId,
        CancellationToken ct);

    void Add(
        MyProblem myProblem,
        CancellationToken ct);

    void Remove(MyProblem myProblem);

    void MarkUpdated(MyProblem myProblem);

    Task<IReadOnlyList<MyProblemDto>> GetMyProblemsAsync(
        int userId,
        CancellationToken ct);

    Task<MyProblemDetailsDto?> GetMyProblemDetailsAsync(
        int userId,
        int myProblemId,
        CancellationToken ct);
    
    Task<bool> AllMyProblemsExistAsync(
        int userId,
        IReadOnlyCollection<int> myProblemIds,
        CancellationToken ct);
}