public enum StashKind : byte { Open, Inside, Below, Behind }
public class Player { }
public interface IUsable { string Prompt { get; } void Use(Player player); }
