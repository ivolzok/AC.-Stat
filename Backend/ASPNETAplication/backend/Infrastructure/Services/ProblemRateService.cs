using Backend.Application.Interfaces.Services;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.Services;

internal sealed class ProblemRateService : IProblemRateService
{
    public int CalculateRate(PlatformType platform, int difficulty)
    {
        var rate = platform switch
        {
            PlatformType.Timus => CalculateTimusRate(difficulty),
            PlatformType.Acmp => CalculateAcmpRate(difficulty),
            _ => throw new ArgumentOutOfRangeException(nameof(platform)),
        };

        return Convert.ToInt32(Math.Round(
            Math.Clamp(rate, 0, 1000),
            MidpointRounding.AwayFromZero
        ));
    }

    private static double CalculateAcmpRate(int x)
    {
        switch (x)
        {
            case < 1:
            case > 100:
                return 0;
            case <= 30:
                return 1 + 73 * Math.Pow((x - 1) / 29.0, 1.7);
            case <= 70:
                return 74 + 7.475 * (x - 30);
            default:
                return 373 + 11.84 * (x - 70);
        }
    }

    private static double CalculateTimusRate(int x)
    {
        switch (x)
        {
            case < 0:
                return 0;
            case <= 14:
                return 1;
            case <= 80:
                return 1 + 92 * Math.Pow((x - 14) / 66.0, 1.4);
            case <= 487:
                return 93 + 257.0 / 407 * (x - 80);
            default:
                return 350 + 123 * Math.Log(x / 487.0);
        }
    }
}
