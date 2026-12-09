using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Contests;

public sealed class CreateContestRequest : ContestDetailsRequest
{
    [Required(ErrorMessage = "Обязательное поле")]
    public ContestPoolRequest Pool { get; init; } = null!;
}
