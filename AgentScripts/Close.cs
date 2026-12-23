using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// One face from close by, at several moments: "at at at", four in a row.
public static class Close
{
    public static string Take(string name, int who, string moments)
    {
        var opening = Object.FindAnyObjectByType<Opening>();
        string[] all = moments.Split(' ');
        const int size = 480;
        var sheet = new Texture2D(size * 4, size * ((all.Length + 3) / 4), TextureFormat.RGB24, false);
        var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        for (int i = 0; i < all.Length; i++)
        {
            float at = float.Parse(all[i], CultureInfo.InvariantCulture);
            opening.Show(at);
            Transform head = opening.Heads[who];
            Vector3 face = head.TransformPoint(0f, 0.15f, 0f);
            opening.Eye.fieldOfView = 26f;
            opening.Eye.transform.SetPositionAndRotation(face + head.TransformDirection(0.25f, 0f, 1f) * 0.95f, Quaternion.LookRotation(-head.TransformDirection(0.25f, 0f, 1f), Vector3.up));
            opening.Eye.targetTexture = target;
            opening.Eye.Render();
            RenderTexture.active = target;
            sheet.ReadPixels(new Rect(0, 0, size, size), i % 4 * size, sheet.height - (i / 4 + 1) * size);
            RenderTexture.active = null;
        }
        opening.Eye.targetTexture = null;
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
        return name;
    }
}
