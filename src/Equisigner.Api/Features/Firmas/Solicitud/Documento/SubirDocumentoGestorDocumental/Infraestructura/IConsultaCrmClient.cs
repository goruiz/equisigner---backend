namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <summary>
/// Equivalente a <c>IConexionExterna.ConsultarDatosFiniquito/ConsultarDatosPoliza/ConsultarDatosPolizaVida</c>
/// del legacy Equisigner (<c>Modelos/ConexionExterna.cs</c>): consulta datos de sistemas CRM externos
/// usados para enriquecer la trama de subida al Gestor Documental de las entidades Finiquito, Poliza
/// y PolizaVida.
/// </summary>
public interface IConsultaCrmClient
{
    Task<FiniquitoDto?> ConsultarFiniquitoAsync(string url, string? token, string? token2, string codigo, CancellationToken cancellationToken = default);

    Task<DatosPolizaDto?> ConsultarPolizaAsync(string url, string? token, string? token2, string idpv, CancellationToken cancellationToken = default);

    Task<DatosPolizaVidaDto?> ConsultarPolizaVidaAsync(string url, string? token, string? token2, string idpv, CancellationToken cancellationToken = default);
}
