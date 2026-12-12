using UnityEngine;

namespace ImHuman.Presentation
{
    internal static class ShipRuntimeMaterials
    {
        internal static Material CreateUnlit()
        {
            var template = Resources.Load<Material>("Presentation/ShipUnlitRuntime");
            return template != null
                ? new Material(template)
                : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        }
    }
}
