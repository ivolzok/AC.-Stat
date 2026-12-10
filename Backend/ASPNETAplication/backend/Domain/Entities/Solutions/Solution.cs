using Backend.Domain.Enums;

namespace Backend.Domain.Entities.Solutions;

internal class Solution
{
    public int Id { get; private set; }
    public int UserId { get; private set; }
    public PlatformType Platform { get; private set; }
    public int PlatformProblemId { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? FirstSuccessDate { get; private set; }
    public SolutionStatusType Status { get; private set; }

    private Solution() { }

    internal Solution(
        int userId,
        PlatformType platform,
        int platformProblemId,
        SolutionStatusType status,
        DateTime submissionTime)
    {
        if (userId <= 0)
            throw new ArgumentException("UserId must be positive");

        if (!Enum.IsDefined(platform))
            throw new ArgumentException("Invalid platform");

        if (platformProblemId <= 0)
            throw new ArgumentException("PlatformProblemId must be positive");

        ValidateSubmission(status, submissionTime);

        UserId = userId;
        Platform = platform;
        PlatformProblemId = platformProblemId;
        Attempts = 1;
        Status = status;
        FirstSuccessDate = status == SolutionStatusType.Success
            ? submissionTime
            : null;
    }

    internal void ApplySubmission(SolutionStatusType status, DateTime submissionTime)
    {
        if (Status == SolutionStatusType.Success)
            return;

        ValidateSubmission(status, submissionTime);

        Attempts = checked(Attempts + 1);

        if (status == SolutionStatusType.Success)
        {
            Status = SolutionStatusType.Success;
            FirstSuccessDate = submissionTime;
        }
    }

    private static void ValidateSubmission(SolutionStatusType status, DateTime submissionTime)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Invalid status");

        if (submissionTime.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Submission time must be in UTC");
    }
}
