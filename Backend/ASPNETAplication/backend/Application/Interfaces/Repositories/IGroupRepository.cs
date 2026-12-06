using Backend.Application.Groups.DTOs;
using Backend.Domain.Entities;

namespace Backend.Application.Interfaces.Repositories;

internal interface IGroupRepository
{
    Task<Group?> GetByIdAsync(
        int groupId,
        CancellationToken ct);

    Task<bool> ExistsAsync(
        int groupId,
        CancellationToken ct);

    void Add(
        Group group,
        CancellationToken ct);

    void Remove(Group group);
    
    Task<IReadOnlyList<GroupDto>> GetUserGroupsAsync(
        int userId,
        CancellationToken ct);
}