using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.SyncUserSolutions;

internal record SyncUserSolutionsCommand(int UserId, PlatformType Platform) : IRequest;