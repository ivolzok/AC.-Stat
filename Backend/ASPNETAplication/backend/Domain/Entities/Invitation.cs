using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

internal class Invitation
{
    public int Id { get; private set; }
    public int GroupId { get; private set; }
    public string Token { get; private set; } = null!;
    public GroupRoleType Role { get; private set; }
    public int MaxUses { get; private set; }
    public int UsesCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Invitation() { }

    internal Invitation(
        int groupId,
        string token,
        GroupRoleType role,
        int maxUses)
    {
        if (groupId <= 0)
            throw new ArgumentException("GroupId must be positive");

        if (string.IsNullOrWhiteSpace(token))
            throw new ArgumentException("Token cannot be empty");

        if (!Enum.IsDefined(typeof(GroupRoleType), role))
            throw new ArgumentException("Invalid group role");

        if (maxUses <= 0)
            throw new ArgumentException("MaxUses must be positive");

        GroupId = groupId;
        Token = token;
        Role = role;
        MaxUses = maxUses;
        UsesCount = 0;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    internal bool IsActive()
        => UsesCount < MaxUses;

    internal void IncrementUses()
    {
        if (!IsActive())
            throw new InvalidOperationException(
                "Invitation usage limit has been reached");

        UsesCount++;
        UpdatedAt = DateTime.UtcNow;
    }
}