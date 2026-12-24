using System;
using System.Threading.Tasks;

// The numbers of the one small texture that gives all surfaces inside their detail: a block of 64 x 64 x 64 that repeats without a seam, with all its smaller sizes.
// Red: soft spots, 16 along a side. Green: stains, large with small ones in them. Blue: grain and little pits. Alpha: a net of cracks, 1 in the middle of one and less with every step away from it.
public static class GritCells
{
    public const int Size = 64;

    static float Own(int x, int y, int z, int what)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ what * 961748927);
            h = (h ^ h >> 16) * 0x45d9f3bu;
            h = (h ^ h >> 16) * 0x45d9f3bu;
            return ((h ^ h >> 16) & 0xffffff) / 16777216f;
        }
    }

    static int Wrap(int i, int count) => ((i % count) + count) % count;

    // X, y and z go from 0 to 1 over the block.
    static float Soft(float x, float y, float z, int count, int what)
    {
        (x, y, z) = (x * count, y * count, z * count);
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), k = (int)MathF.Floor(z);
        float Ease(float t) => t * t * (3f - 2f * t);
        float a = Ease(x - i), b = Ease(y - j), c = Ease(z - k), sum = 0f;
        for (int n = 0; n < 8; n++)
        {
            int u = n & 1, v = n >> 1 & 1, w = n >> 2;
            sum += Own(Wrap(i + u, count), Wrap(j + v, count), Wrap(k + w, count), what) * (u == 1 ? a : 1f - a) * (v == 1 ? b : 1f - b) * (w == 1 ? c : 1f - c);
        }
        return sum;
    }

    // Distance to the nearest of the points strewn over the cells, and how much further the next one is.
    static (float near, float gap) Strewn(float x, float y, float z, int count, int what)
    {
        (x, y, z) = (x * count, y * count, z * count);
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), k = (int)MathF.Floor(z);
        float near = 9f, next = 9f;
        for (int u = -1; u <= 1; u++)
            for (int v = -1; v <= 1; v++)
                for (int w = -1; w <= 1; w++)
                {
                    int a = Wrap(i + u, count), b = Wrap(j + v, count), c = Wrap(k + w, count);
                    float dx = i + u + Own(a, b, c, what) - x, dy = j + v + Own(a, b, c, what + 1) - y, dz = k + w + Own(a, b, c, what + 2) - z, far = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (far < near) (near, next) = (far, near);
                    else if (far < next) next = far;
                }
        return (near, next - near);
    }

    static float Between(float value, float low, float high)
    {
        float t = Math.Clamp((value - low) / (high - low), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    // Four bytes for every point, x first; the largest size first.
    public static byte[] Make()
    {
        int total = 0;
        for (int s = Size; s > 0; s /= 2) total += s * s * s * 4;
        var all = new byte[total];
        Parallel.For(0, Size, k =>
        {
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float x = (i + 0.5f) / Size, y = (j + 0.5f) / Size, z = (k + 0.5f) / Size;
                    float stains = Soft(x, y, z, 4, 11) * 0.46f + Soft(x, y, z, 8, 12) * 0.27f + Soft(x, y, z, 16, 13) * 0.17f + Soft(x, y, z, 32, 14) * 0.1f;
                    float pit = 1f - Between(Strewn(x, y, z, 14, 21).near, 0.1f, 0.42f);
                    // The net is bent a little, because nothing cracks straight.
                    float bend = 0.035f, wx = x + bend * (Soft(x, y, z, 12, 31) - 0.5f), wy = y + bend * (Soft(x, y, z, 12, 32) - 0.5f), wz = z + bend * (Soft(x, y, z, 12, 33) - 0.5f);
                    int at = ((k * Size + j) * Size + i) * 4;
                    void Put(int channel, float value) => all[at + channel] = (byte)Math.Clamp(value * 255f + 0.5f, 0f, 255f);
                    Put(0, Soft(x, y, z, 16, 10));
                    Put(1, 0.5f + (stains - 0.5f) * 1.7f);
                    Put(2, 0.35f + 0.65f * Soft(x, y, z, 32, 15) - 0.45f * pit);
                    Put(3, 1f - Strewn(wx, wy, wz, 6, 41).gap * 2.4f);
                }
        });
        int from = 0;
        for (int s = Size; s > 1; s /= 2)
        {
            int to = from + s * s * s * 4, half = s / 2;
            for (int k = 0; k < half; k++)
                for (int j = 0; j < half; j++)
                    for (int i = 0; i < half; i++)
                        for (int channel = 0; channel < 4; channel++)
                        {
                            int sum = 4;
                            for (int n = 0; n < 8; n++) sum += all[from + (((k * 2 + (n >> 2)) * s + j * 2 + (n >> 1 & 1)) * s + i * 2 + (n & 1)) * 4 + channel];
                            all[to + ((k * half + j) * half + i) * 4 + channel] = (byte)(sum / 8);
                        }
            from = to;
        }
        return all;
    }
}
