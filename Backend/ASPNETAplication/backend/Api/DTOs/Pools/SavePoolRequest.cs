using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Pools;

public sealed class SavePoolRequest
{
    [Required(ErrorMessage = "Необходимо указать пулл")]
    public PoolDataRequest Pool { get; init; } = null!;
}
