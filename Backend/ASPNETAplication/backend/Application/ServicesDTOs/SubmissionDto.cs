using Backend.Domain.Enums;

namespace Backend.Application.ServicesDTOs;

internal record SubmissionDto(
    int SubmissionId,
    DateTime SubmissionTime,
    int ProblemId,
    SolutionStatusType Status);
