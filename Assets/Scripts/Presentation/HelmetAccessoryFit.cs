using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImHuman.Presentation
{
    internal sealed class HelmetAccessoryFit : MonoBehaviour
    {
        private readonly List<Mesh> ownedMeshes = new();

        private struct Vertex
        {
            internal Vector3 Position, Normal, HelmetPosition;
            internal Vector2 Uv;

            internal static Vertex Interpolate(Vertex a, Vertex b, float t) => new Vertex
            {
                Position = Vector3.LerpUnclamped(a.Position, b.Position, t),
                Normal = Vector3.LerpUnclamped(a.Normal, b.Normal, t),
                HelmetPosition = Vector3.LerpUnclamped(a.HelmetPosition, b.HelmetPosition, t),
                Uv = Vector2.LerpUnclamped(a.Uv, b.Uv, t)
            };
        }

        internal void Fit(GameObject accessory, Transform helmet, Bounds visor)
        {
            if (accessory == null) return;
            foreach (var renderer in accessory.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var baked = new Mesh();
                renderer.BakeMesh(baked);
                var mesh = Clip(baked, helmet.worldToLocalMatrix * renderer.transform.localToWorldMatrix, visor);
                Destroy(baked);
                var part = new GameObject(renderer.name + " · fitted");
                part.transform.SetParent(renderer.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var fitted = part.AddComponent<MeshRenderer>();
                fitted.sharedMaterials = renderer.sharedMaterials;
                fitted.shadowCastingMode = renderer.shadowCastingMode;
                fitted.receiveShadows = renderer.receiveShadows;
                renderer.enabled = false;
                ownedMeshes.Add(mesh);
            }

            foreach (var filter in accessory.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || ownedMeshes.Contains(filter.sharedMesh)) continue;
                var mesh = Clip(filter.sharedMesh, helmet.worldToLocalMatrix * filter.transform.localToWorldMatrix, visor);
                filter.sharedMesh = mesh;
                ownedMeshes.Add(mesh);
            }
        }

        // The visor glass is wider than the hole in the helmet shell: its bounds reach over the red rim.
        // Cutting at the glass size let hair tufts cover the rim, so the cut sits on the rim's inner edge,
        // and the helmet always appears in front of the hair (like a higher z-index).
        internal const float OpeningInsetX = .90f, OpeningInsetY = .86f;

        private static Mesh Clip(Mesh source, Matrix4x4 toHelmet, Bounds visor)
        {
            const int sides = 32;
            float radiusX = Mathf.Max(.001f, visor.extents.x * OpeningInsetX);
            float radiusY = Mathf.Max(.001f, visor.extents.y * OpeningInsetY);
            var planes = new List<Plane>(sides + 2);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2f * Mathf.PI / sides);
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                Vector3 inward = new Vector3(-x / radiusX, -y / radiusY, 0).normalized;
                planes.Add(new Plane(inward, visor.center + new Vector3(x * radiusX, y * radiusY, 0)));
            }
            planes.Add(new Plane(Vector3.forward, new Vector3(0, 0, visor.min.z - visor.size.z * .80f)));
            planes.Add(new Plane(Vector3.back, new Vector3(0, 0, visor.max.z)));

            var positions = source.vertices;
            var normals = source.normals;
            var uvs = source.uv;
            var input = new Vertex[positions.Length];
            for (int i = 0; i < input.Length; i++)
                input[i] = new Vertex
                {
                    Position = positions[i],
                    Normal = normals.Length == positions.Length ? normals[i] : Vector3.up,
                    HelmetPosition = toHelmet.MultiplyPoint3x4(positions[i]),
                    Uv = uvs.Length == positions.Length ? uvs[i] : Vector2.zero
                };

            var vertices = new List<Vector3>();
            var clippedNormals = new List<Vector3>();
            var clippedUvs = new List<Vector2>();
            var submeshes = new List<int>[source.subMeshCount];
            var polygon = new List<Vertex>(12);
            var scratch = new List<Vertex>(12);

            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var output = submeshes[sub] = new List<int>();
                var triangles = source.GetTriangles(sub);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    polygon.Clear();
                    for (int corner = 0; corner < 3; corner++) polygon.Add(input[triangles[i + corner]]);
                    foreach (var plane in planes)
                    {
                        if (polygon.Count < 3) break;
                        ClipPolygon(polygon, scratch, plane);
                        (polygon, scratch) = (scratch, polygon);
                    }
                    if (polygon.Count < 3) continue;

                    int start = vertices.Count;
                    foreach (var vertex in polygon)
                    {
                        vertices.Add(vertex.Position);
                        clippedNormals.Add(vertex.Normal.normalized);
                        clippedUvs.Add(vertex.Uv);
                    }
                    for (int corner = 1; corner < polygon.Count - 1; corner++)
                    {
                        output.Add(start);
                        output.Add(start + corner);
                        output.Add(start + corner + 1);
                    }
                }
            }

            var mesh = new Mesh { name = source.name + " inside helmet", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(clippedNormals);
            mesh.SetUVs(0, clippedUvs);
            mesh.subMeshCount = submeshes.Length;
            for (int sub = 0; sub < submeshes.Length; sub++) mesh.SetTriangles(submeshes[sub], sub, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void ClipPolygon(List<Vertex> input, List<Vertex> output, Plane plane)
        {
            output.Clear();
            Vertex previous = input[input.Count - 1];
            float previousDistance = plane.GetDistanceToPoint(previous.HelmetPosition);
            foreach (var vertex in input)
            {
                float distance = plane.GetDistanceToPoint(vertex.HelmetPosition);
                if ((distance >= 0) != (previousDistance >= 0))
                    output.Add(Vertex.Interpolate(previous, vertex, previousDistance / (previousDistance - distance)));
                if (distance >= 0) output.Add(vertex);
                previous = vertex;
                previousDistance = distance;
            }
        }

        private void OnDestroy()
        {
            foreach (var mesh in ownedMeshes) Destroy(mesh);
        }
    }
}
