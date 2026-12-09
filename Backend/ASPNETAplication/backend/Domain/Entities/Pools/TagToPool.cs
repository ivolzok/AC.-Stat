namespace Backend.Domain.Entities.Pools;

internal class TagToPool
{
    public int TagId { get; private set; }
    public int PoolId { get; private set; }
    public Pool Pool { get; private set; } = null!;

    private TagToPool() { }

    internal TagToPool(int tagId, int poolId)
    {
        if (tagId <= 0)
            throw new ArgumentException("TagId must be positive");

        if (poolId <= 0)
            throw new ArgumentException("PoolId must be positive");

        TagId = tagId;
        PoolId = poolId;
    }

    internal TagToPool(int tagId, Pool pool)
    {
        if (tagId <= 0)
            throw new ArgumentException("TagId must be positive");

        if (pool == null)
            throw new ArgumentException("Pool cannot be null");

        TagId = tagId;
        Pool = pool;
        PoolId = pool.Id;
    }
}