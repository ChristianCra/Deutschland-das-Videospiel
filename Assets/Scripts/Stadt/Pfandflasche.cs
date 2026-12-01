using Deutschland.Core;
using Deutschland.Player;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Leere Pfandflasche am Straßenrand. [E] steckt sie ein, nach respawnSekunden liegt wieder eine da.
    /// Abgeben am Pfandautomaten im Supermarkt (Laden-Aktion "pfand_abgeben").
    /// </summary>
    public class Pfandflasche : Interactable
    {
        string _itemId;
        float _respawn;
        float _wiederDa;
        Renderer _renderer;

        static readonly string[] Sprueche =
        {
            "Pfandflasche eingesteckt. 25 Cent sind 25 Cent.",
            "Eine Flasche! Ein Passant schaut komisch. Der Passant hat keine Flasche.",
            "Eingesammelt. Die Umwelt dankt, das Konto auch. Bald."
        };

        public override string Prompt => "Pfandflasche aufheben";

        public override bool CanInteract => base.CanInteract && Time.time >= _wiederDa;

        public void Init(string itemId, float respawnSekunden)
        {
            _itemId = itemId;
            _respawn = Mathf.Max(10f, respawnSekunden);
            _renderer = GetComponent<Renderer>();
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || !CanInteract) return;
            gm.Inventory.Add(_itemId);
            GameEvents.RaiseToast(Sprueche[Random.Range(0, Sprueche.Length)] + $" ({StadtUtil.Anzahl(_itemId)} im Beutel)");
            _wiederDa = Time.time + _respawn;
            if (_renderer != null) _renderer.enabled = false;
        }

        void Update()
        {
            if (_renderer != null && !_renderer.enabled && Time.time >= _wiederDa) _renderer.enabled = true;
        }
    }
}
