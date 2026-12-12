namespace Backend.Infrastructure.Repositories.Contests;

internal static class ContestProblemLetter
{
    internal static string FromPosition(int position)
    {
        if (position < 0)
            throw new ArgumentOutOfRangeException(nameof(position));
        
        var value = (long)position + 1;
        var letter = string.Empty;
        while (value > 0)
        {
            value--;
            letter = (char)('A' + value % 26) + letter;
            value /= 26;
        }

        return letter;
    }
}
