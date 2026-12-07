using System.ComponentModel.DataAnnotations;

namespace TiendaCry.Shared.DTO.Promocion.Request;

public record CanjearPromocionRequest(
    [Required, RegularExpression("[0-9A-F]{64}")] string Token);
