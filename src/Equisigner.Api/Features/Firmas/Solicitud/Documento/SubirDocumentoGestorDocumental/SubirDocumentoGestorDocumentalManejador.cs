using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental;

/// <summary>
/// Sube un Documento firmado al Gestor Documental externo, equivalente al bloque
/// <c>if (entidad.SubirGestorDocumental.Equals(1)) { ... modeloGestorDocumental.SubirDocumento(...) }</c>
/// del legacy Equisigner (<c>Modelos/SolicitudDetalle.cs</c> / <c>Modelos/Solicitud.cs</c>).
/// Ademas del armado generico de trama (placeholders propios del documento/cliente), enriquece
/// la trama con datos consultados via <c>IConsultaCrmClient</c> para las entidades legacy
/// Finiquito (15), Poliza (19) y PolizaVida (14), equivalente al bloque
/// <c>if (entidad.Id.Equals(Constantes.Entidad.Finiquito/Poliza/PolizaVida)) { ... }</c> de
/// <c>Modelos/GestorDocumental.cs::SubirDocumento</c>.
/// NOTA DE ALCANCE: <c>ProcesarFormularioEpower</c> y <c>ProcesarFormularioProveedorMdm</c> del
/// legacy <c>IConexionExterna</c> no forman parte de este flujo de subida documental (pertenecen
/// a otros disparadores de <c>Modelos/Redireccion.cs</c>/<c>Modelos/Solicitud.cs</c>) y quedan
/// pendientes para una iteracion futura.
/// Es best-effort: cualquier fallo se registra pero no debe interrumpir el flujo de firma.
/// </summary>
public class SubirDocumentoGestorDocumentalManejador(
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IGestorDocumentalSubidaClient gestorDocumentalSubidaClient,
    IConsultaCrmClient consultaCrmClient)
{
    private const string IdentificadorCredencialSubida = "SUBIRDOCUMENTOGESTORDOCUMENTAL";
    private const string IdentificadorConsultaFiniquito = "CONSULTAINFORMACIONFINIQUITO";
    private const string IdentificadorConsultaPoliza = "CONSULTAINFORMACIONPOLIZA";
    private const string IdentificadorConsultaPolizaVida = "CONSULTAINFORMACIONPOLIZAVIDA";

    public async Task<(bool Exitoso, string? Mensaje)> EjecutarAsync(EntidadFirmaEntidad entidad, SubirDocumentoGestorDocumentalDto documento, long entidadIdLegacy, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entidad.TramaSubidaGestorDocumental))
            return (false, "La entidad no tiene configurada la trama de subida del gestor documental.");

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCredencialSubida, cancellationToken);
        if (credencial is null)
            return (false, "No se encontro la credencial de subida al gestor documental.");

        var trama = entidad.TramaSubidaGestorDocumental
            .Replace("[IDENTIFICACION]", documento.Identificacion)
            .Replace("[NOMBRE]", documento.Nombre)
            .Replace("[TIPO]", documento.Tipo)
            .Replace("[CLASE]", documento.Clase.ToString())
            .Replace("[SUBCLASE]", documento.SubClase.ToString())
            .Replace("[TIPO_DOCUMENTO]", documento.TipoDocumento ?? string.Empty)
            .Replace("[NOMBRE_ARCHIVO]", documento.NombreArchivo)
            .Replace("[EXTENSION_ARCHIVO]", documento.ExtensionArchivo)
            .Replace("[ARCHIVO]", documento.ArchivoBase64);

        trama = entidadIdLegacy switch
        {
            ConstantesLegacy.Entidad.Finiquito => await EnriquecerFiniquitoAsync(trama, documento, cancellationToken),
            ConstantesLegacy.Entidad.Poliza => await EnriquecerPolizaAsync(trama, documento, cancellationToken),
            ConstantesLegacy.Entidad.PolizaVida => await EnriquecerPolizaVidaAsync(trama, documento, cancellationToken),
            _ => trama
        };

        return await gestorDocumentalSubidaClient.SubirDocumentoAsync(
            credencial.Url ?? string.Empty, credencial.Token ?? string.Empty, credencial.Token2 ?? string.Empty, trama, cancellationToken);
    }

    /// <summary>
    /// Equivalente al bloque <c>if (entidad.Id.Equals(Constantes.Entidad.Finiquito)) { ... }</c>
    /// de <c>Modelos/GestorDocumental.cs</c>, usando <c>modeloConexionExterna.ConsultarDatosFiniquito</c>.
    /// </summary>
    private async Task<string> EnriquecerFiniquitoAsync(string trama, SubirDocumentoGestorDocumentalDto documento, CancellationToken cancellationToken)
    {
        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorConsultaFiniquito, cancellationToken);
        if (credencial is null || string.IsNullOrWhiteSpace(documento.Codigo))
            return trama;

        var finiquito = await consultaCrmClient.ConsultarFiniquitoAsync(
            credencial.Url ?? string.Empty, credencial.Token, credencial.Token2, documento.Codigo, cancellationToken);
        if (finiquito is null)
            return trama;

        var nombreArchivo = $"{documento.Identificacion} - FINIQUITO - {documento.FechaFirma}";

        trama = trama
            .Replace("[SUBTIPO]", finiquito.sub_tipo ?? string.Empty)
            .Replace("[RAMO]", finiquito.ramo ?? string.Empty)
            .Replace("[SUCURSAL]", finiquito.sucursal ?? string.Empty)
            .Replace("[NRORECLAMO]", finiquito.nro_reclamo ?? string.Empty)
            .Replace("[REPORTE]", finiquito.ramo_reporte_anio ?? string.Empty)
            .Replace("[LIQUIDACION]", finiquito.nro_liquidacion ?? string.Empty)
            .Replace(documento.NombreArchivo, nombreArchivo);

        if (finiquito.ramo?.Contains("VEHICULOS") == true)
            trama = trama.Replace("FINIQUITO_FIRMADO_ASEGURADO", "ACTA_DESISTIMIENTO_Y_FINIQUITO");

        return trama;
    }

    /// <summary>
    /// Equivalente al bloque <c>if (entidad.Id.Equals(Constantes.Entidad.Poliza)) { ... }</c>
    /// de <c>Modelos/GestorDocumental.cs</c>, usando <c>modeloConexionExterna.ConsultarDatosPoliza</c>.
    /// </summary>
    private async Task<string> EnriquecerPolizaAsync(string trama, SubirDocumentoGestorDocumentalDto documento, CancellationToken cancellationToken)
    {
        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorConsultaPoliza, cancellationToken);
        if (credencial is null)
            return trama;

        var idpv = documento.Codigo == "1" ? documento.Identificacion : documento.Codigo ?? string.Empty;

        var poliza = await consultaCrmClient.ConsultarPolizaAsync(
            credencial.Url ?? string.Empty, credencial.Token, credencial.Token2, idpv, cancellationToken);
        if (poliza is null)
            return trama;

        var nombreArchivo = $"POLIZA FIRMADA {poliza.Sucursal} {poliza.Ramo} {poliza.NumeroPoliza}-{poliza.NumeroEndoso}";

        return trama
            .Replace("[TIPO_DOC_POLIZA]", poliza.TipoDocumentoPoliza ?? string.Empty)
            .Replace("[SUCURSAL]", poliza.Sucursal ?? string.Empty)
            .Replace("[RAMO]", poliza.Ramo ?? string.Empty)
            .Replace("[NRO_POLIZA]", poliza.NumeroPoliza ?? string.Empty)
            .Replace("[IDPV]", poliza.NumeroIdpv ?? string.Empty)
            .Replace("[ENDOSO]", poliza.NumeroEndoso ?? string.Empty)
            .Replace("[FECHA_EMISION]", poliza.FechaEmision ?? string.Empty)
            .Replace("[CODIGO_CLIENTE]", poliza.CodigoCliente ?? string.Empty)
            .Replace(documento.NombreArchivo, nombreArchivo);
    }

    /// <summary>
    /// Equivalente al bloque <c>if (entidad.Id.Equals(Constantes.Entidad.PolizaVida)) { ... }</c>
    /// de <c>Modelos/GestorDocumental.cs</c>, usando <c>modeloConexionExterna.ConsultarDatosPolizaVida</c>.
    /// </summary>
    private async Task<string> EnriquecerPolizaVidaAsync(string trama, SubirDocumentoGestorDocumentalDto documento, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(documento.Codigo))
            return trama;

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorConsultaPolizaVida, cancellationToken);
        if (credencial is null)
            return trama;

        var poliza = await consultaCrmClient.ConsultarPolizaVidaAsync(
            credencial.Url ?? string.Empty, credencial.Token, credencial.Token2, documento.Codigo, cancellationToken);
        if (poliza is null)
            return trama;

        var nombreArchivo = $"POLIZA {poliza.numeroPoliza} - {FechaEcuador.Ahora:yyyy-MM-dd}";
        var fechaEmisionFormateada = DateTime.TryParse(poliza.fechaEmision, out var fechaEmision) ? fechaEmision.ToString("yyyy-MM-dd") : string.Empty;

        return trama
            .Replace("[IDENTIFICACION_ASEGURADO]", poliza.ciRucAsegurado ?? string.Empty)
            .Replace("[NOMBRE_ASEGURADO]", poliza.nombreAsegurado ?? string.Empty)
            .Replace("[TIPO_ASEGURADO]", ObtenerTipoDocumentoNumerico(poliza.tipoAsegurado).ToString())
            .Replace("[IDENTIFICACION_CONTRATANTE]", poliza.ciRucContratante ?? string.Empty)
            .Replace("[NOMBRE_CONTRATANTE]", poliza.nombreContratante ?? string.Empty)
            .Replace("[TIPO_CONTRATANTE]", ObtenerTipoDocumentoNumerico(poliza.tipoContratante).ToString())
            .Replace("[IDENTIFICACION_BROKER]", poliza.ciRucBroker ?? string.Empty)
            .Replace("[NOMBRE_BROKER]", poliza.nombreBroker ?? string.Empty)
            .Replace("[TIPO_BROKER]", ObtenerTipoDocumentoNumerico(poliza.tipoBroker).ToString())
            .Replace("[CODIGO_RAMO]", poliza.codigoRamo.ToString())
            .Replace("[ENDOSO]", poliza.endoso.ToString())
            .Replace("[ESTADO]", string.IsNullOrEmpty(poliza.estado) ? "1" : poliza.estado)
            .Replace("[ESTADO_POLIZA]", string.IsNullOrEmpty(poliza.estadoPoliza) ? "4" : poliza.estadoPoliza)
            .Replace("[FECHA_EMISION]", fechaEmisionFormateada)
            .Replace("[MOTIVO_MOVIMIENTO]", poliza.motivoMovimiento ?? string.Empty)
            .Replace("[NUMERO_POLIZA]", poliza.numeroPoliza.ToString())
            .Replace("[RAMO]", poliza.ramo ?? string.Empty)
            .Replace("[SUCURSAL]", poliza.sucursal.ToString())
            .Replace("[TIPO_MOVIMIENTO]", poliza.tipoMovimiento ?? string.Empty)
            .Replace("[TIPO_POLIZA]", string.IsNullOrEmpty(poliza.tipoPoliza) ? "1" : poliza.tipoPoliza)
            .Replace(documento.NombreArchivo, nombreArchivo);
    }

    /// <summary>Equivalente a <c>Utilitarios.Validaciones.TipoDocumentoNumericoGestorDocumental</c> del legacy.</summary>
    private static int ObtenerTipoDocumentoNumerico(string? tipoDocumento) => tipoDocumento switch
    {
        "CEDULA" => 10,
        "R.U.C" => 8,
        _ => 3
    };

    public static string ObtenerTipoDocumento(string identificacion) => identificacion.Length switch
    {
        10 => "CEDULA",
        13 => "RUC",
        _ => "PASAPORTE"
    };
}
