using System.Net;
using System.Text.Json;
using Equisigner.Core.Excepciones;

namespace Equisigner.Core.Middleware;

/// <summary>
/// Middleware centralizado de manejo de excepciones.
/// Captura las excepciones de dominio y las traduce a respuestas HTTP con el cuerpo <c>{ mensaje, errores? }</c>.
/// Debe registrarse como el <strong>primer middleware</strong> del pipeline en <c>Program.cs</c>.
/// </summary>
public class ManejadorErroresMiddleware(RequestDelegate siguiente, ILogger<ManejadorErroresMiddleware> logger, IHostEnvironment? entorno = null)
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await siguiente(contexto);
        }
        catch (Exception excepcion)
        {
            // Si la respuesta ya comenzó no se puede reescribir: se deja que el servidor cierre la conexión.
            if (contexto.Response.HasStarted)
            {
                logger.LogError(excepcion, "Error después de iniciar la respuesta: {Mensaje}", excepcion.Message);
                throw;
            }

            await ManejarExcepcionAsync(contexto, excepcion);
        }
    }

    private async Task ManejarExcepcionAsync(HttpContext contexto, Exception excepcion)
    {
        var respuesta = contexto.Response;
        respuesta.ContentType = "application/json";

        object cuerpo;

        switch (excepcion)
        {
            case FirmaEnCursoException ex:
                respuesta.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
                cuerpo = new { mensaje = ex.Message };
                break;

            case EclisoftNoDisponibleException ex:
                // El detalle técnico (paso, URL, motivo) siempre va al log; en la respuesta solo se muestra en Development.
                logger.LogError(ex.InnerException, "ECLISOFT no disponible: {Detalle}", ex.Detalle);
                respuesta.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
                cuerpo = entorno?.IsDevelopment() == true ? new { mensaje = ex.Message, detalle = ex.Detalle } : new { mensaje = ex.Message, detalle = (string?)null };
                break;

            case ValidacionAppException ex:
                respuesta.StatusCode = (int)HttpStatusCode.BadRequest;
                cuerpo = new { mensaje = ex.Message, errores = ex.Errores };
                break;

            case ReglaNegocioException ex:
                respuesta.StatusCode = (int)HttpStatusCode.BadRequest;
                cuerpo = new { mensaje = ex.Message };
                break;

            case NotFoundAppException ex:
                respuesta.StatusCode = (int)HttpStatusCode.NotFound;
                cuerpo = new { mensaje = ex.Message };
                break;

            case BadHttpRequestException:
                respuesta.StatusCode = (int)HttpStatusCode.BadRequest;
                cuerpo = new { mensaje = "El cuerpo o los parámetros de la solicitud no son válidos." };
                break;

            case KeyNotFoundException ex:
                respuesta.StatusCode = (int)HttpStatusCode.NotFound;
                cuerpo = new { mensaje = ex.Message };
                break;

            default:
                logger.LogError(excepcion, "Error no controlado: {Mensaje}", excepcion.Message);
                respuesta.StatusCode = (int)HttpStatusCode.InternalServerError;
                cuerpo = new { mensaje = "Ocurrió un error interno en el servidor." };
                break;
        }

        var resultado = JsonSerializer.Serialize(cuerpo, OpcionesJson);
        await respuesta.WriteAsync(resultado);
    }
}
