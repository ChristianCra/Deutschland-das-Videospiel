using System.IO;
using System.Text;
using Deutschland.Characters;
using UnityEngine;

namespace Deutschland.Koop
{
    /// <summary>
    /// Alles, was die anderen über einen Spieler wissen müssen. Jedes Paket enthält den ganzen Stand,
    /// deshalb darf unterwegs eins verloren gehen oder zu spät kommen.
    /// </summary>
    public class KoopPaket
    {
        const byte Marke = 0xD7;
        /// <summary>Hochzählen, sobald sich das Format ändert. Andere Versionen werden ignoriert.</summary>
        public const byte Version = 1;
        public const int MaxBytes = 1000;
        const float MaxWelt = 20000f;

        public uint id, nummer;
        /// <summary>Uhr des Absenders in Sekunden, für gleichmäßige Bewegung trotz schwankender Laufzeit.</summary>
        public float zeit;
        /// <summary>imSpiel = false: noch im Hauptmenü. versteckt: im eigenen Zuhause.</summary>
        public bool host, tschuess, imSpiel, versteckt, faehrt, bremst;
        public string name = "", figur = "";
        public PlayerLook look;
        public Vector3 position;
        public float rotY, tempo, lenkung;
        /// <summary>Zählt bei jedem Hupen hoch.</summary>
        public byte hupe;
        /// <summary>Spieler, in dessen Auto man mitfährt. 0 = keiner.</summary>
        public uint beiFahrer;
        public string fahrzeug = "", kennung = "", lack = "", tuning = "";
        /// <summary>Uhr und Wetter, gelten nur vom Gastgeber.</summary>
        public float stunde;
        public string wetter = "";

        public byte[] Schreiben()
        {
            using var s = new MemoryStream();
            using var w = new BinaryWriter(s, Encoding.UTF8);
            w.Write(Marke);
            w.Write(Version);
            w.Write(id);
            w.Write(nummer);
            w.Write(zeit);
            w.Write((byte)((host ? 1 : 0) | (tschuess ? 2 : 0) | (imSpiel ? 4 : 0) | (versteckt ? 8 : 0) | (faehrt ? 16 : 0) | (bremst ? 32 : 0)));
            w.Write(name);
            w.Write(figur);
            w.Write((byte)look.body);
            w.Write((byte)look.top);
            w.Write((byte)look.pants);
            w.Write((byte)look.shoes);
            w.Write(position.x);
            w.Write(position.y);
            w.Write(position.z);
            w.Write(rotY);
            w.Write(tempo);
            w.Write(lenkung);
            w.Write(hupe);
            w.Write(beiFahrer);
            w.Write(fahrzeug);
            w.Write(kennung);
            w.Write(lack);
            w.Write(tuning);
            w.Write(stunde);
            w.Write(wetter);
            return s.ToArray();
        }

        /// <summary>Null, wenn das Paket kaputt, zu groß oder von einer anderen Version ist. Der Inhalt kommt aus dem Netz, also alles prüfen.</summary>
        public static KoopPaket Lesen(byte[] daten)
        {
            if (daten == null || daten.Length < 2 || daten.Length > MaxBytes || daten[0] != Marke || daten[1] != Version) return null;
            try
            {
                using var r = new BinaryReader(new MemoryStream(daten, 2, daten.Length - 2), Encoding.UTF8);
                var p = new KoopPaket { id = r.ReadUInt32(), nummer = r.ReadUInt32(), zeit = r.ReadSingle() };
                byte f = r.ReadByte();
                p.host = (f & 1) != 0;
                p.tschuess = (f & 2) != 0;
                p.imSpiel = (f & 4) != 0;
                p.versteckt = (f & 8) != 0;
                p.faehrt = (f & 16) != 0;
                p.bremst = (f & 32) != 0;
                p.name = NameSauber(r.ReadString());
                p.figur = r.ReadString();
                p.look = new PlayerLook { body = r.ReadByte(), top = r.ReadByte(), pants = r.ReadByte(), shoes = r.ReadByte() };
                p.position = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                p.rotY = r.ReadSingle();
                p.tempo = r.ReadSingle();
                p.lenkung = r.ReadSingle();
                p.hupe = r.ReadByte();
                p.beiFahrer = r.ReadUInt32();
                p.fahrzeug = r.ReadString();
                p.kennung = r.ReadString();
                p.lack = r.ReadString();
                p.tuning = r.ReadString();
                p.stunde = r.ReadSingle();
                p.wetter = r.ReadString();
                bool gut = p.id != 0 && Gut(p.zeit, 1e9f) && Gut(p.position.x, MaxWelt) && Gut(p.position.y, MaxWelt) && Gut(p.position.z, MaxWelt)
                           && Gut(p.rotY, 100000f) && Gut(p.tempo, 200f) && Gut(p.lenkung, 1.01f) && p.stunde >= 0f && p.stunde <= 24f;
                return gut ? p : null;
            }
            catch (System.Exception e) when (e is IOException || e is System.FormatException || e is System.ArgumentException)
            {
                return null;
            }
        }

        // NaN fällt bei jedem Vergleich durch.
        static bool Gut(float wert, float grenze) => Mathf.Abs(wert) <= grenze;

        /// <summary>Kurz und ohne Formatbefehle, der Name steht in Schildern und Meldungen.</summary>
        public static string NameSauber(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in name ?? "")
                if (c != '<' && c != '>' && !char.IsControl(c) && sb.Length < 24) sb.Append(c);
            return sb.Length > 0 ? sb.ToString().Trim() : "Mitspieler";
        }
    }
}
