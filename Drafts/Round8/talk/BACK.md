# Talk: takes the parked parts of LATER.md out again

Made by `node Check/make.mjs`.

## Assets/Scripts/HuntScreen.cs
OLD
```
since < line.Shown;
```
NEW
```
since < line.Length + 0.9f;
```

## Assets/Resources/Parts/below.json
OLD
```
"Not breakfast. Not yet.","The one with the arms asked about protein. I said yes.","The small one smiled all the way down.","Gravy is only patience."]
```
NEW
```
"Not breakfast. Not yet."]
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.sleepy.1","speaker":"Tourist","scene":"corridor","trigger":"dinner.sleepy","text":"I am so sleepy. What a full day.","variants":[]},
    {"id":"dinner.sleepy.2","speaker":"Bro","scene":"corridor","trigger":"","text":"Stay awake, Pip. Talk to me. Talk about taxes.","variants":[]},
    {"id":"dinner.sleepy.3","speaker":"Tourist","scene":"corridor","trigger":"","text":"Taxes are so... cosy.","variants":[]},
```
NEW
```
    {"id":"dinner.sleepy.1","speaker":"Tourist","scene":"corridor","trigger":"dinner.sleepy","text":"I am so sleepy. What a full day.","variants":[]},
```

## Assets/Resources/Parts/cellar.json
OLD
```
    {"id":"cellar.apart.1","speaker":"Host","scene":"cellar","trigger":"","text":"Oh. You have come apart.","variants":[]},
    {"id":"cellar.apart.2","speaker":"Host","scene":"cellar","trigger":"","text":"Keep the pieces. Somebody always does.","variants":[]},
```
NEW
```
    {"id":"cellar.apart.1","speaker":"Host","scene":"cellar","trigger":"","text":"Oh. You have come apart.","variants":[]},
```
