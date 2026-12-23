using UnityEngine;

// What a thing in a room says back when it is touched: for a moment its prompt is the answer.
public class Remark
{
    const float Lasts = 4f;

    int handle = -1;
    float until;
    string words;

    public void Say(int handle, string words) => (this.handle, this.words, until) = (handle, words, Time.time + Lasts);

    public string Or(int handle, string prompt) => handle == this.handle && Time.time < until ? Prompts.No(words) : prompt;
}
