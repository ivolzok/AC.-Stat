using Backend.Domain.Entities.Problems;

namespace Backend.Domain.Entities.Contests;

internal class ContestProblem
{
    internal const int MinRate = MyProblem.MinRate;
    internal const int MaxRate = MyProblem.MaxRate;
    internal const int MinPoints = 1;
    internal const int MaxPoints = 100;

    private string[] _tags = Array.Empty<string>();

    public int Id { get; private set; }
    public int ContestId { get; private set; }
    public int ProblemId { get; private set; }
    public int Position { get; private set; }
    public int Rate { get; private set; }
    public int Points { get; private set; }
    public string[] Tags
    {
        get => (string[])_tags.Clone();
        private set => _tags = value;
    }

    public Contest Contest { get; private set; } = null!;

    private ContestProblem() { }

    internal ContestProblem(
        Contest contest,
        int problemId,
        int position,
        int rate,
        int points,
        IReadOnlyCollection<string> tags)
    {
        if (contest == null)
            throw new ArgumentException("Contest cannot be null");

        if (problemId <= 0)
            throw new ArgumentException("ProblemId must be positive");

        if (position < 0)
            throw new ArgumentException("Position cannot be negative");

        if (rate < MinRate || rate > MaxRate)
            throw new ArgumentException("Rate must be between 0 and 1000");

        if (points < MinPoints || points > MaxPoints)
            throw new ArgumentException("Points must be between 1 and 100");

        if (tags == null)
            throw new ArgumentException("Tags cannot be null");

        if (tags.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Tag name cannot be empty");

        Contest = contest;
        ContestId = contest.Id;
        ProblemId = problemId;
        Position = position;
        Rate = rate;
        Points = points;
        Tags = tags.ToArray();
    }
}
