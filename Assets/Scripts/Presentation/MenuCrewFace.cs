using System.Linq;
using UnityEngine;

namespace ImHuman.Presentation
{
    // The animated menu model uses the prepared head/visor rig, without seated idle.
    internal sealed class MenuCrewFace : MonoBehaviour
    {
        private SpaceBuddyHelmet helmet;
        private string applied;

        internal void Refresh(AvatarAppearance appearance)
        {
            string key = JsonUtility.ToJson(appearance);
            if (applied == key) return;
            if (helmet == null)
            {
                var bones = GetComponentsInChildren<Transform>(true);
                var head = bones.FirstOrDefault(t => t.name.EndsWith("_Head", System.StringComparison.Ordinal));
                var hinge = bones.FirstOrDefault(t => t.name == "VisorHinge");
                if (head == null || hinge == null) { Debug.LogWarning("Menu model has no prepared helmet rig.", this); return; }
                helmet = gameObject.AddComponent<SpaceBuddyHelmet>();
                helmet.Configure(head, hinge, transform, null);
            }
            if (!helmet.ApplyAppearance(appearance)) { Debug.LogWarning("Menu could not load the saved character face.", this); return; }
            helmet.ShowMenuHumanThroughGlass(); applied = key;
        }
    }
}
