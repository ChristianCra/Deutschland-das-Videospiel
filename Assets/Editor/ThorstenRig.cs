using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Thorsten.fbx ist ein Modell in T-Haltung ohne Skelett. Beim Import kommen die Knochen dazu,
    /// die FigurenPose zum Laufen braucht. So bleibt das FBX unverändert und das Repo klein.
    /// </summary>
    sealed class ThorstenRig : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        // Maße im Modell: Körpergröße 1, Blick nach +Z.
        const float Knee = .26f, Ankle = .10f, Elbow = .30f;

        void OnPreprocessModel()
        {
            if (!assetPath.EndsWith("/Thorsten.fbx")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.EndsWith("/Thorsten.fbx")) return;
            var filter = root.GetComponentInChildren<MeshFilter>();
            if (filter == null) return;
            var mesh = filter.sharedMesh;
            var body = filter.gameObject;
            var materials = body.GetComponent<MeshRenderer>().sharedMaterials;

            var bones = new List<Transform>();
            var index = new Dictionary<string, int>();
            void Bone(string name, string parent, float x, float y, float z)
            {
                var bone = new GameObject(name).transform;
                bone.position = root.transform.TransformPoint(new Vector3(x, y, z));
                bone.SetParent(parent == null ? root.transform : bones[index[parent]], true);
                index[name] = bones.Count;
                bones.Add(bone);
            }
            Bone("Hips", null, 0f, .40f, 0f);
            Bone("Spine", "Hips", 0f, .47f, 0f);
            Bone("Head", "Spine", 0f, .70f, 0f);
            foreach (var (side, s) in new[] { ("Left_", -1f), ("Right_", 1f) })
            {
                Bone(side + "UpperArm", "Spine", s * .175f, .65f, 0f);
                Bone(side + "LowerArm", side + "UpperArm", s * Elbow, .65f, 0f);
                Bone(side + "UpperLeg", "Hips", s * .09f, .38f, 0f);
                Bone(side + "LowerLeg", side + "UpperLeg", s * .10f, Knee, 0f);
                Bone(side + "Foot", side + "LowerLeg", s * .10f, Ankle, -.01f);
            }

            var toRoot = root.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            mesh.boneWeights = mesh.vertices.Select(v => Weigh(toRoot.MultiplyPoint3x4(v), index)).ToArray();
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * body.transform.localToWorldMatrix).ToArray();
            Object.DestroyImmediate(body.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(filter);
            var skin = body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = materials;
            skin.bones = bones.ToArray();
            skin.rootBone = bones[0];
            // Der Rahmen zählt ab dem Wurzelknochen. Etwas größer, damit schwingende Glieder nicht verschwinden.
            skin.localBounds = new Bounds(Vector3.up * .1f, new Vector3(1.1f, 1.2f, .8f));
        }

        static BoneWeight Weigh(Vector3 p, Dictionary<string, int> bones)
        {
            float x = Mathf.Abs(p.x);
            string side = p.x < 0f ? "Left_" : "Right_";
            // Der Toasterkopf ist starr, auch der Hebel an der Seite.
            if (p.y > .725f || p.y > .70f && x < .19f) return Blend(bones["Head"], bones["Head"], 0f);
            float arm = Step(.14f, .20f, x) * Step(.53f, .59f, p.y);
            if (arm > .5f) return Blend(bones[side + "UpperArm"], bones[side + "LowerArm"], Step(Elbow - .03f, Elbow + .03f, x), bones["Spine"], 1f - arm);
            if (arm > 0f) return Blend(bones["Spine"], bones[side + "UpperArm"], arm);
            if (p.y > .42f) return Blend(bones["Hips"], bones["Spine"], Step(.42f, .52f, p.y));
            float leg = Step(.42f, .32f, p.y);
            if (p.y > Knee + .05f) return Blend(bones["Hips"], bones[side + "UpperLeg"], leg);
            if (p.y > Ankle + .04f) return Blend(bones[side + "UpperLeg"], bones[side + "LowerLeg"], Step(Knee + .05f, Knee - .05f, p.y));
            return Blend(bones[side + "LowerLeg"], bones[side + "Foot"], Step(Ankle + .04f, Ankle - .01f, p.y));
        }

        static float Step(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        static BoneWeight Blend(int a, int b, float amount, int c = 0, float rest = 0f) => new BoneWeight
        {
            boneIndex0 = a, weight0 = (1f - amount) * (1f - rest),
            boneIndex1 = b, weight1 = amount * (1f - rest),
            boneIndex2 = c, weight2 = rest
        };
    }
}
