namespace TiendaCry.Backend.Excepciones;

public class OrdenMembresiaEnConflictoException : Exception
{
    public OrdenMembresiaEnConflictoException(string mensaje) : base(mensaje)
    {
    }
}
