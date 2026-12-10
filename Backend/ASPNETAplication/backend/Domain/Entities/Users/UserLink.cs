using Backend.Domain.Enums;

namespace Backend.Domain.Entities.Users;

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
        if (userId <= 0)
            throw new ArgumentException("User id must be positive");
        
        if (!Enum.IsDefined(platform))
            throw new ArgumentException("Invalid platform");
        
        if (string.IsNullOrWhiteSpace(accountLink))
            throw new ArgumentException("Account link must be specified");
        
        UserId = userId;
        Platform = platform;
        AccountLink = accountLink.Trim();
    }

    internal void ChangeAccountLink(string newAccountLink)
    {
        if (string.IsNullOrWhiteSpace(newAccountLink))
            throw new ArgumentException("Account link must be specified");
        
        newAccountLink= newAccountLink.Trim();
        if (AccountLink == newAccountLink)
            return;

        AccountLink = newAccountLink;
        LastSubmissionId = 0;
    }
    
    internal void UpdateLastSubmissionId(int lastSolutionId)
    {
        if (lastSolutionId < 0)
            throw new ArgumentException("Solution id must be positive");
        
        LastSubmissionId = lastSolutionId;
    }
}