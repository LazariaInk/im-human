using UnityEngine;

namespace ImHuman.Presentation
{
    // The face is drawn by the glass material itself so it stays flush from every angle.
    public sealed class AiHelmetMonitor : MonoBehaviour
    {
        private static readonly int FaceState = Shader.PropertyToID("_FaceState");
        private static readonly int FaceBlink = Shader.PropertyToID("_FaceBlink");
        private static readonly int FaceTime = Shader.PropertyToID("_FaceTime");

        private Material display;
        private GameObject panel;
        private Vector2 expression, targetExpression;
        private float clock;

        public void Configure(Transform head)
        {
            var shader = Resources.Load<Shader>("Presentation/AiHelmetDisplay");
            if (shader == null) return;
            display = new Material(shader) { name = "Space Buddy AI display" };
            panel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            panel.name = "Rounded AI display";
            panel.transform.SetParent(head, false);
            panel.transform.SetLocalPositionAndRotation(new Vector3(.09f, 11.01f, 2.85f), Quaternion.identity);
            panel.transform.localScale = new Vector3(17.33512f, 16.09806f, 18.50766f);
            panel.GetComponent<Renderer>().sharedMaterial = display;
            Release(panel.GetComponent<Collider>());
            panel.SetActive(false);
        }

        public void SetVisible(bool value)
        {
            if (panel == null || panel.activeSelf == value) return;
            if (value)
            {
                clock = 0;
                expression = targetExpression;
                UpdateDisplay(1);
            }
            panel.SetActive(value);
        }

        public void SetExpression(bool fooledVoters, bool identified)
        {
            targetExpression = identified ? Vector2.up : fooledVoters ? Vector2.right : Vector2.zero;
        }

        private void LateUpdate()
        {
            if (panel == null || !panel.activeSelf) return;
            clock += Time.deltaTime;
            expression = Vector2.MoveTowards(expression, targetExpression, Time.deltaTime * 5f);
            float phase = Mathf.Repeat(clock + .9f, 4.7f);
            float blink = Mathf.SmoothStep(.08f, 1, Mathf.Abs(phase - .09f) / .09f);
            UpdateDisplay(blink);
        }

        private void UpdateDisplay(float blink)
        {
            display.SetVector(FaceState, new Vector4(expression.x, expression.y, 0, 0));
            display.SetFloat(FaceBlink, blink);
            display.SetFloat(FaceTime, clock);
        }

        private void OnDestroy()
        {
            Release(panel);
            Release(display);
        }

        private static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
