using Deutschland.Player;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Basis für alles, womit der Spieler per E interagieren kann.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>Text im Hinweis unten am Bildschirm, z. B. "Sprechen mit Tassenbaron".</summary>
        public abstract string Prompt { get; }

        public virtual bool CanInteract => isActiveAndEnabled;

        public abstract void Interact(PlayerInteractor player);
    }
}
