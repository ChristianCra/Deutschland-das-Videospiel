using Deutschland.Data;
using Deutschland.Vehicles.Modell;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Verwendet das normale Automodell für die statischen Quest-Falschparker.</summary>
    public sealed class ParkedCarAppearance : MonoBehaviour
    {
        public string vehicleId = "kleinwagen";

        void Start()
        {
            var body = transform.Find("Karosserie");
            var cabin = transform.Find("Kabine");
            if (body == null || cabin == null) return;

            var bodyRenderer = body.GetComponent<Renderer>();
            var cabinRenderer = cabin.GetComponent<Renderer>();
            var size = body.localScale;
            var data = new VehicleData { id = vehicleId, laenge = size.x, breite = size.z, hoehe = 1.52f };
            var model = Fahrzeugmodelle.Modell(data, bodyRenderer.sharedMaterial.color);
            var stand = new GameObject("Fahrzeugansicht").transform;
            stand.SetParent(transform, false);
            stand.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var visible = Fahrzeugmodelle.Aufstellen(model, stand, Fahrzeugmodelle.Kennzeichen(data, transform.position.ToString("F0")), "");
            bodyRenderer.enabled = false;
            cabinRenderer.enabled = false;
            if (TryGetComponent<WorldInteractable>(out var interactable)) interactable.markRenderer = visible.Karosserie;
        }
    }
}
