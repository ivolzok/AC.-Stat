namespace Backend.Domain.Entities.Problems;

internal class MyProblem
{
    internal const int MinRate = 0;
    internal const int MaxRate = 1000;

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int ProblemId { get; private set; }
    public Problem Problem { get; private set; } = null!;
    public int Rate { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private MyProblem() { }

    internal MyProblem(int userId, Problem problem, int rate)
    {
        if (userId <= 0)
            throw new ArgumentException("UserId must be positive");

        if (problem == null)
            throw new ArgumentException("Problem cannot be null");

        UserId = userId;
        Problem = problem;
        ProblemId = problem.Id;
        CreatedAt = DateTime.UtcNow;
        UpdateRate(rate);
    }

    internal MyProblem(int userId, int problemId, int rate)
    {
        if (userId <= 0)
            throw new ArgumentException("UserId must be positive");

        if (problemId <= 0)
            throw new ArgumentException("ProblemId must be positive");

        UserId = userId;
        ProblemId = problemId;
        CreatedAt = DateTime.UtcNow;
        UpdateRate(rate);
    }

    internal void UpdateRate(int rate)
    {
        if (rate < MinRate || rate > MaxRate)
            throw new ArgumentException("Rate must be between 0 and 1000");

        Rate = rate;
        UpdatedAt = DateTime.UtcNow;
    }
}
