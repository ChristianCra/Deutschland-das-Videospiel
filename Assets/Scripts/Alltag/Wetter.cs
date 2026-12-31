using Deutschland.Core;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Wetter und Jahreszeiten: Sonne, Wolken, Regen, Gewitter, Nebel, Schnee und Glatteis.
    /// Das Wetter wechselt zufällig, gewichtet nach Jahreszeit. Regen und Schnee sind Partikel um die Kamera,
    /// Wolken und Nebel dämpfen das Licht aus dem Tag-Nacht-Wechsel. Glatteis macht Autos rutschig.
    /// </summary>
    public class Wetter
    {
        readonly AlltagSystem _sys;
        float _bisWechsel = 60f;
        float _blitzIn = 10f;
        float _blitz;

        ParticleSystem _regen, _schnee;
        Light _sonne;
        float _sonneGesetzt = -1f, _sonneBasis = 1f;
        float _nebelGesetzt = -1f, _nebelBasis = 300f;

        public Wetter(AlltagSystem sys) => _sys = sys;

        public WetterArt Aktuell => _sys.Daten.Wetter(_sys.State.wetter) ?? new WetterArt { id = "sonnig", name = "Sonnig" };

        public bool Glatteis => _sys.State.glatteis;

        /// <summary>Kurz für Meldungen: "Regen, 8 °C".</summary>
        public string Kurzbericht => $"{Aktuell.name}, {Mathf.RoundToInt(_sys.State.temperatur)} °C" + (Glatteis ? ", Glatteis!" : "");

        public bool FesteFallenAus => Aktuell.festeFallenAus;

        public void Aufraeumen()
        {
            Vehicle.Glaette = 0f;
        }

        public void NeuesSpiel()
        {
            var s = _sys.State;
            s.wetter = "sonnig";
            var j = _sys.Jahreszeit;
            s.temperatur = j != null ? (j.tempMin + j.tempMax) * 0.5f : 15f;
            s.glatteis = false;
            _bisWechsel = Random.Range(_sys.Daten.wetter.wechselMin, _sys.Daten.wetter.wechselMax);
        }

        public void Tick(float dt)
        {
            _bisWechsel -= dt;
            if (_bisWechsel <= 0f)
            {
                _bisWechsel = Random.Range(_sys.Daten.wetter.wechselMin, _sys.Daten.wetter.wechselMax);
                Wechseln();
            }
            if (Aktuell.gewitter)
            {
                _blitzIn -= dt;
                if (_blitzIn <= 0f)
                {
                    _blitzIn = Random.Range(6f, 20f);
                    _blitz = 1f;
                    if (Random.value < 0.25f) GameEvents.RaiseToast("Es donnert. Irgendwo zieht ein Rentner den Stecker vom Fernseher.");
                }
            }
            _blitz = Mathf.Max(0f, _blitz - dt * 4f);
            HaltePartikelBeiKamera();
            Vehicle.Glaette = Glatteis ? 1f : Aktuell.niederschlag == "regen" ? 0.25f : Aktuell.niederschlag == "schnee" ? 0.5f : 0f;
        }

        /// <summary>Neues Wetter nach den Gewichten der Jahreszeit.</summary>
        public void Wechseln(string erzwungen = null)
        {
            var s = _sys.State;
            var j = _sys.Jahreszeit;
            string alt = s.wetter;
            s.wetter = erzwungen ?? Ziehe(j);
            var w = Aktuell;
            float basis = j != null ? Random.Range(j.tempMin, j.tempMax) : 15f;
            s.temperatur = basis + w.tempOffset;

            // Glatteis: Frost nach Niederschlag, oder Eisregen.
            var vorher = _sys.Daten.Wetter(alt);
            bool nass = (vorher != null && vorher.niederschlag != "") || w.niederschlag != "";
            s.glatteis = s.temperatur <= _sys.Daten.wetter.glatteisAbGrad && nass;

            if (alt != s.wetter) _sys.Zaehle("wetter_" + s.wetter);
            Anwenden(sofort: false);
        }

        string Ziehe(Jahreszeit j)
        {
            if (j == null || j.wetter.Length == 0) return "sonnig";
            float sum = 0f;
            foreach (var g in j.wetter) sum += Mathf.Max(0f, g.gewicht);
            float x = Random.value * sum;
            foreach (var g in j.wetter)
            {
                x -= Mathf.Max(0f, g.gewicht);
                if (x <= 0f) return g.id;
            }
            return j.wetter[0].id;
        }

        // ---------- Darstellung ----------

        public void Anwenden(bool sofort)
        {
            var w = Aktuell;
            SetzePartikel(ref _regen, w.niederschlag == "regen", w.staerke, false);
            SetzePartikel(ref _schnee, w.niederschlag == "schnee", w.staerke, true);
        }

        void SetzePartikel(ref ParticleSystem ps, bool an, float staerke, bool schnee)
        {
            if (!an)
            {
                if (ps != null) ps.gameObject.SetActive(false);
                return;
            }
            if (ps == null) ps = BauePartikel(schnee);
            ps.gameObject.SetActive(true);
            var em = ps.emission;
            em.rateOverTime = (schnee ? 500f : 1600f) * Mathf.Clamp01(staerke);
            if (!ps.isPlaying) ps.Play();
        }

        static ParticleSystem BauePartikel(bool schnee)
        {
            var go = new GameObject(schnee ? "Schnee" : "Regen");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.maxParticles = schnee ? 3000 : 6000;
            main.startLifetime = schnee ? 6f : 1.1f;
            main.startSpeed = schnee ? 2f : 28f;
            main.startSize = schnee ? 0.18f : 0.06f;
            main.startColor = schnee ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.75f, 0.82f, 0.95f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = schnee ? 0.05f : 0.6f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(70f, 1f, 70f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            if (schnee)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.6f;
                noise.frequency = 0.3f;
            }
            else
            {
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 6f;
            }
            var pr = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Sprites/Default");
            if (shader != null) pr.sharedMaterial = new Material(shader) { color = main.startColor.color };
            return ps;
        }

        void HaltePartikelBeiKamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            // Über dem Spieler, nicht über der Kamera: die Kamera schaut von schräg oben.
            Vector3 p = AlltagSystem.SpielerPosition + Vector3.up * 25f;
            if (_regen != null && _regen.gameObject.activeSelf) _regen.transform.position = p;
            if (_schnee != null && _schnee.gameObject.activeSelf) _schnee.transform.position = p;
        }

        /// <summary>
        /// Nach dem Tag-Nacht-Wechsel: Licht und Sicht dämpfen. Der Tag-Nacht-Wechsel setzt seine Werte
        /// nur ein paar Mal pro Sekunde; wir merken uns, was wir zuletzt gesetzt haben, damit sich nichts aufschaukelt.
        /// </summary>
        public void LateTick()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect) return;
            var w = Aktuell;
            if (_sonne == null) _sonne = RenderSettings.sun;
            if (_sonne != null)
            {
                if (!Mathf.Approximately(_sonne.intensity, _sonneGesetzt)) _sonneBasis = _sonne.intensity;
                float faktor = w.licht + _blitz * 2.5f;
                _sonneGesetzt = _sonneBasis * faktor;
                _sonne.intensity = _sonneGesetzt;
            }
            if (RenderSettings.fog)
            {
                if (!Mathf.Approximately(RenderSettings.fogEndDistance, _nebelGesetzt)) _nebelBasis = RenderSettings.fogEndDistance;
                _nebelGesetzt = Mathf.Max(25f, _nebelBasis * Mathf.Clamp(w.sicht, 0.05f, 1f));
                RenderSettings.fogEndDistance = _nebelGesetzt;
                RenderSettings.fogStartDistance = Mathf.Min(RenderSettings.fogStartDistance, _nebelGesetzt * 0.4f);
            }
        }
    }
}
