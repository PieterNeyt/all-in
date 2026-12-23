# Talk, parked: the way back, night, cellar and below. Only after FIXES.md

Made by `node Check/make.mjs`.

## Assets/Scripts/HuntScreen.cs
OLD
```
since < line.Length + 0.9f;
```
NEW
```
since < line.Shown;
```

## Assets/Resources/Parts/below.json
OLD
```
"Not breakfast. Not yet."]
```
NEW
```
"Not breakfast. Not yet.","The one with the arms asked about protein. I said yes.","The small one smiled all the way down.","Gravy is only patience."]
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.sleepy.1","speaker":"Tourist","scene":"corridor","trigger":"dinner.sleepy","text":"I am so sleepy. What a full day.","variants":[]},
```
NEW
```
    {"id":"dinner.sleepy.1","speaker":"Tourist","scene":"corridor","trigger":"dinner.sleepy","text":"I am so sleepy. What a full day.","variants":[]},
    {"id":"dinner.sleepy.2","speaker":"Bro","scene":"corridor","trigger":"","text":"Stay awake, Pip. Talk to me. Talk about taxes.","variants":[]},
    {"id":"dinner.sleepy.3","speaker":"Tourist","scene":"corridor","trigger":"","text":"Taxes are so... cosy.","variants":[]},
```

## Assets/Resources/Parts/cellar.json
OLD
```
    {"id":"cellar.apart.1","speaker":"Host","scene":"cellar","trigger":"","text":"Oh. You have come apart.","variants":[]},
```
NEW
```
    {"id":"cellar.apart.1","speaker":"Host","scene":"cellar","trigger":"","text":"Oh. You have come apart.","variants":[]},
    {"id":"cellar.apart.2","speaker":"Host","scene":"cellar","trigger":"","text":"Keep the pieces. Somebody always does.","variants":[]},
```
