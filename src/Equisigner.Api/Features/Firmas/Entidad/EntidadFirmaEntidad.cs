using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Entidad;

/// <summary>
/// Entidad (tipo de documento/proceso de firma) migrada desde el sistema legacy Equisigner
/// (tabla original "Entidad"). Define el comportamiento de firma para una Aplicacion: clase,
/// subclase, meses de vigencia, uso de OTP, posicion de firma y textos de notificacion.
/// Solo lectura desde la API; se mantiene sincronizado via el motor ETL de
/// <see cref="EtlMigracionDatos"/>.
/// </summary>
[Table("Entidad", Schema = "Equisigner")]
[Index(nameof(AplicacionId))]
public class EntidadFirmaEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Aplicacion))]
    public Guid AplicacionId { get; set; }
    public Aplicacion.AplicacionEntidad? Aplicacion { get; set; }

    /// <summary>
    /// Identificador legacy (tabla Entidad del sistema Equisigner original). Reemplaza a la
    /// tabla de correlacion EntidadCorrelacionId; nulo para registros creados directamente en destino.
    /// </summary>
    public long? IdLegacy { get; set; }

    [MaxLength(250)]
    public string? Descripcion { get; set; }

    public int Clase { get; set; }

    public int SubClase { get; set; }

    public int MesesVigencia { get; set; }

    public int? Otp { get; set; }

    [MaxLength(50)]
    public string? PosicionFirma { get; set; }

    public int SubirGestorDocumental { get; set; }

    [MaxLength(250)]
    public string? TipoDocumento { get; set; }

    public int TipoDocumentoEnvio { get; set; }

    public string? TextoContenido { get; set; }

    public string? TextoAceptacion { get; set; }

    public string? TextoRechazo { get; set; }

    public string? TextoExpirado { get; set; }

    public string? TextoRecordatorio { get; set; }

    public string? TramaSubidaGestorDocumental { get; set; }

    public string? TramaDescargaGestorDocumental { get; set; }

    // Auditoria (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }

    // Borrado logico (ISoftDelete)
    public bool EsEliminado { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public Guid? EliminadoPor { get; set; }
}
