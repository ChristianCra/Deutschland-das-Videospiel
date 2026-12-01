using UnityEditor;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Cover und Menü-Hintergrund (Resources/Grafik/Cover.png, MenuHintergrund.jpg) als UI-Sprite importieren,
    /// ohne Mipmaps und ohne Zwang auf Zweierpotenzen, damit nichts verzerrt oder matschig wird.
    /// Außerdem den Startbildschirm (Splash) auf das Cover stellen. ProjectSettings liegen nicht im Repo,
    /// deshalb passiert das beim Öffnen des Projekts, wie beim Spielnamen.
    /// </summary>
    class CoverGrafikImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Grafik/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.alphaIsTransparency = false;
        }
    }

    [InitializeOnLoad]
    static class CoverSplash
    {
        const string CoverPfad = "Assets/Resources/Grafik/Cover.png";
        const string HintergrundPfad = "Assets/Resources/Grafik/MenuHintergrund.jpg";

        static CoverSplash()
        {
            // Erst nach dem Import laufen lassen, sonst sind die Sprites beim allerersten Öffnen noch nicht da.
            EditorApplication.delayCall += Einrichten;
        }

        static void Einrichten()
        {
            var cover = AssetDatabase.LoadAssetAtPath<Sprite>(CoverPfad);
            var hintergrund = AssetDatabase.LoadAssetAtPath<Sprite>(HintergrundPfad);
            if (cover == null || hintergrund == null) return;

            if (PlayerSettings.SplashScreen.background != hintergrund)
                PlayerSettings.SplashScreen.background = hintergrund;
            if (PlayerSettings.SplashScreen.backgroundPortrait != cover)
                PlayerSettings.SplashScreen.backgroundPortrait = cover;

            var logos = PlayerSettings.SplashScreen.logos;
            bool hatCover = false;
            if (logos != null)
                foreach (var l in logos)
                    if (l.logo == cover) hatCover = true;
            if (!hatCover)
            {
                PlayerSettings.SplashScreen.show = true;
                PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2.5f, cover) };
            }
        }
    }
}
