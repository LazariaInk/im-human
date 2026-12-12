using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImHuman.Presentation
{
    // Standalone promotional scene. No match controller, network, menus or text overlays.
    public sealed class MenuPhotoStudio : MonoBehaviour
    {
        [Range(0, 2)] public int look;
        private ShipMenuDance dance;
        private int appliedLook = -1;

        private void Start()
        {
            var cameraObject = new GameObject("Photo camera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.004f, .008f, .017f);
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 30;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            dance = gameObject.AddComponent<ShipMenuDance>();
            dance.ShowPhoto(camera, look);
            appliedLook = look;
            Debug.Log("Photo studio: 1/2/3 change look, Space freezes dance, F9 saves a clean PNG in Screenshots/Web.");
        }

        private void Update()
        {
            if (dance == null) return;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) look = 0;
                if (keys.digit2Key.wasPressedThisFrame) look = 1;
                if (keys.digit3Key.wasPressedThisFrame) look = 2;
                if (keys.spaceKey.wasPressedThisFrame) dance.PhotoPaused = !dance.PhotoPaused;
                if (keys.f9Key.wasPressedThisFrame) Capture();
            }
            if (look != appliedLook) { appliedLook = look; dance.SetPhotoLook(look); }
        }

        private void Capture()
        {
            string root = Application.isEditor ? Directory.GetCurrentDirectory() : Application.persistentDataPath;
            string directory = Path.Combine(root, "Screenshots", "Web");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, $"astronaut-{look + 1}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
            ScreenCapture.CaptureScreenshot(path, 2);
            Debug.Log("Photo requested: " + path);
        }
    }
}
