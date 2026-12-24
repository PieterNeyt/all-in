# castle: changes in files that exist

## Assets/Scripts/Ring.cs
OLD
```
    static int Wrap(int place) =>
```
NEW
```
    // For the nights: see NightRing.
    public static int[] Deal(uint seed, int opened) => NightRing.Deal(seed, opened);

    static int Wrap(int place) =>
```

## Assets/Scripts/RoomLight.cs
OLD
```
    [Range(0f, 1f)] public float Power = 1f;
```
NEW
```
    [Range(0f, 1f)] public float Power = 1f;
    // Of the room, and one more, when rooms can stand in the same place (House); 0 lights everything.
    [NonSerialized] public int Number;
```
OLD
```
PowerOf = Shader.PropertyToID("_RoomPower");
```
NEW
```
PowerOf = Shader.PropertyToID("_RoomPower"), NumberOf = Shader.PropertyToID("_RoomNumber");
```
OLD
```
    static readonly float[] power = new float[Most];
```
NEW
```
    static readonly float[] power = new float[Most], number = new float[Most];
```
OLD
```
            power[count++] = own.Power;
```
NEW
```
            number[count] = own.Number;
            power[count++] = own.Power;
```
OLD
```
        Shader.SetGlobalFloatArray(PowerOf, power);
```
NEW
```
        Shader.SetGlobalFloatArray(PowerOf, power);
        Shader.SetGlobalFloatArray(NumberOf, number);
```

## Assets/Scripts/Mixer.cs
OLD
```
        for (int i = 0; i < gaps.Length; i++)
        {
            Fixed.Link link
```
NEW
```
        if (House.Now != null) gaps = House.Now.Gaps(rooms);
        else for (int i = 0; i < gaps.Length; i++)
        {
            Fixed.Link link
```
OLD
```
    public Room RoomAt(Vector3 place)
    {
```
NEW
```
    public Room RoomAt(Vector3 place)
    {
        if (House.Now != null) return House.Now.Rooms[House.Now.RoomAt(place)];
```

## Assets/Editor/CastleSetup.cs
OLD
```
    static void PrepareHall(Transform hall)
```
NEW
```
    public static void PrepareHall(Transform hall, string lightPath = LightPath)
```
OLD
```
        Bounce(hall, room);
    }
```
NEW
```
        Bounce(hall, room, lightPath);
    }
```
OLD
```
    static void Bounce(Transform hall, Room room)
```
NEW
```
    static void Bounce(Transform hall, Room room, string lightPath)
```
OLD
```
        AssetDatabase.DeleteAsset(LightPath);
        AssetDatabase.CreateAsset(grid, LightPath);
```
NEW
```
        AssetDatabase.DeleteAsset(lightPath);
        AssetDatabase.CreateAsset(grid, lightPath);
```
OLD
```
    static Room Load(string name)
```
NEW
```
    public static Room Load(string name)
```
OLD
```
    static Moving.RoomDoor NewDoor(Room room, int number, int port)
```
NEW
```
    public static Moving.RoomDoor NewDoor(Room room, int number, int port)
```
OLD
```
    static Transform Named(Component root, string name)
```
NEW
```
    public static Transform Named(Component root, string name)
```
