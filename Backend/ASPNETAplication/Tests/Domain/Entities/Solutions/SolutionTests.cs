using Backend.Domain.Entities.Solutions;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Solutions;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class SolutionTests
{
    private static readonly DateTime Time = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [TestCase(SolutionStatusType.Success)]
    [TestCase(SolutionStatusType.Failure)]
    public void FirstSubmissionInitializesState(SolutionStatusType status)
    {
        var solution = new Solution(7, PlatformType.Acmp, 9, status, Time);
        Assert.That(solution.UserId, Is.EqualTo(7));
        Assert.That(solution.Platform, Is.EqualTo(PlatformType.Acmp));
        Assert.That(solution.PlatformProblemId, Is.EqualTo(9));
        Assert.That(solution.Attempts, Is.EqualTo(1));
        Assert.That(solution.Status, Is.EqualTo(status));
        Assert.That(
            solution.FirstSuccessDate,
            Is.EqualTo(status == SolutionStatusType.Success ? (DateTime?)Time : null));
    }

    [Test]
    public void CountsAttemptsUntilFirstSuccess()
    {
        var solution = new Solution(7, PlatformType.Timus, 9, SolutionStatusType.Failure, Time);
        solution.ApplySubmission(SolutionStatusType.Failure, Time.AddSeconds(1));
        Assert.That(solution.Attempts, Is.EqualTo(2));
        Assert.That(solution.Status, Is.EqualTo(SolutionStatusType.Failure));
        Assert.That(solution.FirstSuccessDate, Is.Null);
        solution.ApplySubmission(SolutionStatusType.Success, Time.AddSeconds(2));
        solution.ApplySubmission(SolutionStatusType.Failure, Time.AddSeconds(3));
        solution.ApplySubmission(SolutionStatusType.Success, Time.AddSeconds(4));
        Assert.That(solution.Attempts, Is.EqualTo(3));
        Assert.That(solution.Status, Is.EqualTo(SolutionStatusType.Success));
        Assert.That(solution.FirstSuccessDate, Is.EqualTo(Time.AddSeconds(2)));
    }

    [TestCase(0, 0, 1, 0, DateTimeKind.Utc, "UserId must be positive")]
    [TestCase(1, 2, 1, 0, DateTimeKind.Utc, "Invalid platform")]
    [TestCase(1, 0, 0, 0, DateTimeKind.Utc, "PlatformProblemId must be positive")]
    [TestCase(1, 0, 1, 2, DateTimeKind.Utc, "Invalid status")]
    [TestCase(1, 0, 1, 0, DateTimeKind.Local, "Submission time must be in UTC")]
    public void RejectsInvalidFields(
        int user,
        int platform,
        int problem,
        int status,
        DateTimeKind kind,
        string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Solution(
                    user,
                    (PlatformType)platform,
                    problem,
                    (SolutionStatusType)status,
                    DateTime.SpecifyKind(Time, kind)))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void RejectsInvalidUpdateWithoutMutation()
    {
        var solution = new Solution(7, PlatformType.Timus, 9, SolutionStatusType.Failure, Time);
        Assert.That(
            Assert.Throws<ArgumentException>(() => solution.ApplySubmission((SolutionStatusType)2, Time))!.Message,
            Is.EqualTo("Invalid status"));
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => solution.ApplySubmission(
                    SolutionStatusType.Success,
                    DateTime.SpecifyKind(Time, DateTimeKind.Unspecified)))!.Message,
            Is.EqualTo("Submission time must be in UTC"));
        Assert.That(solution.Attempts, Is.EqualTo(1));
        Assert.That(solution.FirstSuccessDate, Is.Null);
    }
}
