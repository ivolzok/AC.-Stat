using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetMyProblem;

internal sealed record GetMyProblemQuery(
    int UserId,
    int MyProblemId
    ) : IRequest<MyProblemDetailsDto>;
