using Deutschland.Core;
using UnityEngine;

namespace Deutschland.Characters
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SchultervogelTon : MonoBehaviour
    {
        const float Interval = 30f;
        float _remaining = Interval;
        AudioSource _source;

        void Awake() => _source = GetComponent<AudioSource>();

        void Update()
        {
            var game = GameManager.Instance;
            bool active = game != null && !game.Paused && !game.InCharacterSelect;
            _source.volume = active ? .8f * GameSettings.Effects01 : 0f;
            if (!active) return;

            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;
            _remaining += Interval;
            _source.Play();
        }
    }
}
