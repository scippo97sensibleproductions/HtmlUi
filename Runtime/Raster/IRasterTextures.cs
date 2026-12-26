#nullable enable
namespace HtmlUi.Raster;

/// <summary>Supplies batch textures to the rasteriser without tying it to a file system or atlas implementation.</summary>
public interface IRasterTextures
{
    bool TryGet(in HtmlUi.Paint.TextureRef texture, out RasterTexture result);
}
