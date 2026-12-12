using Backend.Domain.Enums;

namespace Backend.Domain.Entities.Problems;

internal class Problem
{
    internal const int MaxNameLength = 500;
    internal const int MaxLinkLength = 2048;
    internal const int MinRate = 0;
    internal const int MaxRate = 1000;

    public int Id { get; private set; }
    public int PlatformProblemId { get; private set; }
    public PlatformType Platform { get; private set; }
    public string Name { get; private set; } = null!;
    public string Link { get; private set; } = null!;
    public string Statement { get; private set; } = null!;
    public int Rate { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Problem() { }

    internal Problem(
        int platformProblemId,
        PlatformType platform,
        string name,
        string link,
        string statement,
        int rate)
    {
        name = name?.Trim();
        link = link?.Trim();
        Validate(platformProblemId, platform, name, link, statement, rate);

        PlatformProblemId = platformProblemId;
        Platform = platform;
        Name = name;
        Link = link;
        Statement = statement;
        Rate = rate;
        CreatedAt = DateTime.UtcNow;
    }

    private void Validate(int platformProblemId,
        PlatformType platform,
        string name,
        string link,
        string statement,
        int rate)
    {
        if (platformProblemId <= 0)
            throw new ArgumentException("PlatformProblemId must be positive");

        if (!Enum.IsDefined(platform))
            throw new ArgumentException("Invalid platform");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Problem name cannot be empty");

        if (name.Length > MaxNameLength)
            throw new ArgumentException("Problem name is too long");

        if (string.IsNullOrWhiteSpace(link))
            throw new ArgumentException("Problem link cannot be empty");

        if (link.Length > MaxLinkLength)
            throw new ArgumentException("Problem link is too long");

        if (string.IsNullOrWhiteSpace(statement))
            throw new ArgumentException("Problem statement cannot be empty");

        if (rate < MinRate || rate > MaxRate)
            throw new ArgumentException("Rate must be between 0 and 1000");
    }
}
