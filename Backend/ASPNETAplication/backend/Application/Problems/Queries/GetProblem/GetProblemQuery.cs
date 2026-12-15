using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetProblem;

internal sealed record GetProblemQuery(
    int UserId,
    int ProblemId
    ) : IRequest<SystemProblemDetailsDto>;
