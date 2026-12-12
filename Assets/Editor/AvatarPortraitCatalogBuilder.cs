using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ImHuman.EditorTools
{
    internal sealed class AvatarPortraitCatalogBuilder : IPreprocessBuildWithReport
    {
        private const string AssetPath = "Assets/Resources/Presentation/AvatarPortraitAssets.asset";
        private const string Source = "Assets/SunboxGames/Avatars/Models/Avatars/";

        [InitializeOnLoadMethod]
        private static void Schedule() => EditorApplication.delayCall += EnsureCatalog;

        [MenuItem("I'm Human/Avatar preview/Refresh character catalog")]
        private static void EnsureCatalog()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            BuildCatalog();
        }

        private static bool BuildCatalog()
        {
            var male = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Male_Avatar.fbx");
            var female = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Female_Avatar.fbx");
            if (male == null || female == null) return false;
            var catalog = AssetDatabase.LoadAssetAtPath<AvatarPortraitAssets>(AssetPath);
            if (catalog != null && catalog.male == male && catalog.female == female) return true;
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AvatarPortraitAssets>();
                catalog.male = male;
                catalog.female = female;
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }
            else
            {
                catalog.male = male;
                catalog.female = female;
                EditorUtility.SetDirty(catalog);
            }
            AssetDatabase.SaveAssets();
            return true;
        }

        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (!BuildCatalog()) throw new BuildFailedException("Import the Sunbox avatar package before building.");
        }
    }
}
