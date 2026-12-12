using System;
using System.IO;
using ImHuman.Presentation;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ImHuman.EditorTools
{
    [InitializeOnLoad]
    public static class WebDanceExport
    {
        private const string Request = "Temp/WebDanceExport.request";
        private const string DirectoryName = "Screenshots/Web/Video";
        private static MediaEncoder mp4, webm;
        private static Camera camera;
        private static ShipMenuDance dance;
        private static RenderTexture target;
        private static Texture2D frame;
        private static int index, count, warmup;
        private static float duration;
        private static string folder;
        private static double started;

        static WebDanceExport() { EditorApplication.update += Tick; }

        [MenuItem("I'm Human/Export website dance loop %#F10")]
        public static void Queue()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Open a WebPhoto scene and enter Play Mode first."); return; }
            File.WriteAllText(Request, "capture");
        }

        private static void Begin()
        {
            dance = UnityEngine.Object.FindAnyObjectByType<ShipMenuDance>();
            var studio = UnityEngine.Object.FindAnyObjectByType<MenuPhotoStudio>();
            if (dance == null || studio == null) throw new InvalidOperationException("A running WebPhoto scene is required.");
            camera = studio.GetComponentInChildren<Camera>();
            folder = Path.Combine(DirectoryName, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            duration = dance.PreparePhotoLoop();
            count = Mathf.RoundToInt(duration * 30);
            target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            target.Create();
            frame = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            var track = new VideoTrackAttributes { width = 1280, height = 720, frameRate = new MediaRational(30), includeAlpha = false };
            mp4 = new MediaEncoder(Path.Combine(folder, "astronaut-loop.mp4"), track);
            webm = new MediaEncoder(Path.Combine(folder, "astronaut-loop.webm"), track);
            camera.aspect = 16f / 9;
            index = 0;
            warmup = 3;
            started = EditorApplication.timeSinceStartup;
            File.WriteAllText(Path.Combine(folder, "status.txt"), "CAPTURING");
        }

        private static void Tick()
        {
            try
            {
                if (frame == null)
                {
                    if (!File.Exists(Request) || !EditorApplication.isPlaying) return;
                    try { File.Delete(Request); } catch (IOException) { return; }
                    Begin();
                }
                if (!EditorApplication.isPlaying || dance == null || camera == null) throw new InvalidOperationException("Capture interrupted.");
                if (warmup > 0) { dance.SamplePhotoLoop(0); warmup--; return; }
                dance.SamplePhotoLoop(index * duration / count);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0, false);
                frame.Apply(false);
                RenderTexture.active = previous;
                if (index == 0 || index == count / 2 || index == count - 1)
                    File.WriteAllBytes(Path.Combine(folder, $"check-{index:000}.png"), frame.EncodeToPNG());
                if (index == count / 2) File.WriteAllBytes(Path.Combine(folder, "astronaut-poster.jpg"), frame.EncodeToJPG(90));
                if (!mp4.AddFrame(frame) || !webm.AddFrame(frame)) throw new InvalidOperationException("Video encoder rejected a frame.");
                index++;
                if (index % 30 == 0) File.WriteAllText(Path.Combine(folder, "status.txt"), $"CAPTURING {index}/{count}");
                if (index < count) return;
                Finish();
                File.WriteAllText(Path.Combine(folder, "status.txt"), $"COMPLETE\n1280x720, 30fps, {count / 30f:0.###} seconds, silent\n{count} frames\nCapture time: {EditorApplication.timeSinceStartup - started:0.0}s");
                Debug.Log("Website dance loop exported: " + Path.GetFullPath(folder));
            }
            catch (Exception error)
            {
                Finish();
                if (folder != null) File.WriteAllText(Path.Combine(folder, "status.txt"), "FAILED: " + error);
                Debug.LogException(error);
            }
        }

        private static void Finish()
        {
            mp4?.Dispose(); mp4 = null;
            webm?.Dispose(); webm = null;
            if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); target = null; }
            if (frame != null) { UnityEngine.Object.DestroyImmediate(frame); frame = null; }
        }
    }
}
