using QRCoder;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>
/// Genera la imagen QR de firma, equivalente a Utilitarios/GenerarQR.Generar del legacy Equisigner.
/// </summary>
public static class GenerarQrUtilitario
{
    public static byte[] Generar(string texto)
    {
        using var generadorQr = new QRCodeGenerator();
        using var datosQr = generadorQr.CreateQrCode(texto, QRCodeGenerator.ECCLevel.Q);
        var qrPng = new PngByteQRCode(datosQr);
        return qrPng.GetGraphic(60);
    }
}
