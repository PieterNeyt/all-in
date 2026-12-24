using System;
using UnityEngine;
public class Player { }
public interface IUsable { string Prompt { get; } bool IsHeld => false; void Use(Player player); void LetGo(Player player) { } string More => ""; void UseMore(Player player) { } }
public class Bags { public static Bags Now; public void Turn(Stash stash) { } }
public static class Time { public static float deltaTime; }
public static class LooseChairs { public const float Edge = 0.21f; }
public static partial class Tool
{
    static partial void Extra() => Hideouts.All();
    static partial void Dress() => RoomPlaces.Add(Root, Plan);
}
