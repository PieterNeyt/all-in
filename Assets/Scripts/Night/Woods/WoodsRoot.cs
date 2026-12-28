using UnityEngine;

// Where the hands hold one of the roots of the man in the tree, or the heart in his chest when Number is below 0. How they look is up to the trunk.
public class WoodsRoot : MonoBehaviour, IUsable
{
    public int Number;

    bool IsHeart => Number < 0;
    public bool IsHeld => !IsHeart;
    public string Prompt => IsHeart ? Woods.Now.HeartPrompt : Woods.Now.RootPrompt(Number);

    public void Use(Player player)
    {
        if (IsHeart) Woods.Now.TakeHeart();
        else Woods.Now.Pull(Number);
    }

    public void LetGo(Player player) => Woods.Now.LetGo();
}
