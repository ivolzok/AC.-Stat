namespace Backend.Domain.Entities.Problems;

internal class TagToProblem
{
    public int TagId { get; private set; }
    public int ProblemId { get; private set; }
    public Problem Problem { get; private set; } = null!;

    private TagToProblem() { }

    internal TagToProblem(int tagId, int problemId)
    {
        if (tagId <= 0)
            throw new ArgumentException("TagId must be positive");

        if (problemId <= 0)
            throw new ArgumentException("ProblemId must be positive");

        TagId = tagId;
        ProblemId = problemId;
    }

    internal TagToProblem(int tagId, Problem problem)
    {
        if (tagId <= 0)
            throw new ArgumentException("TagId must be positive");

        if (problem == null)
            throw new ArgumentException("Problem cannot be null");

        TagId = tagId;
        Problem = problem;
        ProblemId = problem.Id;
    }
}
