namespace Backend.Domain.Entities.Pools;

internal class MyProblemToPool
{
    public int MyProblemId { get; private set; }
    public int PoolId { get; private set; }
    public int Position { get; private set; }

    public Pool Pool { get; private set; } = null!;

    private MyProblemToPool() { }

    internal MyProblemToPool(int myProblemId, int poolId, int position)
    {
        if (myProblemId <= 0)
            throw new ArgumentException("MyProblemId must be positive");

        if (poolId <= 0)
            throw new ArgumentException("PoolId must be positive");

        MyProblemId = myProblemId;
        PoolId = poolId;

        UpdatePosition(position);
    }

    internal MyProblemToPool(int myProblemId, Pool pool, int position)
    {
        if (myProblemId <= 0)
            throw new ArgumentException("MyProblemId must be positive");

        if (pool == null)
            throw new ArgumentException("Pool cannot be null");

        MyProblemId = myProblemId;
        Pool = pool;
        PoolId = pool.Id;

        UpdatePosition(position);
    }

    internal void UpdatePosition(int position)
    {
        if (position < 0)
            throw new ArgumentException("Position cannot be negative");

        Position = position;
    }
}