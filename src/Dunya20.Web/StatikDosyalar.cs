using Microsoft.AspNetCore.StaticFiles;

namespace Dunya20.Web;

/// <summary>.NET, tanımadığı uzantıyı 404 ile reddeder; 3B modeller (.glb) için tür bildirilmelidir.</summary>
public static class StatikDosyalar
{
    public static FileExtensionContentTypeProvider Saglayici { get; } = Olustur();

    static FileExtensionContentTypeProvider Olustur()
    {
        var p = new FileExtensionContentTypeProvider();
        p.Mappings[".glb"] = "model/gltf-binary";
        p.Mappings[".gltf"] = "model/gltf+json";
        p.Mappings[".hdr"] = "application/octet-stream";   // gökyüzü ışığı (HDRI); tanımsız uzantı 404 verirdi
        return p;
    }
}
