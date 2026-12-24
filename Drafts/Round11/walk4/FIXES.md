# walk4: on stairs his foot no longer scrapes over the steps

Assets/Scripts/Night/DemonGait.cs
OLD
```
Mathf.Lerp(Before, 0.5f, four)
```
NEW
```
Mathf.Lerp(Before, 0.5f, Mathf.Max(four, steep))
```
OLD
```
Mathf.Abs(paw.High - paw.From.y) * 0.45f);
```
NEW
```
Mathf.Abs(paw.High - paw.From.y) * 0.45f + (isFoot ? 0.1f * steep * (1f - four) : 0f));
```
