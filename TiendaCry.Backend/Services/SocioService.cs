using TiendaCry.Backend.Excepciones;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Options;
using TiendaCry.Backend.Repositories;
using TiendaCry.Shared.DTO.Socio.Request;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Services;

public class SocioService
{
    private readonly ISocioRepository _socioRepository;
    private readonly IPromocionRepository _promocionRepository;
    private readonly ILogger<SocioService> _logger;
    private readonly IUsuarioRepository _usuarioRepository;

    private readonly ICuponRepository _cuponRepository;
    private readonly ITokenQrRepository _tokenQrRepository;
    private readonly TiendaNubeCuponService _tiendaNubeCuponService;
    private readonly IOptions<TiendaNubeSettings> _opcionesTiendaNube;

    public SocioService(
        ISocioRepository socioRepository,
        IPromocionRepository promocionRepository,
        IUsuarioRepository usuarioRepository,
        ILogger<SocioService> logger,
        ICuponRepository cuponRepository,
        ITokenQrRepository tokenQrRepository,
        TiendaNubeCuponService tiendaNubeCuponService,
        IOptions<TiendaNubeSettings> opcionesTiendaNube)
    {
        _socioRepository = socioRepository;
        _promocionRepository = promocionRepository;
        _logger = logger;
        _usuarioRepository = usuarioRepository;
        _cuponRepository = cuponRepository;
        _tokenQrRepository = tokenQrRepository;
        _tiendaNubeCuponService = tiendaNubeCuponService;
        _opcionesTiendaNube = opcionesTiendaNube;
    }

    public async Task<TokenQrResponse?> GenerarQr(int idUsuario)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);
        DateTime ahora = DateTime.UtcNow;
        Membresia? membresia = await _tokenQrRepository.BuscarMembresiaVigente(socio.Id, ahora);

        if (membresia is null)
        {
            return null;
        }

        DateTime fechaExpiracion = ahora.AddMinutes(2);
        if (membresia.FechaFin < fechaExpiracion)
        {
            fechaExpiracion = membresia.FechaFin;
        }

        var tokenQr = new TokenQR
        {
            Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            FechaGeneracion = ahora,
            FechaExpiracion = fechaExpiracion,
            IdMembresia = membresia.Id
        };

        await _tokenQrRepository.Guardar(tokenQr);
        return new TokenQrResponse(tokenQr.Token, tokenQr.FechaExpiracion);
    }

    public async Task CrearSocio(int idUsuario)
    {
        Usuario? usuario = await _usuarioRepository.BuscarPorId(idUsuario);

        if (usuario is null || !await _usuarioRepository.EstaActivo(idUsuario))
        {
            throw new CredencialesInvalidasException();
        }

        if (!usuario.EmailVerificado)
        {
            throw new SinPermisoException("Verificá tu correo para continuar.");
        }

        if (usuario.DebeCambiarContrasena)
        {
            throw new SinPermisoException("Cambiá tu contraseña temporal para continuar.");
        }

        Socio? existente = await _socioRepository.BuscarPorUsuario(idUsuario);

        if (existente is not null)
        {
            return;
        }

        Socio socio = new Socio
        {
            IdUsuario = idUsuario,
            NumSocio = idUsuario.ToString("D8", System.Globalization.CultureInfo.InvariantCulture),
            IdCiudad = null
        };

        await _socioRepository.Crear(socio);

        _logger.LogInformation("El usuario {IdUsuario} se convirtió en socio. Socio {IdSocio}.", idUsuario, socio.Id);
    }

    public async Task<UbicacionSocioResponse> ObtenerUbicacion(int idUsuario)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);

        return new UbicacionSocioResponse(socio.Ciudad?.ProvinciaId, socio.IdCiudad);
    }

    public async Task GuardarUbicacion(int idUsuario, GuardarUbicacionRequest request)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);

        if (request.IdProvincia <= 0 || request.IdCiudad <= 0)
        {
            throw new DatosLlegaronErradosException("Seleccioná una provincia y una ciudad.");
        }

        if (!await _socioRepository.CiudadPerteneceAProvincia(request.IdCiudad, request.IdProvincia))
        {
            throw new DatosLlegaronErradosException("La ciudad seleccionada no pertenece a esa provincia.");
        }

        socio.IdCiudad = request.IdCiudad;

        await _socioRepository.GuardarCambios();

        _logger.LogInformation("El usuario {IdUsuario} actualizó la ubicación del socio {IdSocio}.", idUsuario, socio.Id);
    }

    public async Task<List<PromocionSocioResponse>> ObtenerPromociones(int idUsuario, bool cerca, string baseUrl)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);
        int? idProvincia = null;
        int? idCiudad = null;

        if (cerca)
        {
            if (!socio.IdCiudad.HasValue || socio.Ciudad is null)
            {
                throw new DatosLlegaronErradosException("Seleccioná tu ubicación para filtrar las promociones.");
            }

            idProvincia = socio.Ciudad.ProvinciaId;
            idCiudad = socio.IdCiudad.Value;
        }

        List<Promocion> promociones = await _promocionRepository.ObtenerActivasParaSocio(idProvincia, idCiudad, DateTime.UtcNow);

        return promociones.Select(p => new PromocionSocioResponse(
            p.Id,
            p.Titulo,
            p.Imagen is null ? null : $"{baseUrl.TrimEnd('/')}/{p.Imagen.RutaRelativa}")).ToList();
    }

    public async Task<DetallePromocionSocioResponse?> ObtenerDetalle(int idUsuario, int idPromocion, string baseUrl)
    {
        await ObtenerSocioHabilitado(idUsuario);

        Promocion? promocion = await _promocionRepository.ObtenerDetalleActivoParaSocio(idPromocion, DateTime.UtcNow);

        if (promocion is null)
        {
            return null;
        }

        string? urlImagen = null;

        if (promocion.Imagen is not null)
        {
            urlImagen = $"{baseUrl.TrimEnd('/')}/{promocion.Imagen.RutaRelativa}";
        }

        return new DetallePromocionSocioResponse(promocion.Titulo, promocion.Descripcion, urlImagen, promocion.Tienda.Ciudad.Provincia.Nombre, promocion.Tienda.Ciudad.Nombre, promocion.Tienda.Calle, promocion.Tienda.NumCalle, promocion.FechaInicio, promocion.FechaFin);
    }

    public async Task<GenerarCuponResponse> GenerarCupon(int idUsuario, int monto)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);
        TiendaNubeSettings configuracion = _opcionesTiendaNube.Value;
        if (configuracion.IdTienda <= 0 ||
            string.IsNullOrWhiteSpace(configuracion.AccessToken) ||
            string.IsNullOrWhiteSpace(configuracion.UserAgent))
        {
            throw new OptionsValidationException(
                Microsoft.Extensions.Options.Options.DefaultName,
                typeof(TiendaNubeSettings),
                ["La integración con Tiendanube está incompleta."]);
        }

        string codigo = RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ23456789", 7);
        Cupon cupon = await _cuponRepository.Reservar(socio.Id, codigo, monto);
        DateTime fechaEmision = DateTime.UtcNow;

        if (fechaEmision >= cupon.FechaFin)
        {
            await _cuponRepository.CancelarReserva(cupon);
            throw new EmisionCuponException("La membresía ya venció.");
        }

        await _cuponRepository.GuardarInicioEmision(cupon, fechaEmision);

        long? idTiendaNube;
        try
        {
            idTiendaNube = await _tiendaNubeCuponService.CrearCupon(
                cupon.Codigo, cupon.Monto, fechaEmision, cupon.FechaFin);
        }
        catch (HttpRequestException e) when (
            e.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            await _cuponRepository.CancelarReserva(cupon);

            _logger.LogError(
                e,
                "Tiendanube rechazó el acceso al emitir el cupón {IdCupon}.",
                cupon.Id);

            throw new EmisionCuponNoDisponibleException(e);
        }
        catch (Exception e) when (e is HttpRequestException or TimeoutException
                                      or OperationCanceledException or JsonException
                                      or InvalidOperationException)
        {
            _logger.LogWarning(e, "No se pudo confirmar la creación del cupón {IdCupon}.", cupon.Id);
            idTiendaNube = await BuscarCuponEmitido(cupon);
        }

        if (!idTiendaNube.HasValue)
        {
            return new GenerarCuponResponse(
                cupon.Id, "PendienteEmision", null, cupon.Monto, null, cupon.FechaFin);
        }

        await _cuponRepository.ConfirmarEmision(cupon, idTiendaNube.Value, fechaEmision);

        return new GenerarCuponResponse(
            cupon.Id, "Activo", cupon.Codigo, cupon.Monto, cupon.FechaInicio, cupon.FechaFin);
    }

    public async Task<GenerarCuponResponse?> ConfirmarCupon(int idUsuario, int idCupon)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);
        Cupon? cupon = await _cuponRepository.BuscarDelSocio(socio.Id, idCupon);

        if (cupon is null)
        {
            return null;
        }

        if (cupon.EstadoCupon.Nombre == "PendienteEmision")
        {
            long? idTiendaNube = await BuscarCuponEmitido(cupon);

            if (idTiendaNube.HasValue)
            {
                await _cuponRepository.ConfirmarEmisionPendiente(cupon.Id, idTiendaNube.Value);
                cupon = await _cuponRepository.BuscarDelSocio(socio.Id, idCupon);

                if (cupon is null)
                {
                    return null;
                }
            }
        }

        string estado = cupon.EstadoCupon.Nombre;
        bool activo = estado == "Activo" && DateTime.UtcNow < cupon.FechaFin;

        return new GenerarCuponResponse(
            cupon.Id,
            estado,
            activo ? cupon.Codigo : null,
            cupon.Monto,
            estado == "PendienteEmision" ? null : cupon.FechaInicio,
            cupon.FechaFin);
    }

    public async Task<bool> CancelarCupon(int idUsuario, int idCupon)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);
        Cupon? cupon = await _cuponRepository.BuscarDelSocio(socio.Id, idCupon);

        if (cupon is null)
        {
            return false;
        }

        if (cupon.EstadoCupon.Nombre == "Cancelado")
        {
            return true;
        }

        if (cupon.EstadoCupon.Nombre != "Activo" ||
            cupon.FechaFin <= DateTime.UtcNow ||
            !long.TryParse(cupon.IdTiendaNube, out long idTiendaNube) ||
            idTiendaNube <= 0)
        {
            throw new EmisionCuponException("Este cupón no se puede cancelar.");
        }

        if (!await _tiendaNubeCuponService.CuponSinUso(idTiendaNube))
        {
            throw new EmisionCuponException("No se pudo verificar que el cupón esté sin uso.");
        }

        await _tiendaNubeCuponService.EliminarCupon(idTiendaNube);
        await _cuponRepository.CancelarCuponActivo(cupon.Id);

        return true;
    }

    public async Task<CuponeraSocioResponse> ObtenerCuponera(int idUsuario)
    {
        Socio socio = await ObtenerSocioHabilitado(idUsuario);
        List<Cupon> activos = await _cuponRepository.BuscarActivosVigentesDelSocio(
            socio.Id, DateTime.UtcNow);

        var utilizados = new List<int>();

        foreach (Cupon cupon in activos)
        {
            if (!long.TryParse(cupon.IdTiendaNube, out long idTiendaNube) || idTiendaNube <= 0)
            {
                continue;
            }

            try
            {
                int? usos = await _tiendaNubeCuponService.ObtenerUsosCupon(idTiendaNube);

                if (usos > 0)
                {
                    utilizados.Add(cupon.Id);
                }
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException
                                          or JsonException)
            {
                _logger.LogWarning(e, "No se pudo consultar el uso del cupón {IdCupon}.", cupon.Id);
            }
        }

        if (utilizados.Count > 0)
        {
            await _cuponRepository.MarcarComoUtilizados(utilizados, DateTime.UtcNow);
        }

        return await _cuponRepository.ObtenerCuponera(socio.Id);
    }

    private async Task<long?> BuscarCuponEmitido(Cupon cupon)
    {
        try
        {
            return await _tiendaNubeCuponService.BuscarCuponPorCodigo(cupon.Codigo, cupon.Monto);
        }
        catch (Exception e) when (e is HttpRequestException or TimeoutException
                                      or OperationCanceledException or JsonException)
        {
            _logger.LogWarning(e, "No se pudo consultar el cupón {IdCupon} en Tiendanube.", cupon.Id);
            return null;
        }
    }

    private async Task<Socio> ObtenerSocioHabilitado(int idUsuario)
    {
        Socio? socio = await _socioRepository.BuscarPorUsuario(idUsuario);

        if (socio is null)
        {
            throw new SinPermisoException("No estás registrado como socio.");
        }

        if (socio.Usuario.EstadoUsuario.Nombre != "Activo")
        {
            throw new CredencialesInvalidasException();
        }

        if (!socio.Usuario.EmailVerificado)
        {
            throw new SinPermisoException("Verificá tu correo para continuar.");
        }

        if (socio.Usuario.DebeCambiarContrasena)
        {
            throw new SinPermisoException("Cambiá tu contraseña temporal para continuar.");
        }

        return socio;
    }
}
