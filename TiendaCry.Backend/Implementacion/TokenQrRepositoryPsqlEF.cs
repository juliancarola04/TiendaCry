using Microsoft.EntityFrameworkCore;
using TiendaCry.Backend.Data;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;

namespace TiendaCry.Backend.Implementacion;

public class TokenQrRepositoryPsqlEF : ITokenQrRepository
{
    private readonly DataContext _dataContext;

    public TokenQrRepositoryPsqlEF(DataContext dataContext)
    {
        _dataContext = dataContext;
    }

    public Task<Membresia?> BuscarMembresiaVigente(int idSocio, DateTime ahora)
    {
        return _dataContext.Membresias
            .AsNoTracking()
            .Where(membresia => membresia.IdSocio == idSocio &&
                                membresia.FechaCancelacion == null &&
                                membresia.FechaInicio <= ahora &&
                                ahora < membresia.FechaFin)
            .OrderByDescending(membresia => membresia.FechaFin)
            .FirstOrDefaultAsync();
    }

    public async Task Guardar(TokenQR tokenQr)
    {
        _dataContext.TokensQR.Add(tokenQr);
        await _dataContext.SaveChangesAsync();
    }

    public async Task<bool> RegistrarCanje(string token, int idPromocion, int idUsuarioTienda)
    {
        await using var transaccion = await _dataContext.Database.BeginTransactionAsync();
        DateTime ahora = DateTime.UtcNow;

        var qr = await _dataContext.TokensQR
            .Where(qr => qr.Token == token)
            .Select(qr => new { qr.Id, qr.IdMembresia })
            .SingleOrDefaultAsync();

        if (qr is null)
        {
            return false;
        }

        int actualizados = await _dataContext.TokensQR
            .Where(tokenQr => tokenQr.Id == qr.Id &&
                              tokenQr.FechaConsumo == null &&
                              ahora < tokenQr.FechaExpiracion &&
                              tokenQr.Membresia.FechaCancelacion == null &&
                              tokenQr.Membresia.FechaInicio <= ahora &&
                              ahora < tokenQr.Membresia.FechaFin)
            .ExecuteUpdateAsync(cambios => cambios
                .SetProperty(tokenQr => tokenQr.FechaConsumo, (DateTime?)ahora));

        if (actualizados == 0)
        {
            return false;
        }

        _dataContext.UsosPromocion.Add(new UsoPromocion
        {
            IdMembresia = qr.IdMembresia,
            IdPromocion = idPromocion,
            IdUsuarioTienda = idUsuarioTienda,
            FechaHoraUso = ahora
        });

        await _dataContext.SaveChangesAsync();
        await transaccion.CommitAsync();

        return true;
    }
}
