using Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

namespace Equisigner.Tests.FirmaMasiva;
public sealed class ValidadorCruceFirmaMasivaPruebas
{
    [Theory]
    [InlineData("juan.perez@gmail.com")]
    [InlineData("juan_perez-1+firma@mail.equisuiza.com.ec")]
    [InlineData("  juan@equisuiza.com  ")]
    public void Validar_CorreosConFormatoCorrecto_DejaLaFilaLista(string correo)
    {
        var fila = Validar(correo, correo);

        Assert.True(fila.Estado == EstadoFilaCarga.Listo, string.Join(" | ", fila.Observaciones));
        Assert.Equal(correo.Trim(), fila.Correo);
        Assert.Equal(correo.Trim(), fila.CorreoCopia);
    }

    [Theory]
    [InlineData("juan@gmail")]
    [InlineData("juan@gmail.c")]
    [InlineData("juan@gmail..com")]
    [InlineData("juan@.com")]
    [InlineData("juan@gmail.com.")]
    [InlineData("juan.@gmail.com")]
    [InlineData("juan..perez@gmail.com")]
    [InlineData("juan perez@gmail.com")]
    [InlineData("juan@@gmail.com")]
    [InlineData("juan.gmail.com")]
    [InlineData("muñoz@gmail.com")]
    [InlineData("a@gmail.com;b@gmail.com")]
    [InlineData("a@gmail.com,b@gmail.com")]
    public void Validar_CorreoConFormatoIncorrecto_MarcaCadaColumna(string correo)
    {
        var porCorreo = Validar(correo, null);
        Assert.Equal(EstadoFilaCarga.DatosInvalidos, porCorreo.Estado);
        Assert.Equal(new[] { "CORREO no tiene un formato válido" }, porCorreo.Observaciones.ToArray());

        var porCopia = Validar("juan@gmail.com", correo);
        Assert.Equal(EstadoFilaCarga.DatosInvalidos, porCopia.Estado);
        Assert.Equal(new[] { $"CORREO_COPIA no tiene un formato válido: {correo}" }, porCopia.Observaciones.ToArray());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Validar_CorreoCopiaVacio_EsOpcional(string correoCopia) =>
        Assert.Equal(EstadoFilaCarga.Listo, Validar("juan@gmail.com", correoCopia).Estado);

    [Fact]
    public void Validar_CorreoVacio_NoDejaLaFilaLista() =>
        Assert.Equal(EstadoFilaCarga.DatosInvalidos, Validar("", null).Estado);

    private static FilaCargaRespuestaDto Validar(string correo, string correoCopia)
    {
        var fila = new FilaExcelCarga { NumeroFila = 2, Identificacion = "0102030405", Nombres = "Juan", Correo = correo, Celular = "0999999999", CorreoCopia = correoCopia };
        return new ValidadorCruceFirmaMasiva().Validar([fila], [new ArchivoPdfEntrada("0102030405.pdf", 1024)]).Filas.Single();
    }
}
