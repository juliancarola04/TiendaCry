namespace TiendaCry.Backend.Excepciones;

public class PagoMembresiaNoDisponibleException()
    : Exception("La configuración de Mercado Pago falta o es inválida.");
