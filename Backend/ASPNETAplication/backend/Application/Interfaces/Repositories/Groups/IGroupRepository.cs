using Backend.Application.Groups.DTOs;
using Backend.Domain.Entities.Groups;

namespace Backend.Application.Interfaces.Repositories.Groups;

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
    
    Task<GroupResultsDto> GetGroupResultsAsync(
        int groupId,
        DateTime nowUtc,
        CancellationToken ct);
}