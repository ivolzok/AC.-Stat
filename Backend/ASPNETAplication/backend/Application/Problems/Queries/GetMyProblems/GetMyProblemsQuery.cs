using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetMyProblems;

internal sealed record GetMyProblemsQuery(
    int UserId
    ) : IRequest<IReadOnlyList<MyProblemDto>>;
