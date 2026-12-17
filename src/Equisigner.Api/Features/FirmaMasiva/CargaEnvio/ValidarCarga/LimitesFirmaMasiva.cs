namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// Límites que replican las reglas de <c>CrearSolicitudValidador</c> (módulo Firmas), para que una fila
/// marcada como Listo no falle al enviarse a EquiSigner. Si esas reglas cambian, actualizar aquí.
/// </summary>
public static class LimitesFirmaMasiva
{
    public const int MaxIdentificacion = 20;
    public const int MaxCorreo = 200;
    public const int MaxCelular = 20;
    public const long MaxTamanoPdfBytes = 20 * 1024 * 1024;
}
