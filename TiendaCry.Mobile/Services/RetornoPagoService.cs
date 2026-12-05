namespace TiendaCry.Mobile.Services;

public class RetornoPagoService
{
    private int _pendiente;

    public event Action? RetornoSolicitado;

    public void SolicitarRetorno()
    {
        Interlocked.Exchange(ref _pendiente, 1);
        RetornoSolicitado?.Invoke();
    }

    public bool ConsumirRetorno()
    {
        return Interlocked.Exchange(ref _pendiente, 0) == 1;
    }
}
