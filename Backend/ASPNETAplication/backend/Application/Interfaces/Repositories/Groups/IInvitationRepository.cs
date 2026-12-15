using Backend.Domain.Entities.Groups;

namespace Backend.Application.Interfaces.Repositories.Groups;

internal interface IInvitationRepository
{
    // groupId нужен, тк это не позволит менеджеру одной группы
    // удалить приглашение другой группы, подставив чужой id приглашения
    Task<Invitation?> GetByIdAsync(
        int groupId,
        int invitationId,
        CancellationToken ct);

    Task<Invitation?> GetByTokenAsync(
        string token,
        CancellationToken ct);

    Task<IReadOnlyList<Invitation>> GetActiveByGroupIdAsync(
        int groupId,
        CancellationToken ct);

    void Add(
        Invitation invitation,
        CancellationToken ct);

    void Remove(Invitation invitation);
}