# light1: he is seen while he worms himself through the planks

Assets/Scripts/Night/NightStare.cs
OLD
```
    float since;
    bool isOn, hasLeft;
```
NEW
```
    float since;
    bool isOn, hasLeft;
    Light lamp;
```
OLD
```
    void Start() => Night.Now.Turned += Turn;
```
NEW
```
    void Start()
    {
        Night.Now.Turned += Turn;
        lamp = new GameObject("Planks light").AddComponent<Light>();
        lamp.transform.SetParent(transform);
        (lamp.type, lamp.range, lamp.color, lamp.enabled) = (LightType.Point, 5f, new Color(1f, 0.72f, 0.45f), false);
    }
```
OLD
```
            Deepen(false);
            Crew.Now.View.fieldOfView = Settings.View.Value;
```
NEW
```
            Deepen(false);
            lamp.enabled = false;
            Crew.Now.View.fieldOfView = Settings.View.Value;
```
OLD
```
        since += Time.deltaTime;
        MoveHim();
```
NEW
```
        since += Time.deltaTime;
        MoveHim();
        lamp.enabled = since > StareRules.Leaves;
        lamp.intensity = 11f * Mathf.SmoothStep(0f, 1f, since - StareRules.Leaves);
        lamp.transform.position = Planks.position - Planks.forward * 1.9f + Vector3.up * 2.3f;
```
