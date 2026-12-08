namespace Backend.Domain.Entities.Contests;

internal class Contest
{
    internal const int MaxNameLength = 100;
    internal const int MaxDescriptionLength = 1000;

    public int Id { get; private set; }
    public int GroupId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Contest() { }

    internal Contest(
        int groupId,
        string name,
        string description,
        DateTime startsAt,
        DateTime endsAt)
    {
        if (groupId <= 0)
            throw new ArgumentException("GroupId must be positive");

        GroupId = groupId;
        CreatedAt = DateTime.UtcNow;
        UpdateDetails(name, description, startsAt, endsAt);
    }

    internal void UpdateDetails(
        string name,
        string description,
        DateTime startsAt,
        DateTime endsAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Contest name cannot be empty");

        name = name.Trim();
        if (name.Length > MaxNameLength)
            throw new ArgumentException("Contest name is too long");

        if (description == null)
            throw new ArgumentException("Contest description cannot be null");

        description = description.Trim();
        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException("Contest description is too long");

        if (startsAt.Kind != DateTimeKind.Utc || endsAt.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Contest dates must be in UTC");

        if (endsAt <= startsAt)
            throw new ArgumentException("End date must be later than start date");

        Name = name;
        Description = description;
        StartsAt = startsAt;
        EndsAt = endsAt;
        UpdatedAt = DateTime.UtcNow;
    }
}
