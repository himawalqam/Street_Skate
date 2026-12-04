using UnityEditor;

namespace StreetSkate.Editor
{
    internal static class CampaignWebTextures
    {
        internal static bool SetFormat(TextureImporter importer, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings("WebGL");
            if (settings.overridden && settings.format == format && settings.compressionQuality == 100 &&
                !settings.crunchedCompression)
                return false;

            settings.overridden = true;
            settings.format = format;
            settings.compressionQuality = 100;
            settings.crunchedCompression = false;
            importer.SetPlatformTextureSettings(settings);
            return true;
        }
    }
}
