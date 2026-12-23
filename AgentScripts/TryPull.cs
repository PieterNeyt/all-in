using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// What the chain does: who drags whom, bracing, and running into the end.
public static class TryPull
{
    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        var partner = Object.FindAnyObjectByType<Partner>();
        partner.enabled = false;
        Player a = partner.Bodies[0], b = partner.Bodies[1];
        a.HasControl = b.HasControl = false;
        partner.Chain.Attach();
        async Task Try(string name, Player puller, Player pulled, bool sprint, bool low, Vector2 other)
        {
            puller.Place(new Vector3(-6f, 0f, 3f), 90f, 0f);
            pulled.Place(new Vector3(-6.6f, 0f, 3f), 270f, 0f);
            Vector3 from = pulled.transform.position;
            float most = 0f, back = 0f, fastest = 0f;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                puller.Move(Vector2.up, sprint, false, Time.deltaTime);
                pulled.Move(other, sprint, low, Time.deltaTime);
                most = Mathf.Max(most, Vector3.Distance(puller.transform.position, pulled.transform.position));
                back = Mathf.Min(back, puller.Speed.x);
                fastest = Mathf.Max(fastest, pulled.Speed.x);
                await Task.Yield();
            }
            log.AppendLine($"{name,-34} dragged {pulled.transform.position.x - from.x,5:0.00} m, furthest apart {most:0.00} m, thrown back {-back:0.0} m/s, the other flew at {fastest:0.0} m/s, now {puller.Speed.x:0.0} m/s");
        }
        Player big = a.Who == Speaker.Driver ? a : b, thin = big == a ? b : a;
        await Try("Big walks, nerd stands", big, thin, false, false, Vector2.zero);
        await Try("Big runs, nerd stands", big, thin, true, false, Vector2.zero);
        await Try("Nerd walks, big stands", thin, big, false, false, Vector2.zero);
        await Try("Nerd runs, big braced", thin, big, true, true, Vector2.zero);
        await Try("Big runs, nerd braced", big, thin, true, true, Vector2.zero);
        await Try("Both run apart", big, thin, true, false, Vector2.up);
        partner.Chain.Release();
        partner.Chain.Clear();
        return log.ToString();
    }
}
