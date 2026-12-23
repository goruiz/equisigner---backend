namespace Equisigner.Tests.Infra;

/// <summary><see cref="IHttpClientFactory"/> que entrega clientes respaldados por un manejador en memoria.</summary>
public sealed class FabricaHttpFalsa(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : IHttpClientFactory
{
    public List<string> Peticiones { get; } = [];

    public HttpClient CreateClient(string name) => new(new Manejador(this, responder), disposeHandler: true);

    private sealed class Manejador(FabricaHttpFalsa fabrica, Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancellationToken)
        {
            fabrica.Peticiones.Add($"{peticion.Method} {peticion.RequestUri}");
            return responder(peticion);
        }
    }
}
