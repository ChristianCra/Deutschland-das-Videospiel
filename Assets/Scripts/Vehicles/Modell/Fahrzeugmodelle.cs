using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>
    /// Baut und stellt die Fahrzeugmodelle auf: Modell aus <see cref="AutoDesigns"/> (einmal pro Typ und Lack),
    /// dazu pro Auto Räder, Lichter, Kennzeichen, Aufkleber und die Comic-Kontur.
    /// </summary>
    public static class Fahrzeugmodelle
    {
        static readonly Dictionary<string, AutoModell> _cache = new Dictionary<string, AutoModell>();
        static Material _kontur;
        static bool _konturGeprueft;
        static Font _comicFont;
        static Font _standardFont;

        /// <summary>Lackfarben für den Verkehr, damit nicht jeder Kleinwagen gleich aussieht. Kräftig wie im Bilderbuch.</summary>
        static readonly string[] Lackpalette =
        {
            "#D9473F", "#2F7FD6", "#F2B632", "#4BAA5E", "#F07F2E", "#7A5CC7",
            "#EDEDE6", "#3B3F47", "#8FC7E8", "#C93C7B", "#9C6B3F", "#A7B0B8"
        };

        /// <summary>Typen mit fester Farbe: Polizei, Taxi, Mr. Geils Mastang, Lieferdienst, Traktor.</summary>
        static readonly HashSet<string> FesteFarbe = new HashSet<string> { "polizei", "taxi", "mastang", "lieferwagen", "traktor" };

        static readonly string[] Kreise =
        {
            "B", "M", "HH", "K", "F", "S", "D", "DO", "E", "L", "H", "HB", "N", "BI", "MS", "KA", "WÜ", "GE", "OF", "PF",
            "HD", "RE", "BO", "AC", "KS", "OS", "UL", "WI", "MZ", "SB", "ROW", "WAF", "LIP", "HSK"
        };

        /// <summary>Meme-Kennzeichen, die ab und zu im Verkehr auftauchen.</summary>
        static readonly string[] MemeKennzeichen =
        {
            "BI-ER 23", "PF-AND 25", "WÜ-RST 99", "K-ÄS 77", "D-ÖNER 3", "M-ÜDE 42", "SO-FA 8", "GE-IZ 10",
            "HB-RÖT 3", "BO-NUS 1", "LA-NG 66", "KA-FFE 4", "S-PÄTI 24", "HH-UNGR 1", "MA-HLZT 12", "AB-GAS 0"
        };

        /// <summary>Heckaufkleber. Echte Klassiker von deutschen Autobahnen.</summary>
        static readonly string[] Aufkleber =
        {
            "Ich bremse auch für Tiere",
            "Ich fahre so, wie du parkst",
            "Baby an Bord",
            "Abstand halten! Ich bin's nicht schuld",
            "Mein anderes Auto ist auch kaputt",
            "Hupen zwecklos – Fahrer träumt vom Feierabend",
            "Lieber 'n Bauch vom Saufen als 'n Buckel vom Arbeiten",
            "Ostsee-Fan",
            "Bitte nicht schubsen, ich hab Pfandflaschen dabei",
            "Fährt auch ohne Navi in den Graben",
            "Sylt? Nein danke. Balkonien!",
            "Nur noch 1 Jahr bis zur Rente"
        };

        public static Font ComicFont
        {
            get
            {
                if (_comicFont == null) _comicFont = Resources.Load<Font>("Grafik/Schrift");
                return _comicFont != null ? _comicFont : StandardFont;
            }
        }

        public static Font StandardFont
        {
            get
            {
                if (_standardFont == null) _standardFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _standardFont;
            }
        }

        static readonly Dictionary<Font, Material> _schriftMaterial = new Dictionary<Font, Material>();
        static Shader _schriftShader;
        static bool _schriftGeprueft;

        /// <summary>
        /// Material für TextMesh auf Autos, mit Tiefentest (Shader Resources/Grafik/Schrift3D).
        /// Fällt auf das Font-Material zurück, wenn der Shader fehlt.
        /// </summary>
        public static Material SchriftMaterial(Font font)
        {
            if (font == null) return null;
            if (!_schriftGeprueft)
            {
                _schriftGeprueft = true;
                _schriftShader = Resources.Load<Shader>("Grafik/Schrift3D");
                if (_schriftShader == null) _schriftShader = Shader.Find("Hidden/Deutschland/Schrift3D");
                if (_schriftShader != null && !_schriftShader.isSupported) _schriftShader = null;
                if (_schriftShader == null) Debug.LogWarning("[Fahrzeuge] Shader Hidden/Deutschland/Schrift3D fehlt, Autoschrift ohne Tiefentest.");
                else Font.textureRebuilt += SchriftTexturNeu;
            }
            if (_schriftShader == null) return font.material;
            if (_schriftMaterial.TryGetValue(font, out var m) && m != null) return m;
            m = new Material(_schriftShader) { name = "Autoschrift " + font.name, mainTexture = font.material.mainTexture };
            _schriftMaterial[font] = m;
            return m;
        }

        /// <summary>Dynamische Fonts bauen ihre Textur neu, wenn neue Zeichen dazukommen.</summary>
        static void SchriftTexturNeu(Font font)
        {
            if (font != null && _schriftMaterial.TryGetValue(font, out var m) && m != null) m.mainTexture = font.material.mainTexture;
        }

        /// <summary>Schwarze Comic-Konturlinie (Shader Resources/Grafik/Kontur). null, wenn der Shader fehlt.</summary>
        public static Material Kontur
        {
            get
            {
                if (_konturGeprueft) return _kontur;
                _konturGeprueft = true;
                var shader = Resources.Load<Shader>("Grafik/Kontur");
                if (shader == null) shader = Shader.Find("Hidden/Deutschland/Kontur");
                if (shader == null || !shader.isSupported)
                {
                    Debug.LogWarning("[Fahrzeuge] Konturlinie aus: Shader Hidden/Deutschland/Kontur fehlt oder wird nicht unterstützt.");
                    return null;
                }
                _kontur = new Material(shader) { name = "Fahrzeugkontur" };
                _kontur.SetColor("_Color", new Color(0.09f, 0.07f, 0.11f));
                _kontur.SetFloat("_Width", 0.022f);
                return _kontur;
            }
        }

        /// <summary>Lackfarbe für dieses Auto. Eigene Autos behalten ihre Farbe über die Instanz-ID.</summary>
        public static Color Lack(VehicleData d, string seed, Color standard)
        {
            if (d == null || FesteFarbe.Contains(d.id) || d.id == "lkw" && Hash(seed) % 2 == 0) return standard;
            if (string.IsNullOrEmpty(seed)) return VehicleFactory.ParseColor(Lackpalette[Random.Range(0, Lackpalette.Length)], standard);
            int h = Hash(seed);
            // Jedes dritte Auto behält die Werksfarbe aus world.json.
            if (h % 3 == 0) return standard;
            return VehicleFactory.ParseColor(Lackpalette[h % Lackpalette.Length], standard);
        }

        public static string Kennzeichen(VehicleData d, string seed)
        {
            if (d != null && d.id == "mastang") return "GE-IL 1";
            if (d != null && d.id == "polizei") return "POL-" + (100 + Hash(seed + "p") % 900);
            int h = string.IsNullOrEmpty(seed) ? Random.Range(0, int.MaxValue) : Hash(seed);
            if (h % 7 == 0) return MemeKennzeichen[(h / 7) % MemeKennzeichen.Length];
            string kreis = Kreise[h % Kreise.Length];
            char a = (char)('A' + (h / 3) % 26);
            char b = (char)('A' + (h / 89) % 26);
            int zahl = 1 + (h / 31) % 9999;
            return $"{kreis}-{a}{b} {zahl}";
        }

        /// <summary>Etwa jedes dritte Auto hat einen Aufkleber. null = keiner.</summary>
        public static string AufkleberText(VehicleData d, string seed)
        {
            if (d == null || d.id == "polizei" || d.id == "lkw" || d.id == "traktor") return null;
            if (d.id == "mastang") return "Fjord Mastang – oder was?";
            int h = string.IsNullOrEmpty(seed) ? Random.Range(0, int.MaxValue) : Hash(seed + "a");
            if (h % 3 != 0) return null;
            return Aufkleber[(h / 3) % Aufkleber.Length];
        }

        static int Hash(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            unchecked
            {
                int h = 23;
                foreach (char c in s) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }

        public static AutoModell Modell(VehicleData d, Color lack)
        {
            string key = d.id + "|" + ColorUtility.ToHtmlStringRGB(lack) + "|" + d.laenge + "|" + d.breite + "|" + d.hoehe;
            if (_cache.TryGetValue(key, out var m) && m != null && m.karosserie != null) return m;
            m = AutoDesigns.Bauen(d, lack);
            _cache[key] = m;
            return m;
        }

        /// <summary>Stellt das Modell unter <paramref name="root"/> auf und gibt den Animations-Teil zurück.</summary>
        public static AutoLeben Aufstellen(AutoModell m, Transform root, string kennzeichen, string aufkleber)
        {
            var modell = new GameObject("Modell").transform;
            modell.SetParent(root, false);
            var leben = root.gameObject.AddComponent<AutoLeben>();

            leben.Karosserie = Renderer(modell, "Karosserie", m.karosserie, m.materialien, true);
            if (m.kontur != null && Kontur != null) Renderer(modell, "Kontur", m.kontur, new[] { Kontur }, false);

            foreach (var g in m.gruppen)
            {
                var r = Renderer(modell, g.art.ToString(), g.mesh, new[] { g.aus }, false);
                leben.Lichter.Add(new AutoLeben.LichtInstanz { art = g.art, renderer = r, aus = g.aus, an = g.an });
            }

            int nr = 0;
            foreach (var p in m.raeder)
            {
                var lenkung = new GameObject("Rad " + (++nr)).transform;
                lenkung.SetParent(modell, false);
                lenkung.localPosition = p.position;
                var drehung = new GameObject("Drehung").transform;
                drehung.SetParent(lenkung, false);
                var form = new GameObject("Felge").transform;
                form.SetParent(drehung, false);
                // Rad-Mesh zeigt mit der Außenseite nach +X. Links um 180° gedreht.
                form.localRotation = p.links ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                Renderer(form, "Reifen", p.rad.mesh, p.rad.materialien, true);
                if (p.rad.kontur != null && Kontur != null) Renderer(form, "Kontur", p.rad.kontur, new[] { Kontur }, false);
                leben.Raeder.Add(new AutoLeben.RadInstanz { lenkung = lenkung, drehung = drehung, radius = p.rad.radius, lenkt = p.lenkt });
            }

            foreach (var s in m.schriften)
            {
                string text = s.art == AutoModell.SchriftArt.Kennzeichen ? kennzeichen : s.art == AutoModell.SchriftArt.Aufkleber ? aufkleber : s.text;
                if (string.IsNullOrEmpty(text)) continue;
                if (s.art == AutoModell.SchriftArt.Aufkleber)
                {
                    // Weißer Aufkleber unter dem Text.
                    var schild = new GameObject("Aufkleber").transform;
                    schild.SetParent(modell, false);
                    schild.localPosition = s.position + s.drehung * new Vector3(0f, 0f, 0.006f);
                    schild.localRotation = s.drehung;
                    var flaeche = MeshKit.RundKasten(new Vector3(s.maxBreite + 0.04f, s.maxHoehe + 0.03f, 0.01f), 0.005f);
                    Renderer(schild, "Folie", flaeche, new[] { World.WorldMaterials.Lack(new Color(0.98f, 0.97f, 0.92f), 0.3f) }, false);
                }
                leben.Schriften.Add(Text(modell, text, s));
            }
            return leben;
        }

        static AutoLeben.SchriftInstanz Text(Transform parent, string text, AutoModell.Schrift s)
        {
            var go = new GameObject("Schrift " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = s.position;
            go.transform.localRotation = s.drehung;
            var tm = go.AddComponent<TextMesh>();
            var font = s.comic ? ComicFont : StandardFont;
            tm.font = font;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = SchriftMaterial(font);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tm.text = text;
            tm.color = s.farbe;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = 0.01f;
            tm.fontStyle = s.comic ? FontStyle.Normal : FontStyle.Bold;
            return new AutoLeben.SchriftInstanz { text = tm, renderer = mr, maxBreite = s.maxBreite, maxHoehe = s.maxHoehe };
        }

        static Renderer Renderer(Transform parent, string name, Mesh mesh, Material[] mats, bool schatten)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = schatten ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = schatten;
            return r;
        }
    }
}
