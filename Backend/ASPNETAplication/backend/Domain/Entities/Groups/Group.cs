namespace Backend.Domain.Entities.Groups;

internal class Group
{
    internal const int MaxNameLength = 100;
    internal const int MaxDescriptionLength = 1000;

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Group() { }

    internal Group(string name, string description)
    {
        CreatedAt = DateTime.UtcNow;
        UpdateDetails(name, description);
    }

    internal void UpdateDetails(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Group name cannot be empty");

        name = name.Trim();
        if (name.Length > MaxNameLength)
            throw new ArgumentException("Group name is too long");

        if (description == null)
            throw new ArgumentException("Group description cannot be null");

        description = description.Trim();
        if (description.Length > MaxDescriptionLength)
            throw new ArgumentException("Group description is too long");

        Name = name;
        Description = description;
        UpdatedAt = DateTime.UtcNow;
    }
}