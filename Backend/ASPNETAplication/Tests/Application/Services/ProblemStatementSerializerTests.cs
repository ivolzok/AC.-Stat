using Backend.Application.Services;
using Backend.Application.ServicesDTOs;
using NUnit.Framework;

namespace Tests.Application.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ProblemStatementSerializerTests
{
    [Test]
    public void SerializesEveryFieldAndExamplesInOrder()
    {
        var statement = new ProblemStatement(
            "1 s",
            "64 MB",
            "Условие\nстрока",
            "in",
            "out",
            new[]
            {
                new ProblemExample("1\n2", "3"),
                new ProblemExample("4", "5")
            },
            "explanation",
            "notes");
        var result = ProblemStatementSerializer.Serialize(statement);
        Assert.That(
            result,
            Is.EqualTo("ACSTATS3|~ACSTATS~|1 s|~ACSTATS~|64 MB|~ACSTATS~|Условие\nстрока|~ACSTATS~|in|~ACSTATS~|out|~ACSTATS~|1\n2|~IO~|3|~EXAMPLE~|4|~IO~|5|~ACSTATS~|explanation|~ACSTATS~|notes"));
    }

    [Test]
    public void PreservesEmptyFields()
    {
        var statement = new ProblemStatement("", "", "", "", "", Array.Empty<ProblemExample>(), "", "");
        Assert.That(
            ProblemStatementSerializer.Serialize(statement),
            Is.EqualTo("ACSTATS3" + string.Concat(Enumerable.Repeat("|~ACSTATS~|", 8))));
    }
}
