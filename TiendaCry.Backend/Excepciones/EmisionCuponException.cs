namespace TiendaCry.Backend.Excepciones;

public class EmisionCuponException : Exception
{
    public EmisionCuponException(string mensaje) : base(mensaje)
    {
    }
}
