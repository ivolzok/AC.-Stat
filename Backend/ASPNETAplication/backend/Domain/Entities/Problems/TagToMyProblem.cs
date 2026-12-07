namespace Backend.Domain.Entities.Problems;

internal class TagToMyProblem
{
    public int TagId { get; private set; }
    public int MyProblemId { get; private set; }
    public MyProblem MyProblem { get; private set; } = null!;

    private TagToMyProblem() { }

    internal TagToMyProblem(int tagId, int myProblemId)
    {
        if (tagId <= 0)
            throw new ArgumentException("TagId must be positive");

        if (myProblemId <= 0)
            throw new ArgumentException("MyProblemId must be positive");

        TagId = tagId;
        MyProblemId = myProblemId;
    }

    internal TagToMyProblem(int tagId, MyProblem myProblem)
    {
        if (tagId <= 0)
            throw new ArgumentException("TagId must be positive");

        if (myProblem == null)
            throw new ArgumentException("MyProblem cannot be null");

        TagId = tagId;
        MyProblem = myProblem;
        MyProblemId = myProblem.Id;
    }
}
