using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

// Whether you see that you are in a text box: empty, and with a name in it. bash AgentScripts/trial.sh Menu TryFields TryFields.Run '[]' 60. Pictures Temp/Shots/field_*.png
public static class TryFields
{
    static async Task Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) await Task.Yield();
    }

    public static async Task<string> Run()
    {
        string name = PlayerPrefs.GetString("Name", ""), said = "";
        Application.runInBackground = true;
        await Wait(2f);
        PlayerPrefs.SetString("Name", "Tourist");
        Menu menu = Object.FindAnyObjectByType<Menu>();
        typeof(Menu).GetMethod("Meet", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(menu, null);
        await Wait(1f);
        InputField[] fields = Object.FindObjectsByType<InputField>().OrderByDescending(f => f.transform.position.y).ToArray();
        fields[0].text = "";
        for (int i = 0; i < fields.Length; i++)
        {
            fields[i].Select();
            fields[i].ActivateInputField();
            await Wait(0.15f);
            Image bar = fields[i].transform.Find("Bar").GetComponent<Image>();
            int shown = 0, seen = 0;
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime, seen++)
            {
                if (bar.enabled) shown++;
                if (seen == 2) ScreenCapture.CaptureScreenshot($"Temp/Shots/field_{i}.png");
                await Task.Yield();
            }
            said += $"\nbox {i} \"{fields[i].text}\": in it {fields[i].isFocused}, own bar in {shown} of {seen} frames, edge {fields[i].GetComponent<Image>().color}, marked {fields[i].selectionAnchorPosition}-{fields[i].selectionFocusPosition}";
        }
        if (name == "") PlayerPrefs.DeleteKey("Name"); else PlayerPrefs.SetString("Name", name);
        return said;
    }
}
