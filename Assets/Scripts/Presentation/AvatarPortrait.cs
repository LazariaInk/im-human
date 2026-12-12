using System;
using System.Collections.Generic;
using System.Linq;
using Sunbox.Avatars;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImHuman.Presentation
{
    internal sealed class AvatarPortrait : MonoBehaviour
    {
        private readonly List<UnityEngine.Object> assets = new();

        internal static bool TryCreate(Transform parent, AvatarAppearance appearance, out AvatarPortrait portrait)
        {
            portrait = null;
            var catalog = Resources.Load<AvatarPortraitAssets>("Presentation/AvatarPortraitAssets");
            var parts = Resources.Load<AvatarReferences>("AvatarReferences");
            GameObject prefab = catalog == null ? null : appearance.head == 1 ? catalog.female : catalog.male;
            if (prefab == null || parts == null) return false;

            var source = Instantiate(prefab);
            var output = new GameObject("Custom HUMAN portrait");
            var instance = output.AddComponent<AvatarPortrait>();
            try
            {
                var skin = source.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(renderer => renderer.sharedMesh != null)
                    .OrderByDescending(renderer => renderer.sharedMesh.vertexCount).First();
                var head = skin.bones.First(bone => bone != null && bone.name == "Head");
                Shape(skin, appearance.eyeSize, Constants.EYESIZE_MIN, Constants.EYESIZE_MAX);
                Shape(skin, appearance.nose, Constants.NOSELENGTH_MIN, Constants.NOSELENGTH_MAX);
                Shape(skin, appearance.mouth, Constants.LIPSWIDTH_MIN, Constants.LIPSWIDTH_MAX);
                var mesh = ExtractHead(source.transform, skin, head);
                instance.assets.Add(mesh);
                output.AddComponent<MeshFilter>().sharedMesh = mesh;

                var skinMaterial = Pick(appearance.head == 1 ? parts.FemaleSkinMaterials : parts.MaleSkinMaterials, appearance.skin);
                var eyeMaterial = Pick(parts.EyeMaterials, appearance.eyes);
                output.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials.Select((material, index) =>
                    ConvertMaterial(index == Constants.SKIN_MATERIAL_SLOT ? skinMaterial ?? material :
                        index == Constants.EYE_MATERIAL_SLOT ? eyeMaterial ?? material : material, instance.assets)).ToArray();

                var hairItem = appearance.hair == 0 ? null :
                    Resources.Load<HairItem>($"Hair/HairItem_{Mathf.Clamp(appearance.hair, 1, 7):00}");
                if (hairItem != null && hairItem.HairMesh != null)
                {
                    var hair = Instantiate(hairItem.HairMesh, output.transform);
                    hair.transform.SetLocalPositionAndRotation(Vector3.zero,
                        (source.transform.worldToLocalMatrix * head.localToWorldMatrix).rotation);
                    hair.transform.localScale = Vector3.one;
                    var hairRenderers = hair.GetComponentsInChildren<Renderer>(true);
                    foreach (var renderer in hairRenderers)
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                            ConvertMaterial(material, instance.assets)).ToArray();
                    bool longHair = appearance.hair is 2 or 5 or 6;
                    FitHair(hair.transform, hairRenderers, mesh.bounds, longHair ? 1.15f : .65f,
                        appearance.hair == 6 ? 1.12f : 1f);
                }

                output.transform.SetParent(parent, false);
                output.transform.SetLocalPositionAndRotation(new Vector3(2.2982f, -91.036f, -26.573f),
                    Quaternion.Euler(16.001f, 3.6f, 2.099f));
                output.transform.localScale = new Vector3(92.11837f, 86.92469f, 71.1664f);
                portrait = instance;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not assemble avatar portrait: " + error.Message);
                Release(output);
                return false;
            }
            finally
            {
                source.SetActive(false);
                Release(source);
            }
        }

        private static T Pick<T>(T[] items, int index) where T : UnityEngine.Object =>
            items != null && items.Length > 0 ? items[Mathf.Clamp(index, 0, items.Length - 1)] : null;

        private static void Shape(SkinnedMeshRenderer skin, float amount, int negative, int positive)
        {
            if (negative >= skin.sharedMesh.blendShapeCount || positive >= skin.sharedMesh.blendShapeCount) return;
            amount = Mathf.Clamp(amount, -100, 100);
            skin.SetBlendShapeWeight(negative, Mathf.Max(0, -amount));
            skin.SetBlendShapeWeight(positive, Mathf.Max(0, amount));
        }
        internal static Mesh ExtractHead(Transform root, SkinnedMeshRenderer renderer, Transform head)
        {
            var baked = new Mesh();
            try
            {
                renderer.BakeMesh(baked);
                Matrix4x4 toAvatar = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Matrix4x4 normalMatrix = toAvatar.inverse.transpose;
                var sourcePositions = baked.vertices.Select(toAvatar.MultiplyPoint3x4).ToArray();
                if (sourcePositions.Length == 0)
                    throw new InvalidOperationException("The imported avatar could not be baked.");
                float top = sourcePositions.Max(vertex => vertex.y);
                float bottom = sourcePositions.Min(vertex => vertex.y);
                float height = top - bottom;
                if (height < .001f)
                    throw new InvalidOperationException("The imported avatar has no vertical extent.");
                // The FBX humanoid head pivot can sit above the visible face after retargeting.
                // Keep the cutoff within the head-sized band of the baked avatar.
                float cut = Mathf.Clamp(root.InverseTransformPoint(head.position).y,
                    top - height * .18f, top - height * .155f);
                var sourceNormals = baked.normals;
                var sourceUv = baked.uv;
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var uv = new List<Vector2>();
                var remap = new Dictionary<int, int>();
                var submeshes = new List<int[]>();
                for (int sub = 0; sub < baked.subMeshCount; sub++)
                {
                    int[] triangles = baked.GetTriangles(sub);
                    var indices = new List<int>();
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        if (sourcePositions[triangles[i]].y < cut || sourcePositions[triangles[i + 1]].y < cut ||
                            sourcePositions[triangles[i + 2]].y < cut) continue;
                        for (int corner = 0; corner < 3; corner++)
                        {
                            int index = triangles[i + corner];
                            if (!remap.TryGetValue(index, out int mapped))
                            {
                                mapped = vertices.Count;
                                remap.Add(index, mapped);
                                vertices.Add(sourcePositions[index]);
                                normals.Add(normalMatrix.MultiplyVector(sourceNormals[index]).normalized);
                                uv.Add(sourceUv[index]);
                            }
                            indices.Add(mapped);
                        }
                    }
                    submeshes.Add(indices.ToArray());
                }
                if (vertices.Count < 40)
                    throw new InvalidOperationException($"Too little head geometry extracted ({vertices.Count} vertices, Y {bottom:F3}–{top:F3}, cut {cut:F3}).");
                var mesh = new Mesh { name = "Sunbox head geometry", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = submeshes.Count;
                for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
            finally { Release(baked); }
        }

        internal static void FitHair(Transform hair, Renderer[] renderers, Bounds head, float heightRatio, float volumeScale)
        {
            if (renderers.Length == 0) return;
            Bounds bounds = HairBounds(renderers);
            if (bounds.size.x < .001f) return;
            float fit = Mathf.Min(head.size.x * 1.13f / bounds.size.x,
                head.size.y * heightRatio / Mathf.Max(.001f, bounds.size.y));
            hair.localScale *= fit * volumeScale;
            bounds = HairBounds(renderers);
            hair.localPosition += new Vector3(head.center.x - bounds.center.x,
                head.max.y + head.size.y * .055f - bounds.max.y,
                head.center.z - bounds.center.z - head.size.z * .07f);
        }

        private static Bounds HairBounds(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        internal static Material ConvertMaterial(Material source, List<UnityEngine.Object> assets)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            assets.Add(material);
            if (source != null)
            {
                if (source.HasProperty("_MainTex")) material.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
                if (source.HasProperty("_Color")) material.SetColor("_BaseColor", source.GetColor("_Color"));
            }
            material.SetFloat("_Smoothness", .22f);
            return material;
        }

        private void OnDestroy()
        {
            foreach (var asset in assets) Release(asset);
        }

        private static void Release(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
