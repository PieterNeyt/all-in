// As in DuctShape.cs, that needs the turns of Unity itself.
public enum DuctKind : byte { Grate, Painting, Hearth, Hatch, Cupboard, Bookcase }

public static class DuctShape
{
    public static bool Of(DuctKind kind) => kind is DuctKind.Cupboard or DuctKind.Painting or DuctKind.Bookcase;
}
