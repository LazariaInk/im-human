using System;
using System.Collections.Generic;
using System.Linq;
using ImHuman.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImHuman.EditorTools
{
    internal static class AvatarHelmetPreview
    {
        private const string Package = "Assets/SunboxGames/Avatars";
        private const string PreviewName = "Sunbox avatar head preview";
        private static readonly List<UnityEngine.Object> Generated = new();

        [MenuItem("I'm Human/Avatar preview/Show masculine head %#&F7")]
        private static void Masculine() => Show("Male", "01");

        [MenuItem("I'm Human/Avatar preview/Show feminine head")]
        private static void Feminine() => Show("Female", "07");

        [MenuItem("I'm Human/Avatar preview/Select head for editing")]
        private static void SelectHeadForEditing()
        {
            var preview = GameObject.Find(PreviewName);
            if (preview == null)
            {
                Debug.LogWarning("Open a head preview before selecting it for editing.");
                return;
            }
            Selection.activeGameObject = preview;
            var sceneView = EditorWindow.GetWindow<SceneView>();
            sceneView.Show();
            sceneView.Focus();
            sceneView.FrameSelected();
            Tools.current = Tool.Move;
        }

        private static void Show(string style, string hairId)
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("Start Play and choose Demo offline before previewing a head.");
                return;
            }
            var ship = UnityEngine.Object.FindAnyObjectByType<ShipPreviewController>();
            var demo = ship != null ? ship.GetComponent<LocalTurnDemo>() : null;
            if (demo == null || !demo.isActiveAndEnabled || ship.OnlineMode)
            {
                Debug.LogWarning("Choose Demo offline to preview a head.");
                return;
            }
            var buddy = ship.seats.Select(seat => seat.GetComponent<SpaceBuddySeatPreview>())
                .FirstOrDefault(candidate => candidate != null && candidate.PreviewActive);
            if (buddy == null) return;
            var portrait = buddy.Head.Find("Human portrait - reveal only");
            if (portrait == null) return;

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Package + "/Models/Avatars/" + style + "_Avatar.fbx");
            var hairAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Package + "/Models/Hair/Hair_" + hairId + ".fbx");
            if (asset == null || hairAsset == null) throw new InvalidOperationException("Sunbox avatar package is missing.");
            var source = UnityEngine.Object.Instantiate(asset);
            var preview = new GameObject(PreviewName);
            var pendingAssets = new List<UnityEngine.Object>();
            try
            {
                var skin = source.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .OrderByDescending(renderer => renderer.sharedMesh.vertexCount).First();
                var headBone = skin.bones.FirstOrDefault(bone => bone != null &&
                    (bone.name.Equals("Head", StringComparison.OrdinalIgnoreCase) ||
                     bone.name.EndsWith(":Head", StringComparison.OrdinalIgnoreCase) ||
                     bone.name.EndsWith("_Head", StringComparison.OrdinalIgnoreCase)));
                if (headBone == null) throw new InvalidOperationException("Sunbox head bone was not found.");
                var skinMaterial = AssetDatabase.LoadAssetAtPath<Material>(Package + "/Materials/Skin/Skin_" + style + "_01.mat");
                var eyeMaterial = AssetDatabase.LoadAssetAtPath<Material>(Package + "/Materials/Eyes/Eyes_Brown01.mat");
                Mesh mesh = ExtractHead(source.transform, skin, headBone);
                pendingAssets.Add(mesh);
                preview.AddComponent<MeshFilter>().sharedMesh = mesh;
                var materials = skin.sharedMaterials.Select((material, index) =>
                    ConvertMaterial(index == 0 && skinMaterial != null ? skinMaterial :
                        index == 5 && eyeMaterial != null ? eyeMaterial : material, pendingAssets)).ToArray();
                preview.AddComponent<MeshRenderer>().sharedMaterials = materials;

                var hair = UnityEngine.Object.Instantiate(hairAsset, preview.transform);
                var headMatrix = source.transform.worldToLocalMatrix * headBone.localToWorldMatrix;
                hair.transform.SetLocalPositionAndRotation(Vector3.zero, headMatrix.rotation);
                hair.transform.localScale = Vector3.one;
                var hairRenderers = hair.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in hairRenderers)
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(material => ConvertMaterial(material, pendingAssets)).ToArray();
                FitHair(hair.transform, hairRenderers, mesh.bounds);

                demo.StopForArtPreview();
                Transform oldPreview = portrait.Find(PreviewName);
                if (oldPreview != null) UnityEngine.Object.DestroyImmediate(oldPreview.gameObject);
                ReleaseGenerated();
                foreach (Transform child in portrait) child.gameObject.SetActive(false);
                preview.transform.SetParent(portrait, false);
                preview.transform.localPosition = new Vector3(2.2982f, -91.036f, -26.573f);
                preview.transform.localRotation = Quaternion.Euler(16.001f, 3.6f, 2.099f);
                preview.transform.localScale = new Vector3(92.11837f, 86.92469f, 71.1664f);
                buddy.Helmet.SetOpen(1, true);
                ship.FocusSeat(buddy.transform);
                Generated.AddRange(pendingAssets);
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
                Debug.Log("Sunbox head fitted in Space Buddy: " + style + ", hair " + hairId + ".");
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(preview);
                foreach (var generated in pendingAssets) UnityEngine.Object.DestroyImmediate(generated);
                throw;
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        private static Mesh ExtractHead(Transform root, SkinnedMeshRenderer renderer, Transform head)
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
            finally { UnityEngine.Object.DestroyImmediate(baked); }
        }

        private static void FitHair(Transform hair, Renderer[] renderers, Bounds head)
        {
            if (renderers.Length == 0) return;
            Bounds bounds = HairBounds(renderers);
            if (bounds.size.x < .001f) return;
            float fit = Mathf.Min(head.size.x * 1.13f / bounds.size.x,
                head.size.y * .65f / Mathf.Max(.001f, bounds.size.y));
            hair.localScale *= fit;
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

        private static Material ConvertMaterial(Material source, List<UnityEngine.Object> assets)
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

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            ReleaseGenerated();
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private static void ReleaseGenerated()
        {
            foreach (var generated in Generated)
                if (generated != null) UnityEngine.Object.DestroyImmediate(generated);
            Generated.Clear();
        }
    }
}
