using UnityEditor;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Setzt den Spielnamen in den Player Settings (Fenstertitel, Build-Name, Steam).
    /// ProjectSettings liegen nicht im Repo, deshalb passiert das beim Öffnen des Projekts.
    /// </summary>
    [InitializeOnLoad]
    static class SpielName
    {
        public const string Name = "Deutschland - Meme World";

        static SpielName()
        {
            if (PlayerSettings.productName != Name)
                PlayerSettings.productName = Name;
        }
    }
}
