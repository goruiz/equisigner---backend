using System.Net;
using System.Text.Json;
using Equisigner.Core.Excepciones;

namespace Equisigner.Core.Middleware;

/// <summary>
/// Middleware centralizado de manejo de excepciones.
/// Captura las excepciones de dominio y las traduce a respuestas HTTP con el cuerpo <c>{ mensaje, errores? }</c>.
/// Debe registrarse como el <strong>primer middleware</strong> del pipeline en <c>Program.cs</c>.
/// </summary>
public class ManejadorErroresMiddleware(RequestDelegate siguiente, ILogger<ManejadorErroresMiddleware> logger)
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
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
