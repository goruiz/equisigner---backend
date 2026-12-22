using System.Text;
using Equisigner.Features.Firmas.Solicitud.Crear;

namespace Equisigner.Tests.Firmas;

/// <summary>Valida la lectura real de PDF (PDFsharp) usada al crear solicitudes.</summary>
public class ValidacionPdfPruebas
{
    /// <summary>PDF mínimo de una página en blanco, con tabla xref correcta.</summary>
    private static byte[] PdfMinimo()
    {
        var cuerpo = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        void Objeto(string contenido)
        {
            offsets.Add(cuerpo.Length);
            cuerpo.Append(contenido);
        }

        Objeto("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Objeto("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        Objeto("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] >>\nendobj\n");

        var inicioXref = cuerpo.Length;
        cuerpo.Append("xref\n0 4\n0000000000 65535 f \n");
        foreach (var offset in offsets)
            cuerpo.Append($"{offset:D10} 00000 n \n");
        cuerpo.Append($"trailer\n<< /Size 4 /Root 1 0 R >>\nstartxref\n{inicioXref}\n%%EOF\n");

        return Encoding.ASCII.GetBytes(cuerpo.ToString());
    }

    [Fact]
    public void EsPdfValido_PdfCorrecto_DevuelveTrue()
        => Assert.True(CrearSolicitudValidador.EsPdfValido(PdfMinimo()));

    [Fact]
    public void EsPdfValido_BytesQueNoSonPdf_DevuelveFalse()
        => Assert.False(CrearSolicitudValidador.EsPdfValido(Encoding.ASCII.GetBytes("esto no es un pdf")));

    [Fact]
    public void EsPdfValido_PdfSinTablaXref_DevuelveFalseSinLanzar()
        => Assert.False(CrearSolicitudValidador.EsPdfValido(Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< /Root 1 0 R >>\n%%EOF\n")));

    [Fact]
    public void EsPdfValido_Vacio_DevuelveFalse()
        => Assert.False(CrearSolicitudValidador.EsPdfValido([]));
}
