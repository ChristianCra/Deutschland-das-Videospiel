using System;
using UnityEngine;

namespace Deutschland.Characters
{
    [Serializable]
    public struct PlayerLook
    {
        public int body;
        public int top;
        public int pants;
        public int shoes;

        public bool IsCustom => body == 1 || body == 2;

        public GameObject LoadModel() => body switch
        {
            1 => Resources.Load<GameObject>("Kleiderschrank/Maennlich"),
            2 => Resources.Load<GameObject>("Kleiderschrank/Weiblich"),
            _ => null
        };

        public void Apply(GameObject model)
        {
            string topName = "Top" + Mathf.Clamp(top, 0, 2);
            string pantsName = "Pants" + Mathf.Clamp(pants, 0, 2);
            string shoesName = "Shoes" + Mathf.Clamp(shoes, 0, 2);
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.enabled = renderer.name == "Body" || renderer.name == topName ||
                                   renderer.name == pantsName || renderer.name == shoesName;
        }
    }
}
