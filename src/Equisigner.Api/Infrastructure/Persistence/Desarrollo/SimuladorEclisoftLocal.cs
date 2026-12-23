using System.Diagnostics;
using System.Net.Sockets;

namespace Equisigner.Infrastructure.Persistence.Desarrollo;

/// <summary>
/// SOLO Development: arranca <c>tools/EclisoftSimulado</c> como proceso hijo de la API para no tener que abrirlo en otra terminal.
/// <see cref="SembradoDesarrollo"/> solo lo invoca si el catálogo de credenciales apunta a localhost. No hace nada si se apunta a un ECLISOFT real (<c>Eclisoft:Urls</c> definidas o <c>BaseUrl</c> no local), si
/// <c>IniciarSimulador</c> es <c>false</c> o si ya hay algo escuchando en el puerto (p. ej. un simulador abierto a mano).
/// Al apagar la API, el simulador se cierra con ella (también si la API se detiene de golpe: el simulador vigila a su proceso padre).
/// </summary>
public static class SimuladorEclisoftLocal
{
    private const string RutaProyecto = "tools/EclisoftSimulado/EclisoftSimulado.csproj";

    /// <summary>Lanza el simulador si corresponde. Nunca lanza excepciones: si falla, avisa y la API continúa.</summary>
    public static void IniciarSiCorresponde(WebApplication app, FirmaLocalOpciones opciones, ILogger logger)
    {
        try
        {
            if (!opciones.Habilitado || !opciones.IniciarSimulador || opciones.Eclisoft.Urls.Count > 0)
                return;

            if (!Uri.TryCreate(opciones.Eclisoft.BaseUrl, UriKind.Absolute, out var url) || !url.IsLoopback)
                return;

            if (PuertoEnUso(url))
            {
                logger.LogInformation("Simulador de Eclisoft: ya hay un servicio escuchando en {Url}; se reutiliza.", url.GetLeftPart(UriPartial.Authority));
                return;
            }

            var proyecto = BuscarProyecto(app.Environment.ContentRootPath);
            if (proyecto is null)
            {
                logger.LogWarning("Simulador de Eclisoft: no se encontró {Ruta}. Inícielo a mano con 'dotnet run --project tools/EclisoftSimulado'.", RutaProyecto);
                return;
            }

            var info = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var argumento in new[] { "run", "--project", proyecto, "--no-launch-profile" })
                info.ArgumentList.Add(argumento);
            info.Environment["ECLISOFT_SIMULADO_URL"] = url.GetLeftPart(UriPartial.Authority);
            info.Environment["ECLISOFT_SIMULADO_USUARIO"] = opciones.Eclisoft.Usuario;
            info.Environment["ECLISOFT_SIMULADO_CONTRASENA"] = opciones.Eclisoft.Contrasena;
            info.Environment["ECLISOFT_SIMULADO_OTP"] = opciones.Eclisoft.Otp;
            info.Environment["ECLISOFT_SIMULADO_PROCESO_PADRE"] = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var proceso = Process.Start(info);
            if (proceso is null)
            {
                logger.LogWarning("Simulador de Eclisoft: no se pudo iniciar el proceso.");
                return;
            }

            // La salida se descarta (hay que leerla para que el proceso no se bloquee); solo se muestran los errores.
            proceso.OutputDataReceived += (_, _) => { };
            proceso.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    logger.LogWarning("Simulador de Eclisoft: {Linea}", e.Data);
            };
            proceso.BeginOutputReadLine();
            proceso.BeginErrorReadLine();

            app.Lifetime.ApplicationStopping.Register(() =>
            {
                try
                {
                    if (!proceso.HasExited)
                        proceso.Kill(entireProcessTree: true);
                }
                catch (Exception)
                {
                    // El proceso ya terminó: nada que cerrar.
                }
            });

            logger.LogInformation("Simulador de Eclisoft: iniciándose en {Url} (tarda unos segundos; se cierra junto con la API).", url.GetLeftPart(UriPartial.Authority));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Simulador de Eclisoft: no se pudo iniciar automáticamente. Inícielo a mano con 'dotnet run --project tools/EclisoftSimulado'.");
        }
    }

    private static bool PuertoEnUso(Uri url)
    {
        try
        {
            using var cliente = new TcpClient();
            return cliente.ConnectAsync(url.Host, url.Port).Wait(TimeSpan.FromMilliseconds(500)) && cliente.Connected;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Sube por las carpetas desde el directorio de la API hasta encontrar <c>tools/EclisoftSimulado</c>.</summary>
    private static string BuscarProyecto(string contentRoot)
    {
        for (var carpeta = new DirectoryInfo(contentRoot); carpeta is not null; carpeta = carpeta.Parent)
        {
            var candidato = Path.Combine(carpeta.FullName, RutaProyecto);
            if (File.Exists(candidato))
                return candidato;
        }
        return null;
    }
}
