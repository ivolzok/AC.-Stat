using Backend.Application.Groups.DTOs;
using Backend.Domain.Entities.Groups;

namespace Backend.Application.Interfaces.Repositories.Groups;

internal interface IGroupMemberRepository
{
    Task<UserToGroup?> GetAsync(
        int userId,
        int groupId,
        CancellationToken ct);
    
    Task<bool> ExistsAsync(
        int userId,
        int groupId,
        CancellationToken ct);

    Task<IReadOnlyList<UserToGroup>> GetByUserIdAsync(
        int userId,
        CancellationToken ct);

    Task<IReadOnlyList<UserToGroup>> GetByGroupIdAsync(
        int groupId,
        CancellationToken ct);

    Task<int> CountByGroupIdAsync(
        int groupId,
        CancellationToken ct);

    void Add(
        UserToGroup member,
        CancellationToken ct);

    void Remove(UserToGroup member);
    
    Task<IReadOnlyList<MemberDto>> GetMembersAsync(
        int groupId,
        CancellationToken ct);
}