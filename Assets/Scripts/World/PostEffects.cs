using Deutschland.Core;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Nachbearbeitung für die eingebaute Render-Pipeline: Bloom (Laternen und Fenster glühen nachts),
    /// Farbkorrektur (Kontrast, Sättigung, warmer Ton) und Vignette. Werte aus grafik.json → nachbearbeitung,
    /// abschaltbar in den Optionen. Shader: Resources/Grafik/PostFX.shader.
    /// In URP oder HDRP greift OnRenderImage nicht, dort bleibt das Bild einfach unbearbeitet.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostEffects : MonoBehaviour
    {
        const string ShaderName = "Hidden/Deutschland/PostFX";
        Material _mat;

        static readonly int Threshold = Shader.PropertyToID("_Threshold");
        static readonly int BloomIntensity = Shader.PropertyToID("_BloomIntensity");
        static readonly int BloomTex = Shader.PropertyToID("_BloomTex");
        static readonly int Exposure = Shader.PropertyToID("_Exposure");
        static readonly int Contrast = Shader.PropertyToID("_Contrast");
        static readonly int Saturation = Shader.PropertyToID("_Saturation");
        static readonly int Warmth = Shader.PropertyToID("_Warmth");
        static readonly int Vignette = Shader.PropertyToID("_Vignette");

        void OnEnable()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("[Grafik] Nachbearbeitung aus: Shader " + ShaderName + " fehlt oder wird nicht unterstützt.");
                enabled = false;
                return;
            }
            _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDisable()
        {
            if (_mat != null) Destroy(_mat);
            _mat = null;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_mat == null || !GameSettings.PostProcessing)
            {
                Graphics.Blit(src, dst);
                return;
            }

            var gm = GameManager.Instance;
            var cfg = gm != null && gm.Database != null ? gm.Database.Grafik.nachbearbeitung : new PostFxData();
            float night = WorldMaterials.Night;

            _mat.SetFloat(Threshold, Mathf.Lerp(cfg.bloomSchwelle, cfg.bloomSchwelle * 0.7f, night));
            _mat.SetFloat(BloomIntensity, cfg.bloomStaerke * Mathf.Lerp(0.2f, 1.15f, night));
            _mat.SetFloat(Exposure, cfg.belichtung);
            _mat.SetFloat(Contrast, cfg.kontrast);
            _mat.SetFloat(Saturation, cfg.saettigung);
            _mat.SetFloat(Warmth, cfg.waerme);
            _mat.SetFloat(Vignette, cfg.vignette);

            int w = Mathf.Max(1, src.width / 2), h = Mathf.Max(1, src.height / 2);
            var a = RenderTexture.GetTemporary(w, h, 0, src.format);
            var b = RenderTexture.GetTemporary(Mathf.Max(1, w / 2), Mathf.Max(1, h / 2), 0, src.format);
            var c = RenderTexture.GetTemporary(Mathf.Max(1, w / 4), Mathf.Max(1, h / 4), 0, src.format);
            Graphics.Blit(src, a, _mat, 0); // helle Stellen herausfiltern
            Graphics.Blit(a, b, _mat, 1);   // verkleinern und weichzeichnen
            Graphics.Blit(b, c, _mat, 1);
            Graphics.Blit(c, b, _mat, 1);   // wieder hoch, bleibt weich
            _mat.SetTexture(BloomTex, b);
            Graphics.Blit(src, dst, _mat, 2); // zusammensetzen, Farbe, Vignette
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
            RenderTexture.ReleaseTemporary(c);
        }
    }
}
