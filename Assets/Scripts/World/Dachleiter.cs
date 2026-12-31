using Deutschland.Player;
using UnityEngine;

namespace Deutschland.World
{
    public sealed class Dachleiter : Interactable
    {
        string _prompt;
        Vector3 _start, _landing, _finish, _facing;

        public override string Prompt => _prompt;

        public override void Interact(PlayerInteractor interactor)
        {
            if (interactor.TryGetComponent<PlayerController>(out var player))
                player.ClimbLadder(_start, _landing, _finish, _facing);
        }

        internal static void Spawn(Transform parent, string prompt, Vector3 start, Vector3 landing, Vector3 finish, Vector3 facing)
        {
            var go = new GameObject(prompt);
            go.transform.SetParent(parent, false);
            go.transform.position = start + Vector3.up * .55f;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.size = new Vector3(.70f, 1.15f, .75f);
            trigger.isTrigger = true;
            var ladder = go.AddComponent<Dachleiter>();
            ladder._prompt = prompt;
            ladder._start = start;
            ladder._landing = landing;
            ladder._finish = finish;
            ladder._facing = facing;
        }
    }
}
