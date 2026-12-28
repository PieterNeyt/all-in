// The letters of a name, see NameInk.cs. The room around every letter shows its edge, drops, flames, wisps and bubbles: found by looking up the same letter
// again a bit further, so they really begin at the ink. Nothing blinks: all runs slowly, and the glitch jumps twice a second at most.
Shader "Hidden/All In/Name ink"
{
    Properties
    {
        [PerRendererData] _MainTex ("Letters", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _NameCalm;

            // The order of NameLook.
            #define Gold 1
            #define Blood 2
            #define Ghost 3
            #define Fire 4
            #define Poison 5
            #define Glitch 6

            struct Corner
            {
                float4 position : POSITION;
                float4 colour : COLOR;
                float4 at : TEXCOORD0;
                float4 origin : TEXCOORD1;
                float4 up : TEXCOORD2;
                float4 name : TEXCOORD3;
            };

            struct Seen
            {
                float4 position : SV_POSITION;
                float4 colour : COLOR;
                // From the lower left of the letter.
                float2 at : TEXCOORD0;
                // Lower left of the letter in the picture, and one step to the right.
                nointerpolation float4 origin : TEXCOORD1;
                // One step up in the picture, and how large the letter is.
                nointerpolation float4 up : TEXCOORD2;
                // From the lower left of the whole name, and how high that is.
                float3 name : TEXCOORD3;
                // Style and layer, and whether it is the rainbow.
                nointerpolation float2 kind : TEXCOORD4;
            };

            float Clock() { return _Time.y * lerp(1.0, 0.4, _NameCalm); }

            Seen Vertex(Corner v)
            {
                Seen o;
                int kind = (int)round(v.name.z);
                float4 place = v.position;
                if ((kind % 32) / 2 == Ghost) place.y += 1.1 * sin(Clock() * 1.5 + v.name.x * 0.09);
                o.position = UnityObjectToClipPos(place);
                o.colour = v.colour;
                o.at = v.at.xy;
                o.origin = v.origin;
                o.up = v.up;
                o.name = float3(v.name.xy, v.name.w);
                o.kind = float2(kind % 32, kind / 32);
                return o;
            }

            float3 Tint(float red, float green, float blue) { return pow(float3(red, green, blue), 2.2); }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            float Letter(Seen i, float2 at)
            {
                // Beyond it is another letter of the picture.
                if (any(at < 0.0) || any(at > i.up.zw)) return 0.0;
                return tex2Dlod(_MainTex, float4(i.origin.xy + at.x * i.origin.zw + at.y * i.up.xy, 0, 0)).a;
            }

            float Around(Seen i, float2 at, float far)
            {
                float most = 0.0;
                for (int k = 0; k < 8; k++)
                {
                    float2 way;
                    sincos(k * 0.785398, way.y, way.x);
                    most = max(most, Letter(i, at + way * far));
                }
                return most;
            }

            float Halo(Seen i, float2 at)
            {
                float all = 0.0;
                for (int k = 0; k < 16; k++)
                {
                    float2 way;
                    sincos(k * 2.39996, way.y, way.x);
                    all += Letter(i, at + way * (1.5 + k * 0.28)) * (1.0 - k * 0.045);
                }
                return saturate(all / 7.0);
            }

            void Over(inout float4 below, float3 colour, float alpha) { below = float4(colour * alpha, alpha) + below * (1.0 - alpha); }

            // What rises (1) or hangs (-1) from the letter, thinner with the distance.
            float Tongue(Seen i, float2 at, float side, float reach, float swing, float speed)
            {
                float most = 0.0, t = Clock() * speed;
                float high = reach * (0.35 + 0.65 * Noise(float2(i.name.x * 0.32, t * 0.8)));
                float sway = (Noise(float2(i.name.x * 0.12 + 7.0, i.name.y * 0.16 - side * t)) - 0.5) * swing;
                for (int k = 1; k <= 9; k++)
                {
                    float far = k * reach / 9.0;
                    most = max(most, Letter(i, at + float2(sway * far, -side * far)) * saturate(1.0 - far / high));
                }
                return most;
            }

            float Drops(Seen i, float2 at)
            {
                const float apart = 4.4;
                float cell = floor(i.name.x / apart), luck = Hash(float2(cell, 3.0)), soft = fwidth(i.name.x);
                float aside = i.name.x - (cell + 0.3 + 0.4 * Hash(float2(cell, 9.0))) * apart;
                float turn = frac(Clock() / (5.0 + 4.0 * luck) + luck * 7.0);
                // It grows, hangs, and thins out before the next one.
                float reach = (3.0 + 7.0 * Hash(float2(cell, 5.0))) * smoothstep(0.0, 0.7, turn), body = 1.15 * (1.0 - smoothstep(0.85, 1.0, turn));
                float seen = 0.0;
                for (int k = 12; k >= 0; k--)
                {
                    float down = k * 0.85;
                    float2 from = float2(at.x - aside, at.y + down);
                    if (luck < 0.3 || from.y > i.up.w * 0.3 || Letter(i, from) < 0.45) continue;
                    float stem = body * lerp(1.0, 0.6, saturate(down / max(reach, 0.1)));
                    float edge = min(max(abs(aside) - stem, down - reach), length(float2(aside, down - reach)) - body * 1.35 * step(1.5, reach));
                    seen = 1.0 - smoothstep(-0.5 * soft, 0.7 * soft, edge);
                }
                return seen;
            }

            // x: the ring, y: inside it.
            float2 Bubbles(Seen i)
            {
                const float apart = 6.5;
                float cell = floor(i.name.x / apart), luck = Hash(float2(cell, 2.0)), turn = frac(Clock() / (3.0 + 2.5 * luck) + luck * 5.0);
                float2 middle = float2((cell + 0.5) * apart + sin(turn * 9.0 + luck * 6.0) * 0.9, lerp(i.name.z * 0.35, i.name.z + 9.0, turn));
                float size = lerp(0.8, 1.0 + 1.3 * Hash(float2(cell, 8.0)), turn), off = length(i.name.xy - middle), soft = fwidth(i.name.x);
                float shown = smoothstep(0.0, 0.15, turn) * (1.0 - smoothstep(0.85, 1.0, turn));
                return shown * float2(1.0 - smoothstep(0.35, 0.35 + soft, abs(off - size)), 1.0 - smoothstep(size - soft, size, off));
            }

            float3 Metal(float high)
            {
                float3 colour = lerp(Tint(0.66, 0.38, 0.08), Tint(1.0, 0.83, 0.34), smoothstep(0.0, 0.36, high));
                colour = lerp(colour, Tint(0.80, 0.50, 0.12), smoothstep(0.38, 0.47, high));
                colour = lerp(colour, Tint(1.0, 0.95, 0.68), smoothstep(0.48, 0.6, high));
                return lerp(colour, Tint(0.97, 0.75, 0.26), smoothstep(0.7, 1.0, high));
            }

            float4 Behind(Seen i, float2 at, int style, float3 colour)
            {
                float4 all = 0.0;
                if (style == Gold) Over(all, colour, 0.65 * Halo(i, at));
                if (style == Poison) Over(all, Tint(0.36, 0.92, 0.16), (0.55 + 0.2 * Noise(float2(i.name.x * 0.1, Clock() * 0.5))) * Halo(i, at));
                if (style == Ghost) Over(all, lerp(colour, Tint(0.72, 0.88, 1.0), 0.5), 0.5 * Tongue(i, at, -1.0, 13.0, 0.7, 0.45) + 0.22 * Halo(i, at));
                if (style == Fire)
                {
                    float heat = Tongue(i, at, 1.0, 14.0, 0.75, 1.5);
                    float3 flame = lerp(Tint(0.72, 0.10, 0.02), Tint(1.0, 0.45, 0.05), smoothstep(0.05, 0.4, heat));
                    Over(all, lerp(flame, Tint(1.0, 0.86, 0.32), smoothstep(0.4, 0.85, heat)), smoothstep(0.0, 0.3, heat));
                }
                Over(all, Tint(0.05, 0.02, 0.03), (style == Ghost ? 0.6 : 0.88) * Around(i, at, 1.25));
                if (style == Glitch)
                {
                    Over(all, Tint(0.0, 0.92, 1.0), 0.85 * Letter(i, at + float2(1.5, 0.0)));
                    Over(all, Tint(1.0, 0.12, 0.5), 0.85 * Letter(i, at - float2(1.5, 0.0)));
                }
                return all;
            }

            float4 Front(Seen i, float2 at, int style, float3 colour)
            {
                float4 all = 0.0;
                float ink = Letter(i, at), high = i.name.y / i.name.z;
                if (style == Gold)
                {
                    float gleam = abs(frac((i.name.x + i.name.y * 0.6 - Clock() * 42.0) / 190.0) - 0.5) * 190.0;
                    colour = lerp(Metal(high), 1.0, 0.85 * (1.0 - smoothstep(1.0, 7.0, gleam)));
                }
                if (style == Ghost)
                {
                    colour = lerp(colour, Tint(0.80, 0.93, 1.0), 0.25);
                    ink *= 0.8 + 0.2 * sin(Clock() * 1.1 - i.name.x * 0.06);
                }
                if (style == Fire) colour = lerp(colour, Tint(1.0, 0.62, 0.10), 0.8 * (1.0 - smoothstep(0.0, 0.55, high + 0.25 * (Noise(float2(i.name.x * 0.2, Clock())) - 0.5))));
                if (style == Poison) colour = lerp(colour, Tint(0.45, 1.0, 0.20), 0.75 * smoothstep(0.35, 0.7, Noise(float2(i.name.x * 0.13 - Clock() * 0.35, i.name.y * 0.14 - Clock() * 0.3))));
                if (style == Blood) colour = lerp(colour, Tint(0.86, 0.04, 0.05), 1.0 - smoothstep(-0.04, 0.04, at.y / i.up.w - 0.18 - 0.36 * Noise(float2(i.name.x * 0.28, 4.0))));
                Over(all, colour, ink);
                if (style == Blood) Over(all, Tint(0.80, 0.03, 0.04), Drops(i, at));
                if (style == Poison)
                {
                    float2 bubble = Bubbles(i);
                    Over(all, Tint(0.30, 0.80, 0.14), 0.35 * bubble.y);
                    Over(all, Tint(0.74, 1.0, 0.42), bubble.x);
                }
                return all;
            }

            float4 Fragment(Seen i) : SV_Target
            {
                int kind = (int)round(i.kind.x), style = kind / 2;
                float3 colour = i.colour.rgb;
                if (i.kind.y > 0.5)
                {
                    float3 wheel = saturate(abs(frac(i.name.x / 136.0 - Clock() * 0.35 + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0);
                    colour = pow(lerp(1.0, wheel, 0.65), 2.2);
                }
                float2 at = i.at;
                if (style == Glitch)
                {
                    float jump = floor(Clock() * 2.0), band = floor(i.name.y / 3.4);
                    if (Hash(float2(band, jump)) > 0.72) at.x += (Hash(float2(band + 40.0, jump)) - 0.5) * lerp(7.0, 3.5, _NameCalm);
                }
                return (kind % 2 == 0 ? Behind(i, at, style, colour) : Front(i, at, style, colour)) * i.colour.a;
            }
            ENDCG
        }
    }
}
