using System.Collections;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Save;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.Wohnen
{
    /// <summary>
    /// Welt-Seite des Zuhauses: Haustüren an den bewohnbaren Immobilien, der Innenraum mit Möbeln,
    /// Garten und Leitz-Ordner (Speichern), und das Schlafen mit Abblende.
    /// Der Innenraum entsteht erst beim Betreten und schwebt über dem Gebäude (innenHoehe in wohnen.json),
    /// so stört die Stadt nicht und die Kachel-Ladung bleibt, wo sie ist.
    /// </summary>
    public class ZuhauseWelt : MonoBehaviour
    {
        public static ZuhauseWelt Instance { get; private set; }

        /// <summary>True, solange der Spieler in seinem Zuhause ist.</summary>
        public bool Drinnen { get; private set; }
        /// <summary>Wo man nach dem Rausgehen steht. Beim Speichern drinnen wird diese Position gespeichert.</summary>
        public Vector3 AussenPosition { get; private set; }
        public bool Schlaeft { get; private set; }

        Transform _innen;
        Transform _moebelRoot;
        string _innenFuer;
        Vector3 _innenUrsprung;
        Zuhause _gebunden;
        GameManager _gm;

        Canvas _schlafCanvas;
        Image _schlafSchwarz;
        Text _schlafText;

        GameDatabase Db => _gm != null ? _gm.Database : null;
        WohnenDatabase Data => Db.Wohnen;
        Zuhause Z => _gm != null ? _gm.Zuhause : null;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_gm != null) _gm.GameStarted -= OnGameStarted;
            if (_gebunden != null) _gebunden.Changed -= OnChanged;
        }

        void Start()
        {
            _gm = GameManager.Instance;
            if (_gm == null || _gm.Database == null) return;
            _gm.GameStarted += OnGameStarted;
            foreach (var e in Zuhause.Validate(_gm.Database)) Debug.LogWarning("[Daten] " + e);
            SpawnTueren();
        }

        void Update()
        {
            // Beim Laden und bei "Neues Spiel" entsteht ein neues Zuhause-Objekt.
            var z = Z;
            if (z == _gebunden) return;
            if (_gebunden != null) _gebunden.Changed -= OnChanged;
            _gebunden = z;
            if (_gebunden != null) _gebunden.Changed += OnChanged;
        }

        void OnGameStarted()
        {
            if (!Drinnen && _innen == null) return;
            // Nach "Neues Spiel" steht die Figur noch im alten Wohnzimmer: raus damit.
            var player = _gm.player;
            if (player != null && player.transform.position.y > Data.innenHoehe * 0.5f) player.Teleport(AussenPosition);
            Abreissen();
        }

        void OnChanged()
        {
            if (!Drinnen) return;
            if (Z == null || Z.State.wohnsitz != _innenFuer) { Verlassen(); return; }
            MoebelAufbauen();
        }

        // ---------- Haustüren ----------

        void SpawnTueren()
        {
            var root = new GameObject("Haustüren (wohnen.json)").transform;
            foreach (var w in Data.wohnungen)
            {
                var imm = Db.Wirtschaft.Immobilie(w.immobilie);
                if (imm == null) continue;
                TuerAussen(imm, out var pos, out var dir);
                var tuer = VehicleFactory.Prop(root, "Haustür " + imm.name, PrimitiveType.Cube, pos + Vector3.up * 1.15f, new Vector3(1.3f, 2.3f, 0.2f), new Color(0.45f, 0.28f, 0.16f), keepCollider: true);
                tuer.transform.rotation = Quaternion.LookRotation(dir);
                var klingel = VehicleFactory.Prop(root, "Klingel " + imm.name, PrimitiveType.Cube, pos + Vector3.up * 1.3f + dir * 0.12f + Quaternion.LookRotation(dir) * Vector3.right * 0.85f, new Vector3(0.18f, 0.3f, 0.06f), new Color(0.85f, 0.82f, 0.7f));
                klingel.transform.rotation = tuer.transform.rotation;
                var labelGo = new GameObject("Türschild " + imm.name);
                labelGo.transform.SetParent(root, false);
                labelGo.transform.position = pos;
                var tag = VehicleFactory.Label(labelGo, "", 2.7f, new Color(1f, 0.92f, 0.7f));
                var t = tuer.AddComponent<Haustuer>();
                t.immobilieId = imm.id;
                t.schild = tag;
            }
        }

        /// <summary>Tür an der Fassade auf der Schild-Seite, etwas neben dem Makler-Schild.</summary>
        static void TuerAussen(ImmobilieData d, out Vector3 pos, out Vector3 dir)
        {
            dir = Quaternion.Euler(0f, d.schildRichtung, 0f) * Vector3.forward;
            float abstand = Mathf.Abs(dir.x) * d.sx * 0.5f + Mathf.Abs(dir.z) * d.sz * 0.5f + 0.12f;
            float halbeBreite = Mathf.Abs(dir.z) * d.sx * 0.5f + Mathf.Abs(dir.x) * d.sz * 0.5f;
            var seite = Vector3.Cross(Vector3.up, dir).normalized;
            pos = new Vector3(d.x, 0f, d.z) + dir * abstand + seite * Mathf.Clamp(halbeBreite - 1f, 0f, 3f);
        }

        /// <summary>[E] an der Haustür von außen.</summary>
        public void TuerBenutzt(string immobilieId)
        {
            var z = Z;
            var dm = DialogueManager.Instance;
            if (z == null || dm == null || Schlaeft) return;
            if (z.State.wohnsitz == immobilieId) { Betreten(); return; }

            var w = Data.Wohnung(immobilieId);
            var imm = Db.Wirtschaft.Immobilie(immobilieId);
            if (w == null || imm == null) return;
            var lines = new List<DialogueLine>();
            if (w.mieterSprueche.Length > 0) lines.Add(new DialogueLine(w.mieter, w.mieterSprueche[Random.Range(0, w.mieterSprueche.Length)]));
            else lines.Add(new DialogueLine(w.mieter, "Ja bitte?"));
            string alt = z.HatWohnsitz && z.Immobilie != null ? $" Aus {z.Immobilie.name} ziehst du dafür aus und vermietest es wieder." : "";
            lines.Add(new DialogueLine("Zuhause", $"{imm.name} ist gerade vermietet ({imm.miete:N0} € im Monat). Wenn du selbst einziehst, fällt die Miete weg.{alt}"));
            var choices = new List<DialogueChoice>
            {
                new DialogueChoice($"{Data.texte.einziehen} (Miete {imm.miete:N0} € fällt weg)", () =>
                {
                    if (!z.Einziehen(immobilieId, out var m)) { GameEvents.RaiseToast(m); return; }
                    GameEvents.RaiseToast(m);
                    Betreten();
                }),
                new DialogueChoice($"{w.mieter} in Ruhe lassen", () => { })
            };
            dm.Show(lines, choices);
        }

        // ---------- Betreten und Verlassen ----------

        public void Betreten()
        {
            var z = Z;
            var player = _gm != null ? _gm.player : null;
            if (z == null || player == null || !z.HatWohnsitz || z.Grundriss == null) return;
            var imm = z.Immobilie;
            var w = z.Wohnung;
            var g = z.Grundriss;

            TuerAussen(imm, out var tuer, out var dir);
            AussenPosition = tuer + dir * 1.6f + Vector3.up * 0.2f;

            Abreissen();
            _innenFuer = imm.id;
            _innenUrsprung = new Vector3(imm.x, Data.innenHoehe, imm.z);
            Bauen(w, g);
            MoebelAufbauen();

            float tuerX = TuerX(g);
            float spawnZ = g.garten > 0f ? -g.tiefe * 0.5f - g.garten + 1.2f : -g.tiefe * 0.5f + 1.1f;
            player.Teleport(_innenUrsprung + new Vector3(tuerX, 0.3f, spawnZ));
            player.transform.rotation = Quaternion.identity;
            Drinnen = true;
            Audio.Sfx.Play("tuer");

            if (z.ErstesMal(imm.id) && !string.IsNullOrEmpty(w.einzugText)) GameEvents.RaiseToast(w.einzugText);
            else GameEvents.RaiseToast($"Zuhause: {imm.name}. Gemütlichkeit {z.Gemuetlichkeit()} ({z.Stufe?.name}).");
        }

        public void Verlassen()
        {
            var player = _gm != null ? _gm.player : null;
            if (player != null && Drinnen) player.Teleport(AussenPosition);
            Abreissen();
            Audio.Sfx.Play("tuer");
        }

        void Abreissen()
        {
            if (_innen != null) Destroy(_innen.gameObject);
            _innen = null;
            _moebelRoot = null;
            _innenFuer = null;
            Drinnen = false;
        }

        static float TuerX(GrundrissData g) => Mathf.Max(0f, g.breite * 0.5f - 1.3f);

        // ---------- Innenraum bauen ----------

        void Bauen(WohnungData w, GrundrissData g)
        {
            _innen = new GameObject("Zuhause innen").transform;
            _innen.position = _innenUrsprung;
            float b = g.breite, t = g.tiefe, h = g.wandHoehe;
            var tapete = VehicleFactory.ParseColor(w.tapete, new Color(0.91f, 0.86f, 0.75f));
            var boden = VehicleFactory.ParseColor(w.boden, new Color(0.63f, 0.46f, 0.29f));
            bool garten = g.garten > 0f;

            // Was man rundherum sieht: Rasen oder grauer Hausflur.
            var umgebung = w.umgebung == "garten" ? new Color(0.45f, 0.68f, 0.3f) : new Color(0.33f, 0.32f, 0.31f);
            Box(_innen, "Umgebung", new Vector3(0f, -0.4f, 0f), new Vector3(180f, 0.1f, 180f), umgebung, false);

            Box(_innen, "Boden", new Vector3(0f, -0.15f, 0f), new Vector3(b, 0.3f, t), boden, true);
            Box(_innen, "Teppich", new Vector3(0f, 0.01f, -t * 0.05f), new Vector3(b * 0.42f, 0.02f, t * 0.36f), new Color(0.7f, 0.32f, 0.23f), false);
            Box(_innen, "Wand hinten", new Vector3(0f, h * 0.5f, t * 0.5f + 0.1f), new Vector3(b + 0.4f, h, 0.2f), tapete, true);
            Box(_innen, "Wand links", new Vector3(-b * 0.5f - 0.1f, h * 0.5f, 0f), new Vector3(0.2f, h, t), tapete, true);
            Box(_innen, "Wand rechts", new Vector3(b * 0.5f + 0.1f, h * 0.5f, 0f), new Vector3(0.2f, h, t), tapete, true);
            Box(_innen, "Fußleiste", new Vector3(0f, 0.06f, t * 0.5f - 0.01f), new Vector3(b, 0.12f, 0.03f), new Color(0.95f, 0.94f, 0.9f), false);

            // Vorne nur eine niedrige Wand, damit die Kamera reinschauen kann. Lücke für die Tür.
            float tuerX = TuerX(g);
            float vorne = -t * 0.5f - 0.1f;
            WandMitLuecke(_innen, "Wand vorne", -b * 0.5f - 0.2f, b * 0.5f + 0.2f, vorne, tuerX, 1.4f, 0.6f, tapete);

            // Fenster in der hinteren Wand, nachts mit Licht von draußen.
            var fensterMat = WorldMaterials.Glow(new Color(0.62f, 0.78f, 0.9f), new Color(1f, 0.86f, 0.55f));
            for (int i = -1; i <= 1; i += 2)
            {
                var f = Box(_innen, "Fenster", new Vector3(i * b * 0.25f, 1.65f, t * 0.5f - 0.02f), new Vector3(1.2f, 1.1f, 0.05f), Color.white, false);
                f.GetComponent<Renderer>().sharedMaterial = fensterMat;
                Box(_innen, "Fensterbank", new Vector3(i * b * 0.25f, 1.07f, t * 0.5f - 0.1f), new Vector3(1.4f, 0.06f, 0.2f), new Color(0.95f, 0.95f, 0.93f), false);
            }

            // Deckenlampe (ohne Decke, die Kamera schaut von oben).
            var lampe = new GameObject("Deckenlampe");
            lampe.transform.SetParent(_innen, false);
            lampe.transform.localPosition = new Vector3(0f, h - 0.2f, 0f);
            var licht = lampe.AddComponent<Light>();
            licht.type = LightType.Point;
            licht.range = Mathf.Max(b, t) * 1.3f;
            licht.intensity = 1.3f;
            licht.color = new Color(1f, 0.87f, 0.68f);
            licht.shadows = LightShadows.None;

            if (garten)
            {
                float gb = Mathf.Max(b, g.gartenBreite);
                float gz = -t * 0.5f - g.garten * 0.5f;
                float sued = -t * 0.5f - g.garten;
                var zaun = new Color(0.62f, 0.46f, 0.28f);
                Box(_innen, "Rasen", new Vector3(0f, -0.15f, gz), new Vector3(gb, 0.3f, g.garten), new Color(0.5f, 0.76f, 0.33f), true);
                Box(_innen, "Zaun links", new Vector3(-gb * 0.5f, 0.45f, gz), new Vector3(0.1f, 0.9f, g.garten), zaun, true);
                Box(_innen, "Zaun rechts", new Vector3(gb * 0.5f, 0.45f, gz), new Vector3(0.1f, 0.9f, g.garten), zaun, true);
                WandMitLuecke(_innen, "Zaun vorne", -gb * 0.5f, gb * 0.5f, sued, tuerX, 1.4f, 0.9f, zaun);
                // Ist der Garten breiter als das Haus, braucht es hinten links und rechts auch Zaun.
                if (gb > b + 0.4f)
                {
                    float rest = (gb - b) * 0.5f;
                    Box(_innen, "Zaun hinten links", new Vector3(-b * 0.5f - rest * 0.5f, 0.45f, -t * 0.5f), new Vector3(rest, 0.9f, 0.1f), zaun, true);
                    Box(_innen, "Zaun hinten rechts", new Vector3(b * 0.5f + rest * 0.5f, 0.45f, -t * 0.5f), new Vector3(rest, 0.9f, 0.1f), zaun, true);
                }
                var tor = Box(_innen, "Gartentor", new Vector3(tuerX, 0.5f, sued), new Vector3(1.4f, 1.0f, 0.12f), new Color(0.75f, 0.6f, 0.38f), true);
                tor.AddComponent<InnenTuer>().promptText = "Gartentor: raus in die Stadt";
            }
            else
            {
                var tuer = Box(_innen, "Wohnungstür", new Vector3(tuerX, 1.1f, vorne), new Vector3(1.4f, 2.2f, 0.12f), new Color(0.45f, 0.28f, 0.16f), true);
                tuer.AddComponent<InnenTuer>().promptText = "Rausgehen";
                Box(_innen, "Fußmatte", new Vector3(tuerX, 0.015f, vorne + 0.6f), new Vector3(1.0f, 0.03f, 0.6f), new Color(0.55f, 0.42f, 0.25f), false);
            }

            // Leitz-Ordner auf einem kleinen Regal: hier wird gespeichert.
            var regal = Box(_innen, "Regal Leitz-Ordner", new Vector3(-b * 0.5f + 0.35f, 0.45f, -t * 0.5f + 0.9f), new Vector3(0.45f, 0.9f, 0.7f), new Color(0.55f, 0.38f, 0.22f), true);
            Box(_innen, "Leitz-Ordner rot", new Vector3(-b * 0.5f + 0.35f, 1.07f, -t * 0.5f + 0.75f), new Vector3(0.28f, 0.32f, 0.08f), new Color(0.8f, 0.15f, 0.15f), false);
            Box(_innen, "Leitz-Ordner blau", new Vector3(-b * 0.5f + 0.35f, 1.07f, -t * 0.5f + 0.86f), new Vector3(0.28f, 0.32f, 0.08f), new Color(0.15f, 0.3f, 0.75f), false);
            regal.AddComponent<Leitzordner>();

            _moebelRoot = new GameObject("Möbel").transform;
            _moebelRoot.SetParent(_innen, false);
        }

        void WandMitLuecke(Transform parent, string name, float von, float bis, float z, float lueckeX, float lueckeBreite, float hoehe, Color farbe)
        {
            float l1 = lueckeX - lueckeBreite * 0.5f;
            float l2 = lueckeX + lueckeBreite * 0.5f;
            if (l1 > von) Box(parent, name + " links", new Vector3((von + l1) * 0.5f, hoehe * 0.5f, z), new Vector3(l1 - von, hoehe, 0.2f), farbe, true);
            if (bis > l2) Box(parent, name + " rechts", new Vector3((l2 + bis) * 0.5f, hoehe * 0.5f, z), new Vector3(bis - l2, hoehe, 0.2f), farbe, true);
        }

        static GameObject Box(Transform parent, string name, Vector3 local, Vector3 size, Color color, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(color);
            return go;
        }

        // ---------- Möbel ----------

        void MoebelAufbauen()
        {
            if (_moebelRoot == null || Z == null || Z.Grundriss == null) return;
            for (int i = _moebelRoot.childCount - 1; i >= 0; i--) Destroy(_moebelRoot.GetChild(i).gameObject);
            foreach (var p in Z.Grundriss.plaetze)
            {
                var go = new GameObject("Platz " + p.id);
                go.transform.SetParent(_moebelRoot, false);
                go.transform.localPosition = new Vector3(p.x, 0f, p.z);
                go.transform.localRotation = Quaternion.Euler(0f, p.rotY, 0f);
                var platz = go.AddComponent<MoebelPlatz>();
                platz.platzId = p.id;
                platz.art = p.art;
                MoebelBauen(go, Z.Belegung(p.id));
            }
        }

        static void MoebelBauen(GameObject platz, MoebelData m)
        {
            if (m == null)
            {
                // Leerer Platz: gestrichelte Markierung auf dem Boden.
                var marke = Box(platz.transform, "Leer", new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.02f, 0.9f), new Color(1f, 0.85f, 0.35f), false);
                marke.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                var trigger = platz.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0f, 0.5f, 0f);
                trigger.size = Vector3.one;
                return;
            }

            // Umriss aus den Teilen, für die Kollision und das echte Modell.
            Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
            foreach (var t in m.teile)
            {
                var c = new Vector3(t.x, t.y, t.z);
                var half = new Vector3(t.sx, t.sy, t.sz) * 0.5f;
                min = Vector3.Min(min, c - half);
                max = Vector3.Max(max, c + half);
            }
            if (m.teile.Length == 0) { min = new Vector3(-0.5f, 0f, -0.5f); max = new Vector3(0.5f, 1f, 0.5f); }
            var size = max - min;

            if (!AssetPacks.TrySpawn("moebel_" + m.id, platz.transform, new Vector3((min.x + max.x) * 0.5f, 0f, (min.z + max.z) * 0.5f), 0f, size))
            {
                foreach (var t in m.teile)
                {
                    var type = t.form == "zylinder" ? PrimitiveType.Cylinder : t.form == "kugel" ? PrimitiveType.Sphere : PrimitiveType.Cube;
                    var go = GameObject.CreatePrimitive(type);
                    go.name = m.id;
                    Destroy(go.GetComponent<Collider>());
                    go.transform.SetParent(platz.transform, false);
                    go.transform.localPosition = new Vector3(t.x, t.y, t.z);
                    // Zylinder sind in Unity 2 m hoch: halbe Höhe als Skalierung.
                    go.transform.localScale = type == PrimitiveType.Cylinder ? new Vector3(t.sx, t.sy * 0.5f, t.sz) : new Vector3(t.sx, t.sy, t.sz);
                    var farbe = VehicleFactory.ParseColor(t.farbe, new Color(0.63f, 0.46f, 0.29f));
                    go.GetComponent<Renderer>().sharedMaterial = t.leuchtet ? WorldMaterials.Glow(farbe, farbe, alwaysOn: true) : WorldMaterials.Get(farbe);
                }
            }

            var col = platz.AddComponent<BoxCollider>();
            col.center = (min + max) * 0.5f;
            col.size = new Vector3(Mathf.Max(0.3f, size.x), Mathf.Max(0.3f, size.y), Mathf.Max(0.3f, size.z));
            // Flache Sachen (Isomatte, Teppich) blockieren nicht, sonst stolpert man.
            if (size.y < 0.3f) col.isTrigger = true;
        }

        /// <summary>[E] an einem Stellplatz: schlafen, austauschen, wegräumen, verkaufen.</summary>
        public void PlatzMenue(MoebelPlatz platz)
        {
            var z = Z;
            var dm = DialogueManager.Instance;
            if (z == null || dm == null || Schlaeft) return;
            var m = z.Belegung(platz.platzId);
            if (m == null) { Katalog(platz, null); return; }

            var lines = new List<DialogueLine> { new DialogueLine("Zuhause", $"{m.name}. {m.text} (Gemütlichkeit +{m.gemuetlichkeit})") };
            var choices = new List<DialogueChoice>();
            if (platz.art == "bett")
            {
                bool nacht = IstNacht();
                string label = nacht
                    ? $"Schlafen bis {Mathf.RoundToInt(Data.aufwachStunde)}:00 Uhr (speichert automatisch)"
                    : $"Nickerchen ({Data.nickerchenStunden:0.#} Std.)";
                choices.Add(new DialogueChoice(label, () => StartCoroutine(Schlafen(nacht))));
            }
            choices.Add(new DialogueChoice("Austauschen", () => Katalog(platz, m)));
            choices.Add(new DialogueChoice(m.preis > 0 ? "Ins Lager räumen" : "Wegwerfen", () =>
            {
                z.InsLager(platz.platzId, out var msg);
                GameEvents.RaiseToast(msg);
            }));
            if (m.preis > 0)
                choices.Add(new DialogueChoice($"Bei Kleinanzeigen verkaufen ({z.Kleinanzeigenpreis(m):N0} €)", () =>
                {
                    z.Verkaufen(platz.platzId, out var msg);
                    GameEvents.RaiseToast(msg);
                }));
            choices.Add(new DialogueChoice("Lassen", () => { }));
            dm.Show(lines, choices);
        }

        void Katalog(MoebelPlatz platz, MoebelData aktuell)
        {
            var z = Z;
            var dm = DialogueManager.Instance;
            var lines = new List<DialogueLine>
            {
                new DialogueLine("Möbelkatalog", $"Was soll hierhin? ({Zuhause.ArtName(platz.art)}) Kontostand: {_gm.Stats.kontostand:N0} €.")
            };
            var choices = new List<DialogueChoice>();
            foreach (var (lm, anzahl) in z.LagerFuer(platz.art))
            {
                var id = lm.id;
                choices.Add(new DialogueChoice($"Aus dem Lager: {lm.name}{(anzahl > 1 ? $" ({anzahl}x)" : "")}", () =>
                {
                    z.AusDemLager(platz.platzId, id, out var msg);
                    GameEvents.RaiseToast(msg);
                }));
            }
            foreach (var km in z.KatalogFuer(platz.art))
            {
                if (aktuell != null && km.id == aktuell.id) continue;
                if (choices.Count >= 7) break;
                var id = km.id;
                choices.Add(new DialogueChoice($"{km.name}: {km.preis:N0} €, Gemütlichkeit +{km.gemuetlichkeit}", () =>
                {
                    bool ok = z.Kaufen(platz.platzId, id, out var msg);
                    GameEvents.RaiseToast(msg);
                    if (ok) Audio.Sfx.Play("geld");
                }));
            }
            choices.Add(new DialogueChoice("Doch nichts", () => { }));
            dm.Show(lines, choices);
        }

        /// <summary>[E] am Leitz-Ordner: speichern, Überblick, ausziehen.</summary>
        public void OrdnerMenue()
        {
            var z = Z;
            var dm = DialogueManager.Instance;
            if (z == null || dm == null || Schlaeft) return;
            var stufe = z.Stufe;
            var lines = new List<DialogueLine>
            {
                new DialogueLine(Data.texte.ordner, $"Wohnsitz: {z.Immobilie?.name}. Gemütlichkeit: {z.Gemuetlichkeit()} ({stufe?.name}). Möbel im Lager: {z.State.lager.Count}. Nächte hier: {z.State.naechte}."),
                new DialogueLine(Data.texte.ordner, "Abheften, also speichern? Ordnung ist das halbe Leben. Die andere Hälfte ist Abheften.")
            };
            var choices = new List<DialogueChoice>();
            choices.Add(new DialogueChoice("Abheften: Schnellspeicher", () => StartCoroutine(Speichern(SaveSystem.QuickSlot))));
            for (int i = SaveSystem.FirstManualSlot; i <= SaveSystem.LastManualSlot; i++)
            {
                int slot = i;
                choices.Add(new DialogueChoice($"Abheften: {SaveSystem.SlotName(slot)}", () => StartCoroutine(Speichern(slot))));
            }
            choices.Add(new DialogueChoice("Ausziehen und wieder vermieten", () =>
            {
                string name = z.Immobilie?.name;
                Verlassen();
                z.Ausziehen();
                GameEvents.RaiseToast($"Ausgezogen. {name} ist wieder vermietet, deine Möbel stehen im Lager.");
            }));
            choices.Add(new DialogueChoice("Zuklappen", () => { }));
            dm.Show(lines, choices);
        }

        IEnumerator Speichern(int slot)
        {
            // Einen Frame warten: erst muss der Dialog ganz zu sein, sonst darf man nicht speichern.
            yield return null;
            if (_gm != null && _gm.CanSaveNow) _gm.SaveGame(slot);
        }

        // ---------- Schlafen ----------

        bool IstNacht()
        {
            float h = DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 12f;
            return h >= Data.schlafenAb || h < Data.schlafenBis;
        }

        IEnumerator Schlafen(bool nacht)
        {
            var z = Z;
            if (Schlaeft || z == null) yield break;
            if (!z.HatBett())
            {
                GameEvents.RaiseToast("Auf dem nackten Boden? Nicht mal Studenten machen das.");
                yield break;
            }
            Schlaeft = true;
            var player = _gm.player;
            if (player != null) player.InputLocked = true;
            SchlafOverlay();
            _schlafText.text = "";

            yield return Blende(0f, 1f, 0.8f);

            // Zeit vorspulen: Uhr, Monatsabrechnung, Mahnungen, Fahrzeugkosten.
            var tag = DayNightCycle.Instance;
            float von = tag != null ? tag.Hour : 12f;
            float bis = nacht ? Data.aufwachStunde : Mathf.Repeat(von + Data.nickerchenStunden, 24f);
            float stunden = Mathf.Repeat(bis - von, 24f);
            float tagSekunden = Db.Grafik != null && Db.Grafik.tageszeit != null ? Db.Grafik.tageszeit.tagSekunden : 1440f;
            float sekunden = tagSekunden > 0f ? stunden / 24f * tagSekunden : 0f;
            if (tag != null)
            {
                tag.Hour = bis;
                tag.ApplyNow();
            }
            if (sekunden > 0f)
            {
                var w = _gm.Wirtschaft;
                if (w != null)
                {
                    float rest = sekunden;
                    float schritt = Mathf.Max(1f, w.MonatSekunden);
                    while (rest > 0f)
                    {
                        float s = Mathf.Min(rest, schritt);
                        w.Tick(s);
                        rest -= s;
                    }
                }
                _gm.Ordnung?.Tick(sekunden, false);
                _gm.Garage?.Tick(sekunden, Db, _gm.Stats);
            }

            var stufe = z.Stufe;
            string traum = Data.texte.traeume.Length > 0 && nacht ? Data.texte.traeume[Random.Range(0, Data.texte.traeume.Length)] : Data.texte.nickerchen;
            _schlafText.text = $"<size=72>Zzz …</size>\n\n{traum}";
            yield return new WaitForSecondsRealtime(2.4f);
            _schlafText.text = "";
            yield return Blende(1f, 0f, 0.8f);

            if (player != null) player.InputLocked = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
            Schlaeft = false;

            if (nacht)
            {
                z.State.naechte++;
                if (stufe != null)
                {
                    GameEvents.RaiseToast($"Guten Morgen! Gemütlichkeit {z.Gemuetlichkeit()}: {stufe.name}. {stufe.text}");
                    if (!string.IsNullOrEmpty(stufe.buff)) GameEvents.RaiseBuffGranted(stufe.buff);
                }
                if (_gm.CanSaveNow)
                {
                    _gm.SaveGame(SaveSystem.AutoSlot, quiet: true);
                    GameEvents.RaiseToast("Automatisch gespeichert.");
                }
            }
            else
            {
                GameEvents.RaiseToast($"Ausgeruht. Es ist jetzt {(tag != null ? tag.ClockText : "später")}.");
            }
        }

        void SchlafOverlay()
        {
            if (_schlafCanvas != null) return;
            _schlafCanvas = UIFactory.CreateCanvas("Schlafen", 95);
            _schlafCanvas.transform.SetParent(transform, false);
            var panel = UIFactory.Panel(_schlafCanvas.transform, "Schwarz", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.1f, 1f), rounded: false);
            _schlafSchwarz = panel.GetComponent<Image>();
            _schlafText = UIFactory.Label(panel, "Traum", 34, TextAnchor.MiddleCenter, UiStyle.TextOnDark, 160f);
            _schlafCanvas.gameObject.SetActive(false);
        }

        IEnumerator Blende(float von, float bis, float dauer)
        {
            _schlafCanvas.gameObject.SetActive(true);
            float t = 0f;
            while (t < dauer)
            {
                t += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(von, bis, Mathf.Clamp01(t / dauer)));
                yield return null;
            }
            SetAlpha(bis);
            if (bis <= 0f) _schlafCanvas.gameObject.SetActive(false);
        }

        void SetAlpha(float a)
        {
            var c = _schlafSchwarz.color;
            c.a = a;
            _schlafSchwarz.color = c;
            var tc = _schlafText.color;
            tc.a = a;
            _schlafText.color = tc;
        }
    }
}
