using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEngine;

namespace ImHuman.EditorTools
{
    public static class SpaceBuddyImportRepair
    {
        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess() || SessionState.GetBool("SpaceBuddy.EmptyPrimitiveRepair.v1", false)) return;
            EditorApplication.delayCall += Repair;
        }
        [MenuItem("I'm Human/Restore Space Buddy models")]
        public static void Repair()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += Repair; return; }
            SessionState.SetBool("SpaceBuddy.EmptyPrimitiveRepair.v1", true);
            try
            {
                const string path = "Assets/Resources/SpaceBuddy/SpaceBuddyPrepared.glb";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) throw new InvalidOperationException("Prepared Space Buddy still fails native Unity import.");
                int restored = 0;
                if (EditorApplication.isPlaying)
                {
                    foreach (var seat in UnityEngine.Object.FindObjectsByType<SpaceBuddySeatPreview>())
                    { seat.Apply(); if (seat.PreviewActive) restored++; }
                }
                Directory.CreateDirectory("AssetReview/VintageCrew");
                File.WriteAllText("AssetReview/VintageCrew/import-repair.txt", "PASS native Unity import: " + prefab.name + "\nActive Space Buddy seats in Play: " + restored + "\n");
                Debug.Log("Space Buddy import restored. Active crew: " + restored);
                if (restored == 6) VintageCrewReview.CaptureRuntime();
            }
            catch (Exception e)
            {
                File.WriteAllText("AssetReview/VintageCrew/import-repair.txt", "FAIL: " + e);
                Debug.LogException(e);
            }
        }
    }
}
