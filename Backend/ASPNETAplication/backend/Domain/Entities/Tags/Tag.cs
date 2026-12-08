namespace Backend.Domain.Entities.Tags;

internal class Tag
{
    internal const int MaxNameLength = 100;

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;

    private Tag() { }

    internal Tag(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tag name cannot be empty");

        name = name.Trim();
        if (name.Length > MaxNameLength)
            throw new ArgumentException("Tag name is too long");

        Name = name;
    }
}
