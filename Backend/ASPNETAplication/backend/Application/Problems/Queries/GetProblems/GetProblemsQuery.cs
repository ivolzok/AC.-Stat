using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetProblems;

internal sealed record GetProblemsQuery(
    int UserId
    ) : IRequest<IReadOnlyList<SystemProblemDto>>;
