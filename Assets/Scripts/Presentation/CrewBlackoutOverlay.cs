using UnityEngine;
namespace ImHuman.Presentation
{
    internal sealed class CrewBlackoutOverlay : MonoBehaviour
    {
        internal float Opacity;
        private void OnGUI()
        {
            if (Opacity <= 0) return;
            var old = GUI.color;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -10000;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(0, 0, 0, Opacity);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.matrix = matrix;
            GUI.depth = depth;
        }
    }
}
