namespace TiendaCry.Backend.Excepciones;

public sealed class EmisionCuponNoDisponibleException : Exception
{
    public EmisionCuponNoDisponibleException(Exception causa)
        : base("La emisión de cupones no está disponible.", causa)
    {
    }
}
