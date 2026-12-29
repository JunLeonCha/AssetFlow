namespace AssetFlow.Application.Common.Ports;

/// <summary>Génère une image QR au format SVG pour un contenu donné (lien vers une fiche, par exemple).</summary>
public interface IQrCodeRenderer
{
    string RenderSvg(string content);
}
