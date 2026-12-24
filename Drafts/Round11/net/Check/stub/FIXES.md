Only to compile net with night while castle is not there yet.

## Assets/Scripts/Ring.cs

OLD
```
    public static int Previous(int room) => Beside(room, -1);
```
NEW
```
    public static int[] Deal(uint seed, int opened) => throw new NotImplementedException();
    public static int Previous(int room) => Beside(room, -1);
```
