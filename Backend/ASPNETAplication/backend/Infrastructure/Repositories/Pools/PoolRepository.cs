using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Domain.Entities.Pools;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Pools.DTOs;
using Backend.Application.Problems.DTOs;

namespace Backend.Infrastructure.Repositories.Pools;

internal sealed class PoolRepository : IPoolRepository
{
    private readonly AppDbContext _context;

    public PoolRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Pool?> GetByIdAsync(int userId, int poolId, CancellationToken ct)
        => _context.Pools.AsTracking().SingleOrDefaultAsync(x => x.UserId == userId && x.Id == poolId, ct);

    public Task<bool> ExistsByNameAsync(int userId, string name, int? excludedPoolId, CancellationToken ct)
    {
        var query = _context.Pools.Where(x => x.UserId == userId && x.Name == name);
        if (excludedPoolId is int id)
            query = query.Where(x => x.Id != id);
        return query.AnyAsync(ct);
    }

    public void Add(Pool pool, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Pools.Add(pool);
    }

    public void Remove(Pool pool)
        => _context.Pools.Remove(pool);

    public void MarkUpdated(Pool pool)
        => _context.Entry(pool).Property(x => x.UpdatedAt).IsModified = true;

    public async Task<IReadOnlyList<PoolDto>> GetUserPoolsAsync(int userId, CancellationToken ct)
    {
        var rows = await _context.Pools.AsNoTracking().Where(x => x.UserId == userId)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Name, x.Description,
                Tags = (from relation in _context.TagToPools
                        join tag in _context.Tags on relation.TagId equals tag.Id
                        where relation.PoolId == x.Id
                        orderby tag.Id
                        select tag.Name).ToList(),
                TasksCount = _context.MyProblemToPools.Count(p => p.PoolId == x.Id)
            }).ToListAsync(ct);

        return rows.Select(x => new PoolDto(x.Id, x.Name, x.Description, x.Tags, x.TasksCount)).ToList();
    }

    public async Task<PoolDetailsDto?> GetPoolDetailsAsync(int userId, int poolId, CancellationToken ct)
    {
        var pool = await _context.Pools.AsNoTracking().Where(x => x.UserId == userId && x.Id == poolId)
            .AsSingleQuery()
            .Select(x => new
            {
                x.Id, x.Name, x.Description,
                Tags = (from relation in _context.TagToPools
                        join tag in _context.Tags on relation.TagId equals tag.Id
                        where relation.PoolId == x.Id
                        orderby tag.Id
                        select tag.Name).ToList(),
                MyProblems = (from relation in _context.MyProblemToPools
                              join myProblem in _context.MyProblems on relation.MyProblemId equals myProblem.Id
                              where relation.PoolId == x.Id && myProblem.UserId == userId
                              orderby relation.Position, myProblem.Id
                              select new
                              {
                                  myProblem.Id, myProblem.Rate, ProblemId = myProblem.Problem.Id,
                                  myProblem.Problem.Name, myProblem.Problem.Platform,
                                  Tags = (from tagRelation in _context.TagToMyProblems
                                          join tag in _context.Tags on tagRelation.TagId equals tag.Id
                                          where tagRelation.MyProblemId == myProblem.Id
                                          orderby tag.Id
                                          select tag.Name).ToList()
                              }).ToList()
            }).SingleOrDefaultAsync(ct);

        if (pool is null) return null;

        var problems = pool.MyProblems.Select(x => new MyProblemDto(x.Id,
            new ProblemSummaryDto(x.ProblemId, x.Name, x.Platform.ToString().ToLowerInvariant()),
            x.Rate, x.Tags)).ToList();

        return new PoolDetailsDto(pool.Id, pool.Name, pool.Description, pool.Tags, problems);
    }
}