namespace Backend.Domain.Entities.Pools;

internal class Pool
{
    internal const int MaxNameLength = 100;
    internal const int MaxDescriptionLength = 1000;

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Pool() { }

    internal Pool(int userId, string name, string description)
    {
        if (userId <= 0)
            throw new ArgumentException("UserId must be positive");

        UserId = userId;
        CreatedAt = DateTime.UtcNow;

        UpdateDetails(name, description);
    }

    internal void UpdateDetails(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Pool name cannot be empty");

        name = name.Trim();
        if (name.Length > MaxNameLength)
            throw new ArgumentException("Pool name is too long");

        if (description == null)
            throw new ArgumentException("Pool description cannot be null");

        description = description.Trim();
        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException("Pool description is too long");

        Name = name;
        Description = description;
        UpdatedAt = DateTime.UtcNow;
    }
}