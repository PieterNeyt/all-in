using System.Threading.Tasks;
using UnityEngine;

public static class Pages
{
    public static async Task<string> Shoot()
    {
        foreach (Sheet s in Object.FindObjectsByType<Sheet>()) s.Back();
        Sheet bright = BrightnessPage.Open(() => { });
        await Task.Delay(700);
        ScreenCapture.CaptureScreenshot("Temp/Shots/how_00.png");
        await Task.Delay(300);
        bright.Back();
        HowPage how = HowPage.Open(() => { });
        var next = typeof(HowPage).GetMethod("Leaf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = 1; i <= HowPages.All.Length; i++)
        {
            await Task.Delay(450);
            ScreenCapture.CaptureScreenshot($"Temp/Shots/how_{i:00}.png");
            await Task.Delay(200);
            next.Invoke(how, new object[] { 1 });
        }
        return HowPages.All.Length + " pages";
    }
}
