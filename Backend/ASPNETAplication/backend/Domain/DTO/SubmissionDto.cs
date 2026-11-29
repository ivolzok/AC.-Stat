using Backend.Domain.Enums;

namespace Backend.Domain.Dto;

internal record SubmissionDto(
    int SubmissionId,
    DateTime SubmissionTime,
    int ProblemId,
    SolutionStatusType Status);
