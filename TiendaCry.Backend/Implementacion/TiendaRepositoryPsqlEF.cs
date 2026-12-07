using Microsoft.EntityFrameworkCore;
using TiendaCry.Backend.Data;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;

namespace TiendaCry.Backend.Implementacion
{
    public class TiendaRepositoryPsqlEF : ITiendaRepository
    {
        private readonly DataContext _dataContext;

        public TiendaRepositoryPsqlEF(DataContext dataContext)
        {
            _dataContext = dataContext;
        }

        public async Task<List<Tienda>> ObtenerSolicitudesPorUsuario(int idUsuario)
        {
            return await _dataContext.Tiendas
                .AsNoTracking()
                .Include(t => t.EstadoTienda)
                .Where(t => t.EstadoTienda.Nombre == "PendienteRevision"
                    || t.EstadoTienda.Nombre == "Rechazada")
                .Where(t => t.UsuariosTienda.Any(ut => ut.IdUsuario == idUsuario
                    && ut.FechaBaja == null
                    && ut.EstadoUsuarioTienda.Nombre == "Activo"
                    && ut.RolTienda.Nombre == "Administrador"))
                .OrderByDescending(t => t.FechaSolicitud)
                .ToListAsync();
        }
        public async Task<List<Tienda>> ObtenerSolicitudesPendientes()
        {
            return await _dataContext.Tiendas
                .AsNoTracking()
                .Where(t => t.EstadoTienda.Nombre == "PendienteRevision")
                .OrderBy(t => t.FechaSolicitud)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }

        public async Task<List<Tienda>> ObtenerTiendasAprobadas()
        {
            return await _dataContext.Tiendas
                .AsNoTracking()
                .Where(t => t.EstadoTienda.Nombre == "Aprobada")
                .OrderBy(t => t.Nombre)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }

        public async Task<Tienda?> BuscarTiendaAprobada(int idTienda)
        {
            return await _dataContext.Tiendas
                .AsNoTracking()
                .Include(t => t.Ciudad)
                    .ThenInclude(c => c.Provincia)
                .Include(t => t.Categoria)
                .FirstOrDefaultAsync(t => t.Id == idTienda && t.EstadoTienda.Nombre == "Aprobada");
        }

        public async Task<Tienda?> BuscarTiendaAprobadaParaBaja(int idTienda)
        {
            return await _dataContext.Tiendas
                .Include(t => t.UsuariosTienda)
                    .ThenInclude(ut => ut.EstadoUsuarioTienda)
                .Include(t => t.Promociones)
                    .ThenInclude(p => p.EstadoPromocion)
                .FirstOrDefaultAsync(t => t.Id == idTienda && t.EstadoTienda.Nombre == "Aprobada");
        }

        public async Task<int?> ObtenerIdEstadoUsuarioTienda(string nombre)
        {
            return await _dataContext.EstadosUsuarioTienda
                .Where(e => e.Nombre == nombre)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<int?> ObtenerIdEstadoPromocion(string nombre)
        {
            return await _dataContext.EstadosPromocion
                .Where(e => e.Nombre == nombre)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<Tienda?> BuscarSolicitudPendiente(int idTienda)
        {
            return await _dataContext.Tiendas
                .AsNoTracking()
                .Include(t => t.Ciudad)
                    .ThenInclude(c => c.Provincia)
                .Include(t => t.Categoria)
                .FirstOrDefaultAsync(t => t.Id == idTienda && t.EstadoTienda.Nombre == "PendienteRevision");
        }

        public async Task<Tienda?> BuscarSolicitudPendienteParaRevision(int idTienda)
        {
            return await _dataContext.Tiendas
                .FirstOrDefaultAsync(t => t.Id == idTienda && t.EstadoTienda.Nombre == "PendienteRevision");
        }

        public async Task<int?> ObtenerIdEstadoTienda(string nombre)
        {
            return await _dataContext.EstadosTienda
                .Where(e => e.Nombre == nombre)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();
        }

        private IQueryable<UsuarioTienda> VinculacionesEmpleado(int idUsuario)
        {
            return _dataContext.UsuariosTienda
                .Where(ut => ut.IdUsuario == idUsuario
                    && ut.EstadoUsuarioTienda.Nombre == "Activo"
                    && ut.FechaBaja == null
                    && ut.Tienda.EstadoTienda.Nombre == "Aprobada"
                    && ut.Usuario.EstadoUsuario.Nombre == "Activo"
                    && ut.Usuario.EmailVerificado
                    && !ut.Usuario.DebeCambiarContrasena
                    && (ut.RolTienda.Nombre == "Empleado"
                        || ut.RolTienda.Nombre == "Administrador"));
        }

        public async Task<List<Tienda>> ObtenerTiendasEmpleado(int idUsuario)
        {
            return await VinculacionesEmpleado(idUsuario)
                .Select(ut => ut.Tienda)
                .Distinct()
                .OrderBy(t => t.Nombre)
                .ThenBy(t => t.Id)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> PuedeTrabajar(int idTienda, int idUsuario)
        {
            return await VinculacionesEmpleado(idUsuario)
                .AnyAsync(ut => ut.IdTienda == idTienda);
        }

        public async Task<bool> PuedeAdministrar(int idTienda, int idUsuario)
        {
            return await _dataContext.UsuariosTienda
                .AnyAsync(ut => ut.IdTienda == idTienda
                    && ut.IdUsuario == idUsuario
                    && ut.RolTienda.Nombre == "Administrador"
                    && ut.EstadoUsuarioTienda.Nombre == "Activo"
                    && ut.FechaBaja == null
                    && ut.Tienda.EstadoTienda.Nombre == "Aprobada"
                    && ut.Usuario.EstadoUsuario.Nombre == "Activo"
                    && ut.Usuario.EmailVerificado
                    && !ut.Usuario.DebeCambiarContrasena);
        }

        public Task<int?> ObtenerIdVinculoEmpleado(int idTienda, int idUsuario)
        {
            return VinculacionesEmpleado(idUsuario)
                .Where(vinculo => vinculo.IdTienda == idTienda)
                .Select(vinculo => (int?)vinculo.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> TieneTiendaComoAdministrador(int idUsuario)
        {
            return await _dataContext.UsuariosTienda
                .AnyAsync(ut => ut.IdUsuario == idUsuario
                    && ut.RolTienda.Nombre == "Administrador"
                    && ut.FechaBaja == null);
        }

        public async Task<Tienda?> BuscarTiendaActivaPorAdministrador(int idUsuario)
        {
            return await _dataContext.Tiendas
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.EstadoTienda.Nombre == "Aprobada"
                    && t.UsuariosTienda.Any(ut => ut.IdUsuario == idUsuario
                        && ut.RolTienda.Nombre == "Administrador"
                        && ut.EstadoUsuarioTienda.Nombre == "Activo"
                        && ut.FechaBaja == null));
        }

        public async Task<bool> ExisteCiudad(int idCiudad)
        {
            return await _dataContext.Ciudades.AnyAsync(c => c.Id == idCiudad);
        }

        public async Task<bool> ExisteCategoria(int idCategoria)
        {
            return await _dataContext.Categorias.AnyAsync(c => c.Id == idCategoria);
        }

        public async Task<int?> ObtenerIdEstadoPendiente()
        {
            return await _dataContext.EstadosTienda
                .Where(e => e.Nombre == "PendienteRevision")
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<int?> ObtenerIdRolAdministrador()
        {
            return await _dataContext.RolesTienda
                .Where(r => r.Nombre == "Administrador")
                .Select(r => (int?)r.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<int?> ObtenerIdEstadoVinculacionActivo()
        {
            return await _dataContext.EstadosUsuarioTienda
                .Where(e => e.Nombre == "Activo")
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();
        }

        public async Task CrearSolicitud(Tienda tienda)
        {
            _dataContext.Tiendas.Add(tienda);

            await _dataContext.SaveChangesAsync();
        }

        public async Task<Tienda?> BuscarSolicitudRechazada(int idTienda, int idUsuario)
        {
            return await _dataContext.Tiendas
                .Include(t => t.Ciudad)
                .FirstOrDefaultAsync(t => t.Id == idTienda
                    && t.EstadoTienda.Nombre == "Rechazada"
                    && t.UsuariosTienda.Any(ut => ut.IdUsuario == idUsuario
                        && ut.RolTienda.Nombre == "Administrador"
                        && ut.EstadoUsuarioTienda.Nombre == "Activo"
                        && ut.FechaBaja == null));
        }

        public async Task GuardarCambios()
        {
            await _dataContext.SaveChangesAsync();
        }
    }
}
