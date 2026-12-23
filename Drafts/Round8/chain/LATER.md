# Parked: night and cellar. The new length compiles and runs there without these blocks

5. The hunt ties them again after the hook: who takes somebody down may stand 1.9 m away. It is wound in, not pulled.
Assets/Scripts/HuntGame.cs
OLD
```
players[1].transform.position) < Chain.Length) chain.Attach();
```
NEW
```
players[1].transform.position) < Chain.Length * 1.5f) chain.Attach();
```

7. In the cell they woke up 1.7 m apart, with a tight chain. Now 1.2.
Assets/Editor/Models/Cellar.cs
OLD
```
new RoomPlan.Spot("Wake big one", V(-8.3f, 0f, -4.3f), 90f),
```
NEW
```
new RoomPlan.Spot("Wake big one", V(-7.8f, 0f, -4.3f), 90f),
```

Afterwards: `return RoomMaker.Make("Cellar", false);` and `CellarSetup.Build();`.
Below and Escape tie nobody. The cellar steps on the chain measure 0.0 to 0.8 m and need nothing.
