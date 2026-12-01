using System.Text;
using Deutschland.Vehicles.Modell;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Npcs
{
    /// <summary>
    /// Comic-Sprechblase in der Welt: Schrift auf heller Karte mit Tuschrand, schaut immer zur Kamera.
    /// Für Zurufe, die LIVE-Anzeige und den Stream-Chat. Mit dauer &lt;= 0 bleibt sie stehen, bis man sie zerstört.
    /// </summary>
    public class Sprechblase : MonoBehaviour
    {
        Transform _anker;
        float _hoehe, _seitlich;
        float _start, _ende;
        TextMesh _text;
        MeshRenderer _textRenderer;
        Transform _karte, _rand;
        Transform _cam;
        float _groesse = 1f;

        const float Rand = 0.06f;
        const float Polster = 0.14f;

        /// <summary>Blase über einem Objekt zeigen.</summary>
        /// <param name="anker">Folgt diesem Objekt (ohne seine Drehung).</param>
        /// <param name="hoehe">Höhe über dem Anker in Metern.</param>
        /// <param name="dauer">Sekunden, &lt;= 0 = dauerhaft.</param>
        /// <param name="seitlich">Versatz nach rechts aus Kamerasicht, z. B. für den Chat neben dem Kopf.</param>
        public static Sprechblase Zeige(Transform anker, string text, float hoehe, float dauer, Color karte, Color schrift,
            float groesse = 1f, float seitlich = 0f, int zeilenLaenge = 30, TextAnchor ausrichtung = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Sprechblase");
            go.transform.SetParent(anker, false);
            var b = go.AddComponent<Sprechblase>();
            b._anker = anker;
            b._hoehe = hoehe;
            b._seitlich = seitlich;
            b._groesse = groesse;
            b._start = Time.time;
            b._ende = dauer > 0f ? Time.time + dauer : float.MaxValue;
            b.Bauen(karte, schrift, ausrichtung);
            b.SetzeText(text, zeilenLaenge);
            b.LateUpdate();
            return b;
        }

        void Bauen(Color karte, Color schrift, TextAnchor ausrichtung)
        {
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(transform, false);
            _text = textGo.AddComponent<TextMesh>();
            _text.font = Fahrzeugmodelle.ComicFont;
            _textRenderer = textGo.GetComponent<MeshRenderer>();
            _textRenderer.sharedMaterial = Fahrzeugmodelle.SchriftMaterial(_text.font);
            _textRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _text.color = schrift;
            _text.anchor = ausrichtung;
            _text.alignment = ausrichtung == TextAnchor.MiddleLeft || ausrichtung == TextAnchor.UpperLeft || ausrichtung == TextAnchor.LowerLeft
                ? TextAlignment.Left : TextAlignment.Center;
            _text.fontSize = 64;
            _text.characterSize = 0.035f;

            // Quad zeigt seine Vorderseite in -Z, also zur Kamera. Karte und Rand liegen knapp dahinter.
            _karte = Flaeche("Karte", karte, 0.02f);
            _rand = Flaeche("Tuschrand", new Color(0.08f, 0.07f, 0.06f), 0.04f);
        }

        Transform Flaeche(string name, Color farbe, float tiefe)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.localPosition = new Vector3(0f, 0f, tiefe);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = WorldMaterials.Get(farbe);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q.transform;
        }

        public void SetzeText(string text, int zeilenLaenge = 30)
        {
            if (_text == null) return;
            _text.text = Umbrechen(text ?? "", zeilenLaenge);
        }

        public void SetzeFarben(Color karte, Color schrift)
        {
            if (_text != null) _text.color = schrift;
            if (_karte != null) _karte.GetComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(karte);
        }

        /// <summary>Blase vorzeitig ausblenden (mit kurzem Zusammenschnurren).</summary>
        public void Schliessen()
        {
            _ende = Mathf.Min(_ende, Time.time + 0.2f);
        }

        void LateUpdate()
        {
            if (_anker == null)
            {
                Destroy(gameObject);
                return;
            }
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;

            Vector3 pos = _anker.position + Vector3.up * _hoehe;
            if (_cam != null)
            {
                if (Mathf.Abs(_seitlich) > 0.001f) pos += _cam.right * _seitlich;
                transform.rotation = Quaternion.LookRotation(pos - _cam.position);
            }
            transform.position = pos;

            // Karte an die Textgröße anpassen.
            var b = _textRenderer.localBounds;
            Vector2 groesse = new Vector2(b.size.x + Polster * 2f, b.size.y + Polster * 2f);
            Vector3 mitte = new Vector3(b.center.x, b.center.y, 0f);
            _karte.localPosition = new Vector3(mitte.x, mitte.y, 0.02f);
            _karte.localScale = new Vector3(groesse.x, groesse.y, 1f);
            _rand.localPosition = new Vector3(mitte.x, mitte.y, 0.04f);
            _rand.localScale = new Vector3(groesse.x + Rand * 2f, groesse.y + Rand * 2f, 1f);

            // Aufploppen und Zusammenschnurren.
            float t = Time.time;
            float s = Mathf.Min(Mathf.Clamp01((t - _start) / 0.15f), Mathf.Clamp01((_ende - t) / 0.2f));
            s = s < 1f ? Mathf.SmoothStep(0f, 1f, s) * 1.08f : 1f;
            transform.localScale = Vector3.one * (_groesse * Mathf.Max(0.001f, s));
            if (t >= _ende) Destroy(gameObject);
        }

        /// <summary>Bricht an Leerzeichen um, damit die Blase nicht endlos breit wird. Vorhandene Zeilenumbrüche bleiben.</summary>
        public static string Umbrechen(string text, int max)
        {
            if (max <= 0) return text;
            var sb = new StringBuilder();
            foreach (var zeile in text.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                int laenge = 0;
                foreach (var wort in zeile.Split(' '))
                {
                    if (laenge > 0 && laenge + 1 + wort.Length > max)
                    {
                        sb.Append('\n');
                        laenge = 0;
                    }
                    else if (laenge > 0)
                    {
                        sb.Append(' ');
                        laenge++;
                    }
                    sb.Append(wort);
                    laenge += wort.Length;
                }
            }
            return sb.ToString();
        }
    }
}
