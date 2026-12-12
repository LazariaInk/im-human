using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ImHuman.Presentation
{
    // Separate menu cast. The seated match models use their own rig and poses.
    public sealed class ShipMenuDance : MonoBehaviour
    {
        private const string ModelPath = "SpaceBuddy/SpaceBuddyPrepared";
        private MenuCrewFace menuFace;
        private MenuProfilePortrait profilePortrait;
        internal Texture ProfilePortrait => profilePortrait != null ? profilePortrait.Texture : null;
        private static readonly Vector3 Stage = ShipEmergencyStage.Deck;
        private static readonly Vector3 CameraOrigin = ShipEmergencyStage.Origin + new Vector3(1.49f, 1.55f, -3.05f);
        private ShipPreviewController ship;
        private GameObject dancer;
        private Transform hips;
        private SkinnedMeshRenderer dancerSkin;
        private Mesh groundMesh;
        private Vector3 stageOrigin, hipsOrigin;
        private ShipEmergencyStage emergencyStage;
        private ShipSecurityFeed securityFeed;
        private PlayableGraph graph;
        private AnimationClipPlayable motion;
        private float duration, elapsed;
        private Camera photoCamera;
        private int photoLook;
        internal bool PhotoPaused;
        private AnimationMixerPlayable photoMixer;
        private AnimationClipPlayable photoRestart;
        private float photoLoopLength;
        public bool PhotoHero { get; set; }
        internal bool CenteredMenu { get; set; }

        public float PreparePhotoLoop()
        {
            PhotoPaused = true;
            PhotoHero = true;
            photoLoopLength = Mathf.Min(10, duration - .5f);
            photoRestart = AnimationClipPlayable.Create(graph, motion.GetAnimationClip());
            photoMixer = AnimationMixerPlayable.Create(graph, 2);
            graph.Connect(motion, 0, photoMixer, 0);
            graph.Connect(photoRestart, 0, photoMixer, 1);
            var output = (AnimationPlayableOutput)graph.GetOutput(0);
            output.SetSourcePlayable(photoMixer);
            return photoLoopLength;
        }

        public void SamplePhotoLoop(float time)
        {
            elapsed = time;
            Update();
        }

        internal void ShowPhoto(Camera camera, int look)
        {
            photoCamera = camera;
            photoLook = look;
            if (dancer == null && !Build()) return;
            emergencyStage.Show();
            dancer.SetActive(true);
            enabled = true;
            FrameStage(true);
        }

        internal void SetPhotoLook(int look) { photoLook = look; FrameStage(true); }

        public void Show(ShipPreviewController controller)
        {
            ship = controller;
            if (dancer == null && !Build()) return;
            elapsed = 0;
            if (menuFace == null) menuFace = dancer.AddComponent<MenuCrewFace>();
            if (profilePortrait == null) profilePortrait = gameObject.AddComponent<MenuProfilePortrait>();
            var appearance = AvatarAppearance.Load(); appearance.miniFace = 0; appearance.useSunbox = false;
            menuFace.Refresh(appearance); profilePortrait.Refresh(appearance);
            emergencyStage.Show();
            var shader = Resources.Load<Shader>("Presentation/SecurityFeed");
            if (securityFeed == null && shader != null && shader.isSupported)
                securityFeed = new ShipSecurityFeed(ship.previewCamera, shader);
            dancer.SetActive(true);
            enabled = true;
            FrameStage(true);
        }

        public void Hide()
        {
            securityFeed?.Release();
            securityFeed = null;
            if (dancer != null) dancer.SetActive(false);
            emergencyStage?.Hide();
            enabled = false;
            if (ship != null) ship.CutToOverview();
        }

        private bool Build()
        {
            var prefab = Resources.Load<GameObject>(ModelPath);
            var clip = Resources.LoadAll<AnimationClip>(ModelPath).FirstOrDefault(asset => !asset.legacy && asset.length > 0);
            if (prefab == null || clip == null)
            {
                Debug.LogWarning("Ship menu could not load the Space Buddy dance.", this);
                return false;
            }

            emergencyStage ??= new ShipEmergencyStage();
            dancer = Instantiate(prefab, emergencyStage.Root);
            dancer.name = "Menu mascot · Space Buddy salsa";
            var animator = dancer.GetComponentInChildren<Animator>();
            var skin = dancerSkin = dancer.GetComponentInChildren<SkinnedMeshRenderer>();
            hips = dancer.GetComponentsInChildren<Transform>().FirstOrDefault(bone => bone.name.EndsWith("Hips", System.StringComparison.Ordinal));
            if (animator == null || skin == null || hips == null)
            {
                Destroy(dancer);
                dancer = null;
                emergencyStage.Hide();
                return false;
            }
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Ship menu salsa");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            motion = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "Space Buddy", animator).SetSourcePlayable(motion);
            duration = clip.length;
            graph.Play();
            graph.Evaluate(0);

            groundMesh = new Mesh { name = "Menu dance grounding" };
            skin.BakeMesh(groundMesh);
            Bounds body = groundMesh.bounds;
            float originalHeight = skin.transform.TransformVector(Vector3.up * body.size.y).magnitude;
            if (originalHeight > .001f) dancer.transform.localScale *= 1.85f / originalHeight;
            var eye = dancer.GetComponentsInChildren<Transform>().FirstOrDefault(bone => bone.name == "EyeL");
            if (eye != null && eye.parent != null)
            {
                Vector3 face = Vector3.ProjectOnPlane(eye.position - eye.parent.position, Vector3.up);
                Vector3 towardsCamera = Vector3.ProjectOnPlane(CameraOrigin - Stage, Vector3.up);
                if (face.sqrMagnitude > .0001f)
                    dancer.transform.rotation = Quaternion.FromToRotation(face, towardsCamera) * dancer.transform.rotation;
            }
            Vector3 feet = skin.transform.TransformPoint(new Vector3(body.center.x, body.min.y, body.center.z));
            dancer.transform.position += Stage - feet;
            stageOrigin = dancer.transform.position;
            hipsOrigin = hips.position;
            return true;
        }

        private void Update()
        {
            if (dancer == null || !dancer.activeSelf || !graph.IsValid()) return;
            if (!PhotoPaused) elapsed += Time.unscaledDeltaTime;
            dancer.transform.position = stageOrigin;
            if (photoMixer.IsValid())
            {
                const float overlap = .5f;
                float time = Mathf.Repeat(elapsed, photoLoopLength);
                float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01((time - photoLoopLength + overlap) / overlap));
                motion.SetTime(time + overlap);
                photoRestart.SetTime(Mathf.Max(0, time - photoLoopLength + overlap));
                photoMixer.SetInputWeight(0, 1 - blend);
                photoMixer.SetInputWeight(1, blend);
            }
            else motion.SetTime(elapsed % duration);
            graph.Evaluate(0);
            Vector3 travel = Vector3.ProjectOnPlane(hips.position - hipsOrigin, Vector3.up);
            dancer.transform.position += Vector3.ClampMagnitude(travel, .18f) - travel;
            dancerSkin.BakeMesh(groundMesh);
            float lowest = dancerSkin.transform.TransformPoint(groundMesh.bounds.min).y;
            dancer.transform.position += Vector3.up * (Stage.y - lowest);
            emergencyStage.Illuminate(elapsed);
            if (photoCamera != null) emergencyStage.PhotoLighting(photoLook, elapsed);
            if (PhotoHero) emergencyStage.PhotoLighting(0, 0);
            securityFeed?.Resize();
            FrameStage(false);
        }

        public void DrawFeed() => securityFeed?.Draw(elapsed, false);
        internal void CanvasFeed(UnityEngine.UI.RawImage image)
        {
            securityFeed?.Sample(elapsed);
            securityFeed?.UseCanvasOutput();
            image.texture = securityFeed?.Texture;
            image.material = securityFeed?.Filter;
            image.enabled = securityFeed != null;
        }

        private void FrameStage(bool cut)
        {
            if (photoCamera != null)
            {
                var deck = ShipEmergencyStage.Deck;
                Vector3 offset = photoLook == 2 ? new Vector3(.91f, 1.52f, -2.6f) :
                    photoLook == 1 ? new Vector3(1.65f, 1.12f, -3.9f) : new Vector3(1.7f, 1.55f, -5f);
                photoCamera.fieldOfView = photoLook == 2 ? 31 : 39;
                photoCamera.transform.position = deck + offset;
                Vector3 photoFocus = deck + Vector3.up * (photoLook == 2 ? 1.30f : 1.12f);
                if (PhotoHero)
                {
                    photoCamera.fieldOfView = 36;
                    photoCamera.transform.position = deck + new Vector3(1.3f, 1.45f, -4.2f);
                    Vector3 forward = photoFocus - photoCamera.transform.position;
                    photoFocus -= Vector3.Cross(Vector3.up, forward).normalized * 1.05f;
                }
                photoCamera.transform.LookAt(photoFocus);
                return;
            }
            float orbit = Mathf.Sin(elapsed * .19f) * .18f;
            Vector3 eye = CameraOrigin + Vector3.right * orbit;
            Vector3 focus = Stage + Vector3.up * 1.31f;
            Vector3 right = Vector3.Cross(Vector3.up, focus - eye).normalized;
            ship.FrameMenu(eye, focus - right * (CenteredMenu ? .08f : 1.16f), cut);
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            securityFeed?.Release();
            if (groundMesh != null) Destroy(groundMesh);
            emergencyStage?.Dispose();
        }
    }
}
