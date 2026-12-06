using System.ComponentModel.DataAnnotations;

namespace TiendaCry.Shared.DTO.Socio.Request;

public record GenerarCuponRequest(
    [Range(1, int.MaxValue)] int Monto);
