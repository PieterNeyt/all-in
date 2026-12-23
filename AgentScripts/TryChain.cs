using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TryChain
{
    // The scene was built before the partner knew the chain.
    public static string Wire()
    {
        var partner = Object.FindAnyObjectByType<Partner>();
        partner.Chain = Object.FindAnyObjectByType<Chain>();
        EditorUtility.SetDirty(partner);
        return "saved " + EditorSceneManager.SaveScene(partner.gameObject.scene);
    }

    static async Task For(float seconds) { float end = Time.time + seconds; while (Time.time < end) await Task.Yield(); }

    public static async Task<string> Run()
    {
        var partner = Object.FindAnyObjectByType<Partner>();
        var chain = Object.FindAnyObjectByType<Chain>();
        Player a = partner.Bodies[0], b = partner.Bodies[1];
        a.Place(new Vector3(0f, 0.05f, 3f), 0f, 0f);
        b.Place(new Vector3(-1.4f, 0.05f, 3f), 0f, 0f);
        await For(0.5f);
        string report = $"{a.Who} eye {a.Eye.position.y:0.00}, {b.Who} eye {b.Eye.position.y:0.00}\n";
        chain.Attach();
        a.HasControl = false;
        float most = 0f;
        for (float end = Time.time + 4f; Time.time < end;) { a.Move(new Vector2(0f, 1f), false, false, Time.deltaTime); most = Mathf.Max(most, Vector3.Distance(a.transform.position, b.transform.position)); await Task.Yield(); }
        report += $"walk 4 s: a {a.transform.position}, b {b.transform.position}, furthest apart {most:0.00}\n";
        for (float end = Time.time + 1.5f; Time.time < end;) { a.Move(Vector2.zero, false, false, Time.deltaTime); await Task.Yield(); }
        int back = 0;
        chain.Tugged += who => { if (who == b) back++; };
        for (int i = 0; i < 3; i++)
        {
            Vector3 was = b.transform.position;
            chain.Tug(a);
            for (float end = Time.time + 0.9f; Time.time < end;) { a.Move(Vector2.zero, false, false, Time.deltaTime); await Task.Yield(); }
            report += $"tug {i + 1}: b moved {Vector3.Distance(was, b.transform.position):0.00}, apart {Vector3.Distance(a.transform.position, b.transform.position):0.00}\n";
        }
        for (float end = Time.time + 1.2f; Time.time < end;) { a.Move(Vector2.zero, false, false, Time.deltaTime); await Task.Yield(); }
        report += $"pulled back {back} times\n";
        a.HasControl = true;
        partner.Change();
        await For(0.6f);
        report += $"after Tab: in {partner.Bodies[partner.Me].Who}, camera {partner.View.transform.position} at eye {partner.Bodies[partner.Me].Eye.position}";
        partner.Bodies[partner.Me].Look(new Vector2(Quaternion.LookRotation(a.transform.position - b.transform.position).eulerAngles.y - b.transform.eulerAngles.y, -22f - b.State.Up));
        await For(0.3f);
        return report;
    }
}
