using UnityEngine;

namespace ImHuman.Presentation
{
    // The turn marker follows a public seat, regardless of the actor's identity.
    public sealed class CrewTurnMarker : MonoBehaviour
    {
        private LineRenderer ring, beacon;
        private Material material;
        private Transform seat;
        private Camera view;

        public void PointAt(Transform actorSeat, Camera camera, bool responding)
        {
            if (actorSeat == null)
            {
                seat = null;
                if (ring != null) ring.enabled = beacon.enabled = false;
                return;
            }
            if (ring == null)
            {
                material = ShipRuntimeMaterials.CreateUnlit();
                ring = CreateStroke("Active seat ring", 48, .035f);
                beacon = CreateStroke("Active crew indicator", 4, .024f);
                beacon.SetPositions(new[]
                {
                    new Vector3(-.09f, .035f, 0), new Vector3(0, .095f, 0),
                    new Vector3(.09f, .035f, 0), Vector3.zero
                });
                for (int i = 0; i < ring.positionCount; i++)
                {
                    float angle = Mathf.PI * 2 * i / ring.positionCount;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * .64f, 0, Mathf.Sin(angle) * .64f));
                }
            }
            seat = actorSeat;
            view = camera;
            material.SetColor("_BaseColor", responding ? new Color(1f, .66f, .26f) : new Color(.25f, .9f, 1f));
            ring.enabled = beacon.enabled = true;
            ring.transform.position = seat.position + Vector3.up * .04f;
        }

        private LineRenderer CreateStroke(string label, int vertices, float width)
        {
            var stroke = new GameObject(label).AddComponent<LineRenderer>();
            stroke.transform.SetParent(transform, false);
            stroke.useWorldSpace = false;
            stroke.loop = true;
            stroke.positionCount = vertices;
            stroke.widthMultiplier = width;
            stroke.sharedMaterial = material;
            stroke.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return stroke;
        }

        private void LateUpdate()
        {
            if (seat == null || beacon == null) return;
            var head = seat.GetComponent<SpaceBuddySeatPreview>()?.Head;
            float height = head != null ? head.position.y + .94f : seat.position.y + 2.5f;
            float pulse = Mathf.Sin(Time.unscaledTime * 3f);
            beacon.transform.position = new Vector3(seat.position.x, height + .035f * pulse, seat.position.z);
            if (view != null) beacon.transform.rotation = view.transform.rotation;
            ring.widthMultiplier = .038f + .01f * pulse;
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
