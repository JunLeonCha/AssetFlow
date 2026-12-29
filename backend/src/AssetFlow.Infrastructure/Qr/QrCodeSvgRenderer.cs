using AssetFlow.Application.Common.Ports;
using QRCoder;

namespace AssetFlow.Infrastructure.Qr;

/// <summary>QR code en SVG, généré localement : aucun service externe n'est sollicité.</summary>
internal sealed class QrCodeSvgRenderer : IQrCodeRenderer
{
    private const int PixelsPerModule = 8;

    public string RenderSvg(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);

        return new SvgQRCode(data).GetGraphic(PixelsPerModule);
    }
}
