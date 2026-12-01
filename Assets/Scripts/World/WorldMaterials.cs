using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Gemeinsame Materialien, damit nicht jedes Haus ein eigenes bekommt:
    /// matte Farben, Fassaden mit Fenstern, Leuchtteile (Laternen, Scheinwerfer) und Wasser.
    /// Leuchtende Materialien werden über <see cref="SetNight"/> mit der Tageszeit gedimmt.
    ///
    /// Vorlage: Resources/Grafik/Welt.mat, falls vorhanden (legt "Prototyp-Szene bauen" an,
    /// damit die Leucht-Variante des Shaders im Build landet). Sonst das Standardmaterial der Grundformen.
    /// </summary>
    public static class WorldMaterials
    {
        static readonly Dictionary<Color, Material> _plain = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Material> _facades = new Dictionary<string, Material>();
        static readonly Dictionary<Color, Material> _glow = new Dictionary<Color, Material>();
        /// <summary>Leuchtende Materialien und ihre volle Leuchtfarbe bei Nacht.</summary>
        static readonly List<(Material mat, Color full, bool alwaysOn)> _emissive = new List<(Material, Color, bool)>();
        static Material _template;
        static Mesh _cube;
        static float _night;

        public static float Night => _night;

        public static Mesh CubeMesh
        {
            get
            {
                if (_cube == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _cube = go.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(go);
                }
                return _cube;
            }
        }

        static Mesh _sphere;

        public static Mesh SphereMesh
        {
            get
            {
                if (_sphere == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    _sphere = go.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(go);
                }
                return _sphere;
            }
        }

        static Material Template
        {
            get
            {
                if (_template != null) return _template;
                _template = Resources.Load<Material>("Grafik/Welt");
                if (_template == null)
                {
                    // Das Standardmaterial der Grundformen nutzt den Shader der aktiven Render-Pipeline.
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _template = go.GetComponent<Renderer>().sharedMaterial;
                    Object.Destroy(go);
                }
                return _template;
            }
        }

        static Material NewMaterial(string name, Color color, float smoothness = 0.08f)
        {
            var m = new Material(Template) { name = name, color = color };
            m.mainTexture = null;
            m.DisableKeyword("_EMISSION");
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>Matte Farbe ohne Textur.</summary>
        public static Material Get(Color color)
        {
            if (_plain.TryGetValue(color, out var m) && m != null) return m;
            m = NewMaterial("Welt " + ColorUtility.ToHtmlStringRGB(color), color);
            _plain[color] = m;
            return m;
        }

        static readonly Dictionary<string, Material> _lack = new Dictionary<string, Material>();

        /// <summary>Glänzende Farbe, z. B. Autolack, Chrom und Scheiben. glanz 0 = matt, 1 = Spiegel.</summary>
        public static Material Lack(Color color, float glanz = 0.55f)
        {
            string key = ColorUtility.ToHtmlStringRGBA(color) + "|" + Mathf.RoundToInt(glanz * 100f);
            if (_lack.TryGetValue(key, out var m) && m != null) return m;
            m = NewMaterial("Lack " + key, color, glanz);
            _lack[key] = m;
            return m;
        }

        /// <summary>Fassade mit Fensterraster, eingefärbt mit der Wandfarbe. Fenster leuchten nachts.</summary>
        public static Material Facade(string type, Color color)
        {
            string key = (type ?? "") + "|" + ColorUtility.ToHtmlStringRGB(color);
            if (_facades.TryGetValue(key, out var m) && m != null) return m;
            var f = FacadeTextures.Get(type);
            m = NewMaterial("Fassade " + key, color, 0.12f);
            m.mainTexture = f.albedo;
            // Die UVs der Wände sind schon in Textur-Kacheln umgerechnet, also keine Skalierung hier.
            EnableEmission(m, f.emission);
            _facades[key] = m;
            Register(m, new Color(1.4f, 1.25f, 1f), false);
            return m;
        }

        /// <summary>Selbstleuchtend: Laternenkopf, Scheinwerfer. alwaysOn = auch tagsüber etwas Glanz.</summary>
        public static Material Glow(Color baseColor, Color light, bool alwaysOn = false)
        {
            if (_glow.TryGetValue(light, out var m) && m != null) return m;
            m = NewMaterial("Leuchte " + ColorUtility.ToHtmlStringRGB(light), baseColor, 0.4f);
            EnableEmission(m, null);
            _glow[light] = m;
            Register(m, light, alwaysOn);
            return m;
        }

        /// <summary>Wasser: glänzend, mit Wellentextur. Jede Wasserfläche bekommt ihr eigenes Material zum Animieren.</summary>
        public static Material Water(Color color)
        {
            var m = NewMaterial("Wasser", color, 0.9f);
            m.mainTexture = FacadeTextures.Water();
            return m;
        }

        static void EnableEmission(Material m, Texture emissionMap)
        {
            if (m.HasProperty("_EmissionMap") && emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        static void Register(Material m, Color full, bool alwaysOn)
        {
            _emissive.Add((m, full, alwaysOn));
            Apply(m, full, alwaysOn, _night);
        }

        static void Apply(Material m, Color full, bool alwaysOn, float night)
        {
            float k = alwaysOn ? Mathf.Lerp(0.35f, 1f, night) : night;
            var c = full * k;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
        }

        /// <summary>0 = Tag (aus), 1 = Nacht (an). Wird vom Tag-Nacht-Wechsel gesetzt.</summary>
        public static void SetNight(float night)
        {
            night = Mathf.Clamp01(night);
            if (Mathf.Abs(night - _night) < 0.01f) return;
            _night = night;
            for (int i = _emissive.Count - 1; i >= 0; i--)
            {
                var e = _emissive[i];
                if (e.mat == null) { _emissive.RemoveAt(i); continue; }
                Apply(e.mat, e.full, e.alwaysOn, night);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _plain.Clear();
            _facades.Clear();
            _glow.Clear();
            _emissive.Clear();
            _template = null;
            _cube = null;
            _sphere = null;
            _night = 0f;
        }
    }
}
