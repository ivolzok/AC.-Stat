using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

internal class UserLink
{
    public int Id { get; private set; }
    public int UserId { get; private set; }
    public PlatformType Platform { get; private set; }
    public string AccountLink { get; private set; }
    public int LastSubmissionId { get; private set; }
    
    private UserLink() { }

    internal UserLink(int userId, PlatformType platform, string accountLink)
    {
        if (userId < 0)
            throw new ArgumentException("User id must be positive");
        
        if (!Enum.IsDefined(typeof(PlatformType), platform))
            throw new ArgumentException("Invalid platform");
        
        if (string.IsNullOrEmpty(accountLink))
            throw new ArgumentException("Account link must be specified");
        
        UserId = userId;
        Platform = platform;
        AccountLink = accountLink;
    }

    internal void UpdateLastSolutionId(int lastSolutionId)
    {
        if (lastSolutionId < 0)
            throw new ArgumentException("Solution id must be positive");
        
        LastSubmissionId = lastSolutionId;
    }
}