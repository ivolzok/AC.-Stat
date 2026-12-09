using Backend.Application.ServicesDTOs;

namespace Backend.Application.Services;

internal static class ProblemStatementSerializer
{
    private const string Separator = "|~ACSTATS~|";
    private const string ExampleSeparator = "|~EXAMPLE~|";
    private const string InputOutputSeparator = "|~IO~|";
    private const string Version = "ACSTATS3";

    internal static string Serialize(ProblemStatement statement)
    {
        string[] fields =
        {
            Version,
            statement.TimeLimit,
            statement.MemoryLimit,
            statement.Statement,
            statement.Input,
            statement.Output,
            SerializeExamples(statement.Examples),
            statement.ExampleExplanation,
            statement.Notes
        };

        return string.Join(Separator, fields);
    }

    private static string SerializeExamples(ProblemExample[] examples)
    {
        return string.Join(ExampleSeparator, examples.Select(example =>
            string.Join(InputOutputSeparator, example.Input, example.Output)));
    }
}