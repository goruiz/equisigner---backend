using Equisigner.Features.Firmas.Solicitud.Crear;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudesMasivas;

/// <summary>Resultado individual de una solicitud del lote (equivalente a <c>ResultadoGenerarMasivo</c> del legacy).</summary>
public class CrearSolicitudesMasivasItemResultadoDto
{
    public string? Identificacion { get; set; }
    public bool Exitoso { get; set; }
    public CrearSolicitudRespuestaDto? Solicitud { get; set; }
    public string? Mensaje { get; set; }
}

/// <summary>Resultado consolidado del lote.</summary>
public class CrearSolicitudesMasivasRespuestaDto
{
    public int Exitosos { get; set; }
    public int Fallidos { get; set; }
    public List<CrearSolicitudesMasivasItemResultadoDto> Resultados { get; set; } = [];
}
