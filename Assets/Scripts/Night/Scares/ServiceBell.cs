using System;
using UnityEngine;

[Serializable]
public class ServiceState { public int Rings; }

[Serializable]
public struct ServiceAsk { public bool Rings; }

// The bell on the sill of the kitchen hatch. Somebody behind it serves: a hand brings a plate, or takes it back, and then the shutter comes down.
[DefaultExecutionOrder(27)]
public class ServiceBell : Post<ServiceState, ServiceAsk>, IHandled
{
    // Seconds since the bell.
    const float Comes = 1.3f, There = 2.1f, Leaves = 2.9f, Gone = 3.3f, Slams = 3.6f, Shut = 3.72f, Opens = 6.5f, Over = 8.5f;

    public int Number;
    // The hand goes from In, behind the wall, to Out. The plate stands on the sill at its own place.
    public Transform Bell, Hand, In, Out, Dish, Shutter;
    // How far the shutter comes down.
    public float Drop;

    float since = Over, untilNext;
    int rings = -1;
    Vector3 dishAt, shutterAt;

    protected override string Line => "service bell";
    // Every other time it is taken away again.
    bool Brings => State.Rings % 2 == 1;

    void Awake()
    {
        (dishAt, shutterAt) = (Dish.localPosition, Shutter.localPosition);
        Hand.gameObject.SetActive(false);
        Dish.gameObject.SetActive(false);
    }

    public string PromptOf(int handle) => since < Over ? "" : "Ring for service";
    public bool IsHeldAt(int handle) => false;
    public void LetGo(int handle) { }
    public void Use(int handle) => Ask(new ServiceAsk { Rings = true });

    protected override void Judge(ServiceAsk ask, int body)
    {
        if (untilNext > 0f) return;
        untilNext = Over;
        State.Rings++;
        Changed();
    }

    protected override void Heard(ServiceState before)
    {
        if (before == null) rings = State.Rings;
    }

    protected override void Update()
    {
        untilNext -= Time.deltaTime;
        base.Update();
        if (rings < 0) rings = State.Rings;
        if (State.Rings != rings) (rings, since) = (State.Rings, 0f);
        float was = since;
        since = Mathf.Min(Over, since + Time.deltaTime);
        Show();
        if (!House.Now.IsPlaced(Number) || since == was) return;
        bool Passes(float at) => was <= at && since > at;
        if (Passes(0f)) Mixer.Here.Play("Little bell", Bell.position, 1f);
        if (Passes(Comes)) Mixer.Here.Play("Cloth slides", Out.position, 0.7f);
        if (Passes(There)) Mixer.Here.Play("Chore plate set down", Out.position, 0.9f);
        if (Passes(Slams)) Mixer.Here.Play("Lid falls shut", Shutter.position, 1f);
        if (Passes(Opens)) Mixer.Here.Play("Creak", Shutter.position, 0.6f);
    }

    void Show()
    {
        float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Comes, There, since)) - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Leaves, Gone, since));
        bool isOut = since > Comes && since < Gone, isCarried = Brings ? since < There : since > Leaves;
        Set(Hand, isOut);
        Hand.localPosition = Vector3.Lerp(In.localPosition, Out.localPosition, reach);
        Set(Dish, !isCarried || isOut);
        Dish.localPosition = isCarried ? dishAt + Hand.localPosition - Out.localPosition : dishAt;
        float down = since < Opens ? Mathf.InverseLerp(Slams, Shut, since) : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Opens, Over, since));
        Shutter.localPosition = shutterAt + Vector3.down * (Drop * down * down);
    }

    static void Set(Transform thing, bool isThere)
    {
        if (thing.gameObject.activeSelf != isThere) thing.gameObject.SetActive(isThere);
    }
}
