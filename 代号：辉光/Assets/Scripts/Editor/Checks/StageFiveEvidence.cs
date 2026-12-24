using System.IO;
using UnityEngine;
using UnityEngine.UI;

// 批处理没有可见的 Game 窗口。临时把实际运行中的 Canvas 渲染到纹理，截完马上复原。
public static class StageFiveEvidence
{
    public static void Capture(string name)
    {
        Capture(name, "Logs/StageFive", "ApproveButton");
    }

    public static void Capture(string name, string directory, string anchor)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Canvas canvas = GameObject.Find(anchor).GetComponentInParent<Canvas>().rootCanvas;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        Camera camera = new GameObject("EvidenceCamera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.enabled = false;
        RenderTexture target = RenderTexture.GetTemporary(1920, 1080, 24);
        RenderTexture previous = RenderTexture.active;
        Texture2D pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        float scale = canvas.scaleFactor;
        bool scalerWasEnabled = scaler != null && scaler.enabled;
        try
        {
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            if (scaler != null) scaler.enabled = false;
            canvas.scaleFactor = 1;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            pixels.Apply();
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            canvas.scaleFactor = scale;
            if (scaler != null) scaler.enabled = scalerWasEnabled;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
            Object.Destroy(camera.gameObject);
            Canvas.ForceUpdateCanvases();
        }
    }
}
