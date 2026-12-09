namespace Backend.Application.ServicesDTOs;

public record ProblemDto(
    int Id,
    string Name,
    ProblemStatement Statement,
    int Difficulty,
    string Url
);

public sealed record ProblemStatement(
    string TimeLimit,
    string MemoryLimit,
    string Statement,
    string Input,
    string Output,
    ProblemExample[] Examples,
    string ExampleExplanation,
    string Notes
);

public sealed record ProblemExample(string Input, string Output);
