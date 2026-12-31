using System;

namespace Deutschland.Data
{
    /// <summary>tagesablauf.json: wer wann wo ist. Figuren ohne Eintrag bleiben an ihrem Platz aus content.json.</summary>
    [Serializable]
    public class TagesablaufDatabase
    {
        public Tagesablauf[] figuren = new Tagesablauf[0];

        public Tagesablauf For(string characterId) => Array.Find(figuren, f => f.characterId == characterId);
    }

    [Serializable]
    public class Tagesablauf
    {
        public string characterId;
        /// <summary>Nach Uhrzeit sortiert. Vor dem ersten Eintrag gilt noch der letzte vom Vortag.</summary>
        public Tagesort[] orte = new Tagesort[0];

        public Tagesort At(float hour)
        {
            var current = orte[orte.Length - 1];
            foreach (var ort in orte)
                if (ort.ab <= hour) current = ort;
            return current;
        }
    }

    [Serializable]
    public class Tagesort
    {
        /// <summary>Uhrzeit 0–24.</summary>
        public float ab;
        /// <summary>Steht beim Ansprechen in Klammern, z. B. "Mittagspause".</summary>
        public string was;
        public float x, z;
        /// <summary>Die Figur ist im Haus, x/z ist die Haustür. Dort kann man klingeln.</summary>
        public bool zuhause;
    }
}
