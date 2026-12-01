using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Legt einen Animator Controller mit den Parametern an, die FigurRig im Spiel setzt:
    /// Tempo (float), Sprint (bool), Redet (bool), Vape (trigger).
    /// Zustände: Bewegung (Blend Tree über Tempo: Stehen, Gehen, Rennen), Reden, Vape.
    /// Die Clips sind leer: eigene Animationen in die Felder ziehen, fertig.
    /// </summary>
    public static class FigurenAnimator
    {
        const string Pfad = "Assets/Resources/Figuren/Figur.controller";

        [MenuItem("Deutschland/Animator-Vorlage für Figuren", priority = 24)]
        static void Erzeugen()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Pfad));
            if (File.Exists(Pfad) && !EditorUtility.DisplayDialog("Animator-Vorlage",
                    "Figur.controller gibt es schon. Überschreiben?", "Überschreiben", "Abbrechen"))
                return;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Pfad);
            ctrl.AddParameter("Tempo", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Sprint", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Redet", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Vape", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var bewegung = ctrl.CreateBlendTreeInController("Bewegung", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Tempo";
            tree.useAutomaticThresholds = false;
            tree.AddChild(null, 0f);   // Stehen
            tree.AddChild(null, 5f);   // Gehen (walkSpeed)
            tree.AddChild(null, 8.5f); // Rennen (sprintSpeed)
            sm.defaultState = bewegung;

            var reden = sm.AddState("Reden");
            var hin = bewegung.AddTransition(reden);
            hin.hasExitTime = false;
            hin.duration = 0.15f;
            hin.AddCondition(AnimatorConditionMode.If, 0f, "Redet");
            var zurueck = reden.AddTransition(bewegung);
            zurueck.hasExitTime = false;
            zurueck.duration = 0.2f;
            zurueck.AddCondition(AnimatorConditionMode.IfNot, 0f, "Redet");

            var vape = sm.AddState("Vape");
            var zug = sm.AddAnyStateTransition(vape);
            zug.hasExitTime = false;
            zug.duration = 0.1f;
            zug.AddCondition(AnimatorConditionMode.If, 0f, "Vape");
            var fertig = vape.AddTransition(bewegung);
            fertig.hasExitTime = true;
            fertig.exitTime = 0.95f;
            fertig.duration = 0.2f;

            AssetDatabase.SaveAssets();
            Selection.activeObject = ctrl;
            EditorUtility.DisplayDialog("Animator-Vorlage",
                "Angelegt: " + Pfad + "\n\nIm Blend Tree \"Bewegung\" die Clips für Stehen, Gehen und Rennen eintragen, " +
                "dazu Reden und Vape. Dann den Controller am Animator deines Figuren-Prefabs setzen.", "OK");
        }
    }
}
