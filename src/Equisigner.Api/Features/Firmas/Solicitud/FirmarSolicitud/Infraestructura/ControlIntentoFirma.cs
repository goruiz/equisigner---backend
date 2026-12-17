using System.Data;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>Coordina firmas entre instancias y conserva los intentos con resultado incierto.</summary>
public sealed class ControlIntentoFirma : IAsyncDisposable
{
    private readonly BddEquisignerContext contextoBloqueo;
    private readonly string recurso;

    private ControlIntentoFirma(BddEquisignerContext contextoBloqueo, string recurso)
    {
        this.contextoBloqueo = contextoBloqueo;
        this.recurso = recurso;
    }

    /// <summary>Adquiere un bloqueo de sesion sin mantener una transaccion durante llamadas HTTP.</summary>
    public static async Task<ControlIntentoFirma> AdquirirAsync(IFabricaContextoBaseDatos fabrica, string tipo, Guid guidOrigen, CancellationToken cancellationToken)
    {
        var contexto = await fabrica.CrearDbContextEquisignerAsync();
        var recurso = $"Equisigner:Firma:{tipo}:{guidOrigen:D}";
        try
        {
            await contexto.Database.OpenConnectionAsync(cancellationToken);
            await using var comando = contexto.Database.GetDbConnection().CreateCommand();
            comando.CommandText = "DECLARE @resultado int; EXEC @resultado = sys.sp_getapplock @Resource = @recurso, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @resultado;";
            var parametro = comando.CreateParameter();
            parametro.ParameterName = "@recurso";
            parametro.Value = recurso;
            comando.Parameters.Add(parametro);
            var resultado = Convert.ToInt32(await comando.ExecuteScalarAsync(cancellationToken));
            if (resultado == -1)
                throw new FirmaEnCursoException("La firma ya se encuentra en proceso; intente nuevamente.");
            if (resultado < 0)
                throw new InvalidOperationException($"No se pudo adquirir el bloqueo de firma SQL Server (codigo {resultado}).");
            return new ControlIntentoFirma(contexto, recurso);
        }
        catch
        {
            await contexto.DisposeAsync();
            throw;
        }
    }

    /// <summary>Impide repetir una operacion externa cuya finalizacion no puede comprobarse.</summary>
    public static async Task<IntentoFirmaEntidad?> VerificarAsync(BddEquisignerContext dbContext, string tipo, Guid guidOrigen, Guid? resultadoId, CancellationToken cancellationToken)
    {
        var intento = await dbContext.IntentosFirma.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Tipo == tipo && i.GuidOrigen == guidOrigen, cancellationToken);
        if (intento is not null && (resultadoId is null || intento.ResultadoId != resultadoId || intento.FechaFinalizacion is null))
            throw new ReglaNegocioException("Existe un intento de firma sin resultado local verificable; requiere conciliacion manual antes de reintentar.");
        return intento;
    }

    /// <summary>Comprueba el identificador y el numero de documentos de un resultado controlado.</summary>
    public static void VerificarResultado(IntentoFirmaEntidad? intento, string? signUuid, string? docId, int cantidadDocumentos)
    {
        if (intento is null)
            return;

        List<string>? ids;
        try
        {
            ids = System.Text.Json.JsonSerializer.Deserialize<List<string>>(docId ?? string.Empty);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new ReglaNegocioException("Los identificadores de documentos firmados son invalidos; requiere conciliacion manual.");
        }

        if (string.IsNullOrWhiteSpace(signUuid) || intento.SignUuid != signUuid || ids is null ||
            ids.Count == 0 || ids.Count != cantidadDocumentos || ids.Any(string.IsNullOrWhiteSpace) ||
            ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
            throw new ReglaNegocioException("El resultado de firma no coincide con el intento o sus documentos; requiere conciliacion manual.");
    }

    /// <summary>Registra el intento antes del primer efecto externo irreversible.</summary>
    public static async Task<IntentoFirmaEntidad> IniciarAsync(BddEquisignerContext dbContext, string tipo, Guid guidOrigen, Guid contextoId, string identificacion, CancellationToken cancellationToken)
    {
        var intento = new IntentoFirmaEntidad
        {
            Id = Guid.NewGuid(), Tipo = tipo, GuidOrigen = guidOrigen, ContextoId = contextoId,
            Identificacion = identificacion, FechaInicio = FechaEcuador.Ahora
        };
        dbContext.IntentosFirma.Add(intento);
        await dbContext.SaveChangesAsync(cancellationToken);
        return intento;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (contextoBloqueo.Database.GetDbConnection().State == ConnectionState.Open)
            {
                await using var comando = contextoBloqueo.Database.GetDbConnection().CreateCommand();
                comando.CommandText = "DECLARE @resultado int; EXEC @resultado = sys.sp_releaseapplock @Resource = @recurso, @LockOwner = 'Session'; SELECT @resultado;";
                var parametro = comando.CreateParameter();
                parametro.ParameterName = "@recurso";
                parametro.Value = recurso;
                comando.Parameters.Add(parametro);
                var resultado = Convert.ToInt32(await comando.ExecuteScalarAsync());
                if (resultado < 0)
                    throw new InvalidOperationException($"No se pudo liberar el bloqueo de firma SQL Server (codigo {resultado}).");
            }
        }
        finally
        {
            await contextoBloqueo.DisposeAsync();
        }
    }
}
