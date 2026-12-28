using System;
using UnityEngine;

// How a friend moves when others see him: real people who walked, ran, waited, crept and looked over their shoulder. A cycle is two steps, and starts when the left foot is lifted.
public static partial class Moves
{
    const int Channels = 19, Cycle = 16;
    const float PerSecond = 6f;

    class Move
    {
        public readonly float Step;
        readonly float[] all;
        readonly int count;

        public Move(float step, string text)
        {
            Step = step;
            byte[] bytes = Convert.FromBase64String(text);
            all = new float[bytes.Length / 2];
            count = all.Length / Channels;
            for (int i = 0; i < all.Length; i++) all[i] = (short)(bytes[i * 2] | bytes[i * 2 + 1] << 8) / (IsAngle(i % Channels) ? 180f : 8000f);
        }

        static bool IsAngle(int channel) => channel >= 3 && channel <= 5 || channel == 18;

        // Adds this much of the moment, smoothly between the four around it. It goes round.
        public void AddTo(float[] sum, float much, float at)
        {
            at = Mathf.Repeat(at, count);
            int i = (int)at;
            float t = at - i, t2 = t * t, t3 = t2 * t;
            float a = much * (2f * t2 - t3 - t) / 2f, b = much * (3f * t3 - 5f * t2 + 2f) / 2f, c = much * (4f * t2 - 3f * t3 + t) / 2f, d = much * (t3 - t2) / 2f;
            int before = (i + count - 1) % count * Channels, here = i % count * Channels, next = (i + 1) % count * Channels, after = (i + 2) % count * Channels;
            for (int k = 0; k < Channels; k++) sum[k] += a * all[before + k] + b * all[here + k] + c * all[next + k] + d * all[after + k];
        }
    }

    // Of the hips from the middle in legs, of the body in degrees, and of both hands and elbows from the shoulder in arms, as the body is turned.
    public class Pose
    {
        // Arms do not swing as fast as short legs step, and nothing jumps from one clip to the next.
        const float Soft = 0.055f;
        readonly float[] sum = new float[Channels], shown = new float[Channels], speed = new float[Channels];
        bool isShown;
        readonly Move[] own;
        // How many degrees straighter he waits than the actor did, while nothing is after him.
        readonly float start, upright;
        float time;

        public Pose(Speaker who, int seed) => (own, start, upright) = (who == Speaker.Driver ? Driver : who == Speaker.Nerd ? Nerd : who == Speaker.Tourist ? Tourist : Bro, seed * 1.7f, who switch { Speaker.Nerd => 6.5f, Speaker.Tourist => 3.5f, _ => 0f });

        public Vector3 Hips => new Vector3(shown[0], shown[1], shown[2]);
        public float Pitch => shown[3];
        public float Yaw => shown[4];
        public float Roll => shown[5];
        public Vector3 Hand(int i) => new Vector3(shown[6 + i * 6], shown[7 + i * 6], shown[8 + i * 6]);
        public Vector3 Elbow(int i) => new Vector3(shown[9 + i * 6], shown[10 + i * 6], shown[11 + i * 6]);
        // Only of those who look over their shoulder.
        public float Glance => shown[18];

        // How long his steps are against those of anybody. Too short would be a flutter.
        public float Step(float run, float afraid) => Mathf.Clamp(Mathf.Lerp(Mathf.Lerp(own[0].Step, own[1].Step, run), 0.95f, afraid), 0.86f, 1.12f);

        // Wave counts cycles. All others are from 0 to 1.
        public void Show(float delta, float wave, float waveSpeed, float moving, float run, float low, float afraid)
        {
            time += delta;
            Array.Clear(sum, 0, Channels);
            float step = (wave + waveSpeed * Soft) * Cycle, wait = (start + time) * PerSecond, stands = 1f - moving, high = 1f - low;
            Add(own[0], moving * high * (1f - afraid) * (1f - run), step);
            Add(own[1], moving * high * (1f - afraid) * run, step);
            Add(own[2], stands * high * (1f - afraid), wait);
            sum[3] -= upright * stands * high * (1f - afraid);
            Add(Low[0], moving * low, step);
            Add(Low[2], stands * low, wait);
            sum[18] = 0f;
            Add(Afraid[0], moving * high * afraid * (1f - run), step);
            Add(Afraid[1], moving * high * afraid * run, step);
            Add(Afraid[2], stands * high * afraid, wait);
            for (int k = 0; k < Channels; k++) shown[k] = isShown ? Mathf.SmoothDamp(shown[k], sum[k], ref speed[k], Soft, 10000f, delta) : sum[k];
            isShown = true;
        }

        void Add(Move move, float much, float at)
        {
            if (much > 0.001f) move.AddTo(sum, much, at);
        }
    }
}
