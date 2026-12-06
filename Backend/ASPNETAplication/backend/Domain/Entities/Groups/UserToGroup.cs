using Backend.Domain.Enums;

namespace Backend.Domain.Entities.Groups;

internal class UserToGroup
{
    public int UserId { get; private set; }
    public int GroupId { get; private set; }
    public Group Group { get; private set; } = null!;
    public GroupRoleType Role { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private UserToGroup() { }

    internal UserToGroup(int userId, int groupId, GroupRoleType role)
    {
        if (userId <= 0)
            throw new ArgumentException("UserId must be positive");

        if (groupId <= 0)
            throw new ArgumentException("GroupId must be positive");

        if (!Enum.IsDefined(role))
            throw new ArgumentException("Invalid group role");

        UserId = userId;
        GroupId = groupId;
        Role = role;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }
    
    internal UserToGroup(int userId, Group group, GroupRoleType role)
    {
        if (userId <= 0)
            throw new ArgumentException("UserId must be positive");

        if (group == null)
            throw new ArgumentException("Group cannot be null");

        if (!Enum.IsDefined(role))
            throw new ArgumentException("Invalid group role");

        UserId = userId;
        Group = group;
        GroupId = group.Id;
        Role = role;

        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    internal void ChangeRole(GroupRoleType role)
    {
        if (!Enum.IsDefined(typeof(GroupRoleType), role))
            throw new ArgumentException("Invalid group role");

        if (Role == GroupRoleType.Manager)
            throw new InvalidOperationException("Cannot change manager role");

        if (Role == role)
            return;

        Role = role;
        UpdatedAt = DateTime.UtcNow;
    }
}