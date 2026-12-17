#nullable enable

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Historial de llamadas al webhook de confirmación de firma: un registro por intento. Los logs
/// del back solo van a la consola del contenedor y se pierden al reiniciar; esta tabla permite
/// responder "¿se envió?, ¿qué respondió el receptor?" desde la BD. Todo se guarda legible (sin
/// cifrar), incluidas las cabeceras, por decisión del negocio.
/// </summary>
[Table("WebhookEnvio", Schema = "Equisigner")]
[Index(nameof(SolicitudId))]
[Index(nameof(IdEvento))]
public class WebhookEnvioEntidad
{
    /// <summary>Longitud máxima guardada de la respuesta del receptor.</summary>
    public const int LongitudMaximaRespuesta = 4000;

    /// <summary>Longitud máxima del detalle de error.</summary>
    public const int LongitudMaximaError = 1000;

    /// <summary>
    /// Valor de <see cref="Evento"/> de la fila que guarda la configuración del webhook al crear la
    /// Solicitud (no es una llamada al receptor).
    /// </summary>
    public const string EventoRegistro = "Registro";

    /// <summary>Valor de <see cref="Origen"/> de la fila de registro creada por Crear.</summary>
    public const string OrigenCrear = "Crear";

    /// <summary>Valor de <see cref="Intento"/> de la fila de registro (las llamadas empiezan en 1).</summary>
    public const int IntentoRegistro = 0;

    [Key]
    public Guid Id { get; set; }

    /// <summary>Id del registro Guardado de la Solicitud (el guid que conoce el sistema origen).</summary>
    public Guid SolicitudId { get; set; }

    /// <summary>Id del registro Firmado que originó el envío.</summary>
    public Guid? SolicitudFirmadaId { get; set; }

    /// <summary>Igual en todos los reintentos de un mismo envío; viaja en la cabecera X-Webhook-Id.</summary>
    public Guid IdEvento { get; set; }

    /// <summary>Evento notificado (<see cref="EventoWebhook"/> como texto).</summary>
    [Required, MaxLength(50)]
    public required string Evento { get; set; }

    /// <summary>Número de intento (1, 2, 3…); 0 en la fila de registro.</summary>
    public int Intento { get; set; }

    [Required, MaxLength(2000)]
    public required string Url { get; set; }

    /// <summary>JSON con las cabeceras enviadas, completas y legibles.</summary>
    public string? CabecerasEnviadas { get; set; }

    /// <summary>Payload JSON exacto que se envió.</summary>
    public string? CuerpoEnviado { get; set; }

    /// <summary>Fecha y hora del intento (hora de Ecuador).</summary>
    public DateTime FechaIntento { get; set; }

    /// <summary>Duración de la llamada en milisegundos.</summary>
    public int DuracionMs { get; set; }

    /// <summary>Código HTTP de la respuesta; null si no hubo respuesta (timeout, DNS, conexión).</summary>
    public int? CodigoHttp { get; set; }

    /// <summary>True si el receptor respondió 2xx.</summary>
    public bool Exitoso { get; set; }

    /// <summary>Detalle del fallo (timeout, host interno, HTTP 500…).</summary>
    [MaxLength(LongitudMaximaError)]
    public string? Error { get; set; }

    /// <summary>Cuerpo de la respuesta del receptor, recortado a <see cref="LongitudMaximaRespuesta"/>.</summary>
    [MaxLength(LongitudMaximaRespuesta)]
    public string? RespuestaCuerpo { get; set; }

    /// <summary>Crear (fila de registro), Automatico (al firmar) o Manual (reenvío).</summary>
    [Required, MaxLength(20)]
    public required string Origen { get; set; }

    /// <summary>
    /// JSON legible con la configuración del webhook tal como llegó en Crear (solo lo enviado).
    /// Se llena únicamente en la fila de registro (<see cref="EventoRegistro"/>); en los intentos queda NULL.
    /// </summary>
    public string? Configuracion { get; set; }

    /// <summary>
    /// Fila de registro que Crear guarda junto con la Solicitud: URL y configuración del webhook tal
    /// como llegaron. No es una llamada al receptor (Intento 0, sin cuerpo ni respuesta).
    /// </summary>
    public static WebhookEnvioEntidad CrearRegistro(Guid solicitudId, WebhookConfirmacionFirmaDto webhook, DateTime fecha)
    {
        ArgumentNullException.ThrowIfNull(webhook);

        return new WebhookEnvioEntidad
        {
            Id = Guid.NewGuid(),
            SolicitudId = solicitudId,
            IdEvento = Guid.Empty,
            Evento = EventoRegistro,
            Intento = IntentoRegistro,
            Url = WebhookConfirmacionFirmaConfiguracion.NormalizarUrl(webhook),
            FechaIntento = fecha,
            Exitoso = false,
            Origen = OrigenCrear,
            Configuracion = WebhookConfirmacionFirmaConfiguracion.DesdeDto(webhook).Serializar(),
        };
    }
}
