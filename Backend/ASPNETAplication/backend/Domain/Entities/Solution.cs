using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

internal class Solution
{
	public int Id { get; private set; }
	public int PlatformProblemId { get; private set; }
	public PlatformType Platform { get; private set; }
	public SolutionStatusType Status { get; private set; }
	public int Attempts { get; private set; }
	public DateTime? FirstSuccessDate { get; private set; }

	private Solution() { }

	internal Solution(
		PlatformType platform, 
		int platformProblemId, 
		SolutionStatusType status, 
		int attempts, 
		DateTime? firstSuccessDate = null)
	{
		if (platformProblemId <= 0) throw new ArgumentException("PlatformProblemId must be positive");
		if (attempts < 0) throw new ArgumentException("Attempts cannot be negative");
		if (!Enum.IsDefined(typeof(PlatformType), platform)) throw new ArgumentException("Invalid platform");
		if (!Enum.IsDefined(typeof(SolutionStatusType), status)) throw new ArgumentException("Invalid status");
		
		Platform = platform;
		PlatformProblemId = platformProblemId;
		Status = status;
		Attempts = attempts;
		FirstSuccessDate = firstSuccessDate?.ToUniversalTime();
	}
	
	internal void IncrementAttempts()
		=> Attempts++;

	internal void MarkAsSolved(DateTime successDate)
	{
		Status = SolutionStatusType.Success;
		FirstSuccessDate = successDate.ToUniversalTime();
	}

	internal void ChangeStatus(SolutionStatusType newStatus)
	{
		if (!Enum.IsDefined(typeof(SolutionStatusType), newStatus))
			throw new ArgumentException("Invalid status");
		
		Status = newStatus;
	}
}
