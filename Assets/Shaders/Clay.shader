// One material for every model: flat colour and gloss come with the vertices.
Shader "All In/Clay"
{
    Properties
    {
        [NoScaleOffset] _Grit("Grit", 3D) = "" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Air.hlsl"
        #include "Doorway.hlsl"
        // TEXCOORD1 belongs to the baker of bounced light.
        #define SECOND TEXCOORD2
        #include "TripWorld.hlsl"
        #include "WoodsFold.hlsl"
        #include "Screw.hlsl"
        #include "Cliff.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _INDOORS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #if defined(_INDOORS) && defined(_SHADOWS_SOFT_HIGH)
            #undef _SHADOWS_SOFT_HIGH
            #define _SHADOWS_SOFT_MEDIUM 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float4 surface : TEXCOORD0; // gloss, metal, glow, pattern scale
                float4 second : SECOND;     // second colour, pattern
                float3 own : TEXCOORD3;     // patterns of Giant.hlsl: where it was before it bent
                float3 ownNormal : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 rest : TEXCOORD2;
                float4 surface : TEXCOORD3;
                float4 second : TEXCOORD4;
                float3 restNormal : TEXCOORD5;
                float4 folded : TEXCOORD6;
                float4 color : COLOR;
                DoorwayCut cut;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // What a pattern may change. Height is in metres.
            struct Look
            {
                float3 albedo;
                float gloss, metal, height;
            };

            // Bounced light of rooms that move, each with its own grid in one texture. Set by RoomLight.
            #define ROOMS 8
            TEXTURE3D(_RoomLight);
            float4 _RoomShape;         // size of the texture
            float4x4 _RoomInto[ROOMS]; // from the world to cells, counted from the middle of the room
            float4 _RoomHalf[ROOMS];   // half the room in cells, metres in a cell
            float4 _RoomPage[ROOMS];   // cells of its grid, first slice
            float _RoomPower[ROOMS], _RoomNumber[ROOMS];
            float4 _RoomLeast[ROOMS];  // light from everywhere
            int _RoomCount;

            float _Dust;   // 0 = clean
            float _Dimmed; // 1 = no light from the bake and the reflections

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(output.positionWS)));
                output.cut = CutByDoorway(output.positionWS);
                output.normalWS = TripTurn(TransformObjectToWorldNormal(input.normal));
                output.folded = tripFolded;
                output.normalWS = TripSwallowed(TransformObjectToWorld(input.position.xyz), output.normalWS);
                output.rest = input.second.w > 13.5 ? input.own : input.position.xyz;
                output.restNormal = input.second.w > 13.5 ? input.ownNormal : input.normal;
                output.surface = input.surface;
                output.second = input.second;
                output.color = input.color;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            // 1 while a detail is wide enough on the screen, 0 before it would shimmer. Pixel: how many details fit in one.
            float Near(float pixel) { return saturate(2.0 - 4.0 * pixel); }

            float Flowers(float3 q, float pixel)
            {
                float2 cell = float2(q.x + q.z * 0.6, q.y);
                cell.x += 0.5 * fmod(abs(floor(cell.y)), 2.0);
                float2 f = frac(cell) - 0.5;
                float angle = atan2(f.y, f.x) + Hash(float3(floor(cell), 3.0)) * 6.0;
                return smoothstep(0.0, max(pixel, 1e-4) * 1.5, 0.27 + 0.11 * cos(angle * 5.0) - length(f));
            }

            // Where a course begins and where a stone in it begins, counted in stones. Hall.Masonry does the same sums.
            float Course(float row) { return row + 0.28 * (Hash(float3(row, 3.0, 1.0)) - 0.5); }
            float Start(float column, float row) { return column + 0.34 * (Hash(float3(column, row, 9.0)) - 0.5); }

            #if defined(_INDOORS)
            #include "Indoors.hlsl"
            #else
            // Masonry and roof tiles: every stone has its own tint and a real edge in the light.
            void Wall(inout Look look, float3 p, float3 dx, float3 dy, float3 normal, float3 mortar, float scale, bool isTiles)
            {
                float turn = round(atan2(normal.x, normal.z) * 1.2732395) * 0.7853982;
                float3 across = abs(normal.y) > 0.85 ? float3(1, 0, 0) : float3(cos(turn), 0, -sin(turn)), up = abs(normal.y) > 0.85 ? float3(0, 0, 1) : float3(0, 1, 0);
                float2 size = scale * (isTiles ? float2(1.3, 1.0) : float2(1.0, 2.0));
                float2 q = float2(dot(p, across), dot(p, up)) * size;
                float2 step = (abs(float2(dot(dx, across), dot(dx, up))) + abs(float2(dot(dy, across), dot(dy, up)))) * size;
                float near = saturate(1.6 - 2.5 * max(step.x, step.y));
                // Dry pieces of a wall were kept, wet ones were not.
                float rain = Noise(p * float3(0.5, 0.16, 0.5)), row = floor(q.y), own, relief, inside;
                if (isTiles)
                {
                    q.x += 0.5 * fmod(abs(row), 2.0);
                    float2 f = frac(q);
                    own = Hash(float3(floor(q.x), row, 5.0));
                    float hang = f.y - 0.3 * pow(abs(f.x * 2.0 - 1.0), 2.0);
                    relief = smoothstep(0.0, 0.1, hang) * (1.0 - 0.6 * f.y) * smoothstep(0.0, 0.08, min(f.x, 1.0 - f.x));
                    inside = saturate(relief * 1.6);
                }
                else
                {
                    row += q.y < Course(row) ? -1.0 : q.y >= Course(row + 1.0) ? 1.0 : 0.0;
                    q.x += 0.5 * fmod(abs(row), 2.0) + 0.3 * Hash(float3(row, 2.0, 7.0));
                    float column = floor(q.x);
                    column += q.x < Start(column, row) ? -1.0 : q.x >= Start(column + 1.0, row) ? 1.0 : 0.0;
                    float2 low = float2(Start(column, row), Course(row)), high = float2(Start(column + 1.0, row), Course(row + 1.0));
                    float2 f = (q - low) / (high - low), a = (q - low) * float2(1.0, 0.5), b = (high - q) * float2(1.0, 0.5);
                    own = Hash(float3(column, row, 5.0));
                    float rough = near > 0.0 ? Noise(p * 11.0) : 0.5, old = 1.0 - smoothstep(0.36, 0.64, rain);
                    // Corners that were knocked off, the same ones as in Hall.Masonry.
                    float4 bitten = float4(a.x + a.y, b.x + a.y, a.x + b.y, b.x + b.y) - 0.015 - 0.1 * pow(frac(own * float4(11.3, 17.9, 23.1, 41.7)), 4.0);
                    float edge = min(min(min(a.x, b.x), min(a.y, b.y)), 0.7 * min(min(bitten.x, bitten.y), min(bitten.z, bitten.w)));
                    // One in many has cracked from bottom to top.
                    if (frac(own * 91.7) < 0.03 + 0.07 * old) edge = min(edge, 0.006 + 0.8 * abs(f.x - 0.35 - 0.3 * frac(own * 13.1) + (f.y - 0.5) * 0.35 - (rough - 0.5) * 0.07));
                    // Here and there a hole was closed with brick.
                    if (Hash(float3(floor(column * 0.5), floor(row / 3.0), 4.0)) > 0.98)
                    {
                        float2 g = f * 3.0;
                        g.x += 0.5 * fmod(floor(g.y), 2.0);
                        own = frac(own * 7.0 + Hash(float3(floor(g), column)));
                        g = frac(g);
                        edge = min(edge, 0.34 * min(min(g.x, 1.0 - g.x), 0.6 * min(g.y, 1.0 - g.y)) + 0.004);
                        look.albedo = lerp(look.albedo, dot(look.albedo, 0.3333) * float3(1.75, 0.8, 0.52), 0.62);
                    }
                    edge += (rough - 0.5) * lerp(0.012, 0.034, old);
                    // Fresh mortar is pale and nearly fills the joint, old mortar has sunk or is gone.
                    float open = lerp(0.002, 0.016, old) * (0.5 + frac(own * 3.7));
                    inside = smoothstep(open, open + lerp(0.022, 0.05, old), edge);
                    // No stone is flat: each leans its own way and is hewn a little.
                    float lean = dot(f - 0.5, float2(own - 0.5, frac(own * 7.3) - 0.5)) * 0.5;
                    relief = lerp(lerp(0.55, 0.0, old), 0.74 + 0.26 * own + lean, inside) + rough * 0.13;
                    mortar = lerp(lerp(mortar, look.albedo, 0.6), mortar * 0.55, old);
                }
                look.albedo = lerp(look.albedo * 0.95, lerp(mortar, look.albedo * lerp(0.72, 1.25, own), inside), near);
                look.gloss = saturate(look.gloss * lerp(1.0, lerp(0.35, lerp(0.7, 1.7, frac(own * 5.7)), inside), near));
                // Rain, soot, and moss where it stays wet.
                look.albedo *= lerp(0.68, 1.12, rain);
                look.gloss = saturate(look.gloss * lerp(1.35, 0.8, rain));
                if (!isTiles && p.y < 3.2) look.albedo = lerp(look.albedo, float3(0.045, 0.06, 0.018), 0.65 * saturate((3.2 - p.y) * 0.3) * smoothstep(0.42, 0.7, Noise(p * 0.8)));
                look.height = relief * 0.045 * near;
            }

            // Scale above 0: the grain stands up (on flat tops it runs along z). Below 0: it lies, along x or z in walls and along x on tops.
            void Wood(inout Look look, float3 p, float3 step, float3 normal, float3 dark, float scale)
            {
                bool isTop = abs(normal.y) > 0.7, isSide = abs(normal.x) > abs(normal.z);
                bool alongX = scale < 0.0 && (isTop || !isSide), alongY = scale > 0.0 && !isTop;
                p = (alongX ? p.yzx : alongY ? p.zxy : p) * abs(scale);
                step = (alongX ? step.yzx : alongY ? step.zxy : step) * abs(scale);
                float pixel = max(step.x, step.y);
                float slow = Noise(p * float3(1.7, 1.7, 0.3));
                float streak = lerp(0.5, Noise(p * float3(13.0, 13.0, 0.7) + 5.0), Near(pixel * 13.0));
                // Rings of a tree that stood a little beside the plank, cut lengthwise.
                float ring = length(p.xy + float2(0.31, 0.47)) * 9.0 + slow * 5.0 + streak * 0.4, f = frac(ring);
                float close = Near(pixel * 14.0), late = lerp(0.35, smoothstep(0.15, 0.8, f) * smoothstep(1.0, 0.8, f), close);
                float shade = saturate(late * (0.12 + 0.36 * slow) + 0.25 * streak * slow);
                look.albedo = lerp(look.albedo * lerp(0.88, 1.14, slow), dark, shade);
                look.gloss = saturate(look.gloss * (1.25 - 0.7 * shade - 0.25 * streak));
                look.height = -0.0009 * late * close / abs(scale);
            }

            void Cloth(inout Look look, float3 p, float3 step, float3 normal, float facing, float3 dark, float scale)
            {
                float3 n = abs(normal);
                bool isTop = n.y > max(n.x, n.z), isSide = n.x > n.z;
                float2 q = (isTop ? p.xz : isSide ? p.zy : p.xy) * scale * 110.0, wide = (isTop ? step.xz : isSide ? step.zy : step.xy) * scale * 110.0;
                float close = Near(max(wide.x, wide.y));
                float2 thread = abs(sin(q * PI)), over = 0.7 + 0.3 * cos((q.yx + floor(q)) * PI + float2(0.0, PI));
                float weave = lerp(0.6, max(thread.x * over.x, thread.y * over.y), close);
                float worn = Noise(p * scale * 2.3), nap = Noise(p * scale * 9.0 + 3.0);
                look.albedo = lerp(dark, look.albedo, saturate(0.45 + 0.35 * worn + 0.25 * nap + 0.15 * (weave - 0.6)));
                // The pile catches the light where it bends away from you.
                float rim = pow(1.0 - facing, 2.5);
                look.albedo += rim * (look.albedo * 1.2 + 0.015);
                look.gloss *= 0.55;
                look.height = weave * 0.0005 * close / scale + nap * 0.002 / scale;
            }

            // Soft cells between folds: distance to the nearest against the second nearest of eight points.
            void Leather(inout Look look, float3 p, float3 step, float3 dark, float scale)
            {
                float close = Near(max(step.x, max(step.y, step.z)) * scale * 55.0), fold = 0.4;
                if (close > 0.0)
                {
                    float3 q = p * scale * 34.0 - 0.5, i = floor(q), f = q - i;
                    float nearest = 9.0, next = 9.0;
                    for (int k = 0; k < 8; k++)
                    {
                        float3 corner = float3(k & 1, (k >> 1) & 1, k >> 2);
                        float own = Hash(i + corner);
                        float3 away = corner + (frac(own * float3(1.0, 7.13, 43.7)) - 0.5) * 0.7 - f;
                        float far = dot(away, away);
                        next = min(next, max(far, nearest));
                        nearest = min(nearest, far);
                    }
                    fold = lerp(fold, 1.0 - smoothstep(0.0, 0.42, sqrt(next) - sqrt(nearest)), close);
                }
                float worn = Noise(p * scale * 2.6);
                look.albedo = lerp(look.albedo * lerp(0.85, 1.2, worn), dark, saturate(fold * 0.32 + 0.3 * (1.0 - worn)));
                look.gloss = saturate(look.gloss * (lerp(0.75, 1.25, worn) - 0.5 * fold));
                look.height = -0.0013 * fold * close / scale;
            }

            void Metal(inout Look look, float3 p, float3 step, float3 tarnish, float scale)
            {
                p *= scale;
                float pixel = max(step.x, max(step.y, step.z)) * scale;
                float large = Noise(p * 3.5), small = lerp(0.5, Noise(p * 14.0), Near(pixel * 14.0));
                float dull = smoothstep(0.42, 0.72, large * 0.68 + small * 0.32);
                look.albedo = lerp(look.albedo, tarnish, dull * 0.75);
                look.metal *= 1.0 - 0.45 * dull;
                look.gloss = saturate(look.gloss * (1.08 - 0.45 * dull - 0.16 * small));
                look.height = large * 0.0015 / scale;
            }
            #endif

            #include "Giant.hlsl"

            #if defined(_INDOORS)
            #include "TripFlesh.hlsl"
            #endif

            float3 Relief(float3 normal, float3 position, float height)
            {
                float3 dx = ddx(position), dy = ddy(position), a = cross(dy, normal), b = cross(normal, dx);
                float size = dot(dx, a);
                float3 slope = sign(size) * (ddx_fine(height) * a + ddy_fine(height) * b);
                return SafeNormalize(max(abs(size), 1e-12) * normal - clamp(slope, -abs(size), abs(size)));
            }

            // Gives how much of this place belongs to rooms that move: 0 to 1. Halfway a doorway two rooms count the same.
            float FromRooms(float3 position, float3 smoothNormal, float3 normal, float3 away, float roughness, out float3 light, out float3 mirror)
            {
                float covered = 0.0, total = 0.0;
                uint room = unity_RendererUserValue;
                TripUnfold(tripFolded, position, smoothNormal, normal, away);
                light = 0.0;
                mirror = 0.0;
                [loop] for (int i = 0; i < _RoomCount; i++)
                {
                    float cell = _RoomHalf[i].w;
                    float3 q = mul(_RoomInto[i], float4(position, 1.0)).xyz, inside = (_RoomHalf[i].xyz - abs(q)) * cell;
                    float edge = min(inside.x, min(inside.y, inside.z)), share = saturate(0.5 + edge * 2.0);
                    [branch] if (share > 0.0 && IsLightOfRoom(_RoomNumber[i]))
                    {
                        // Half on the outer face of the wall, all of it 25 cm further in: the same from both sides of a doorway, whichever room comes first.
                        float weight = clamp(edge * 2.0, 0.01, 1.0);
                        // Deep in its own room nothing gets light from a room that stands in the same place.
                        bool isAlone = weight >= 1.0 && room != 0 && abs(_RoomNumber[i] - room) < 0.5;
                        if (isAlone) light = mirror = total = 0.0;
                        float3x3 turn = (float3x3)_RoomInto[i] * cell;
                        float3 cells = _RoomPage[i].xyz, over = 1.0 / _RoomShape.xyz, next = float3(_RoomShape.x * 0.25, 0.0, 0.0);
                        // A little off the wall, where the grid knows more.
                        float3 at = clamp(q + mul(turn, smoothNormal) * 0.4 + cells * 0.5, 0.5, cells - 0.5);
                        at.z += _RoomPage[i].w;
                        float4 even = SAMPLE_TEXTURE3D_LOD(_RoomLight, sampler_LinearClamp, at * over, 0);
                        float3x3 side = float3x3(SAMPLE_TEXTURE3D_LOD(_RoomLight, sampler_LinearClamp, (at + next) * over, 0).xyz,
                                                 SAMPLE_TEXTURE3D_LOD(_RoomLight, sampler_LinearClamp, (at + next * 2.0) * over, 0).xyz,
                                                 SAMPLE_TEXTURE3D_LOD(_RoomLight, sampler_LinearClamp, (at + next * 3.0) * over, 0).xyz);
                        light += weight * (_RoomPower[i] * max(even.rgb + 2.0 * mul(side, mul(turn, normal)), 0.0) + even.a * (0.75 + 0.25 * normal.y) * _RoomLeast[i].rgb);
                        // Smooth things show more clearly where the light comes from.
                        mirror += weight * (_RoomPower[i] * max(even.rgb + lerp(3.0, 2.0, roughness) * mul(side, mul(turn, away)), 0.0) + even.a * (0.75 + 0.25 * away.y) * _RoomLeast[i].rgb);
                        total += weight * even.a;
                        covered = max(covered, share);
                        if (isAlone) break;
                    }
                }
                light /= max(total, 1e-4);
                mirror /= max(total, 1e-4);
                return covered * RoomLightInDuct(position);
            }

            float3 FromLamp(Light light, BRDFData brdf, InputData data, uint layers)
            {
                return IsMatchingLightLayer(light, layers) ? LightingPhysicallyBased(brdf, light, data.normalWS, data.viewDirectionWS, true, false) : 0.0;
            }

            float3 FromLampAt(uint which, BRDFData brdf, InputData inputData, AmbientOcclusionFactor corners, uint layers)
            {
                Light light = GetAdditionalLight(which, inputData.positionWS);
                float arrives = ThroughDoorway(light.layerMask, inputData.positionWS, light.direction);
                // Less than this is not even one step of brightness on the screen.
                [branch] if (Max3(light.color.r, light.color.g, light.color.b) * light.distanceAttenuation * arrives * dot(inputData.normalWS, light.direction) > 0.0008)
                    return arrives * FromLamp(GetAdditionalLight(which, inputData, inputData.shadowMask, corners, true, false), brdf, inputData, layers);
                return 0.0;
            }

            // The same sum as in URP, but the shadow only for a lamp that arrives.
            float3 FromLamps(BRDFData brdf, InputData inputData, AmbientOcclusionFactor corners)
            {
                uint layers = GetMeshRenderingLayer();
                float3 sum = FromLamp(GetMainLight(inputData, inputData.shadowMask, corners, true, false), brdf, inputData, layers);
                #if defined(_ADDITIONAL_LIGHTS)
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint i = 0; i < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); i++)
                    sum += FromLamp(GetAdditionalLight(i, inputData, inputData.shadowMask, corners, true, false), brdf, inputData, layers);
                // What is bent stands elsewhere on the screen than the lamps were sorted for: there all of them count.
                [branch] if (_ScrewWay.w != 0.0 || _CliffSharp >= 0.0005)
                {
                    [loop] for (uint k = 0; k < URP_FP_PROBES_BEGIN; k++) sum += FromLampAt(k + URP_FP_DIRECTIONAL_LIGHTS_COUNT, brdf, inputData, corners, layers);
                    return sum;
                }
                #endif
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    sum += FromLampAt(lightIndex, brdf, inputData, corners, layers);
                LIGHT_LOOP_END
                #endif
                return sum;
            }

            #include "GlassLight.hlsl"

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                // Folds in a model can leave points without a direction: normalize would make that no number at all, and the glow makes a ball of light of it.
                float3 smoothNormal = SafeNormalize(input.normalWS), normal = smoothNormal, restNormal = SafeNormalize(input.restNormal);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                tripFolded = input.folded;
                // Taken here, because a branch with a derivative inside is never skipped.
                float3 p = TripFlow(input.rest), dx = ddx(p), dy = ddy(p), step = abs(dx) + abs(dy);
                float scale = input.surface.w;
                int pattern = (int)round(input.second.w);

                Look look;
                look.albedo = input.color.rgb;
                #if defined(_INDOORS)
                pattern = ThroatPattern(pattern, input.positionWS);
                #endif
                look.gloss = input.surface.x;
                look.metal = input.surface.y;
                look.height = 0.0;
                float3 shine = 0.0;
                float size = (length(ddx(input.positionWS)) + length(ddy(input.positionWS))) / max(length(dx) + length(dy), 1e-9);
                bool isGiant = pattern > 13;

                #if defined(_INDOORS)
                float3 turnX = ddx(restNormal), turnY = ddy(restNormal);
                [branch] if (isGiant) shine = OfGiant(look, pattern, p, step, size, restNormal, smoothNormal, view, input.second.rgb, scale);
                else Draw(look, pattern, p, step, restNormal, saturate(dot(smoothNormal, view)), distance(_WorldSpaceCameraPos, input.positionWS), length(abs(turnX) + abs(turnY)) / (length(step) + 1e-5), input.second.rgb, scale);
                #else
                // What only shows its age inside: stone is spots without metal here, paper has flowers or a weave, skin is fine leather, the rest is plain.
                [branch] if (isGiant) shine = OfGiant(look, pattern, p, step, size, restNormal, smoothNormal, view, input.second.rgb, scale);
                else if (pattern > 8)
                {
                    pattern = pattern == 9 ? 8 : pattern == 11 ? (scale > 0.0 ? 1 : 6) : pattern == 13 ? 7 : 0;
                    scale = abs(scale);
                }
                [branch] if (pattern < 2)
                {
                    if (pattern == 1) look.albedo = lerp(look.albedo, input.second.rgb, Flowers(p * scale, max(step.x + step.z * 0.6, step.y) * scale));
                    float change = 0.04 * (Noise(p * 1.3) - 0.5);
                    float pixel = max(step.x, max(step.y, step.z)) * 7.0;
                    if (pixel < 0.5) change += 0.02 * (Noise(p * 7.0) - 0.5) * Near(pixel);
                    look.albedo *= 1.0 + change;
                    look.gloss = saturate(look.gloss - change);
                }
                else if (pattern == 3 || pattern == 4) Wall(look, p, dx, dy, restNormal, input.second.rgb, scale, pattern == 4);
                else if (pattern == 5) Wood(look, p, step, restNormal, input.second.rgb, scale);
                else if (pattern == 6) Cloth(look, p, step, restNormal, saturate(dot(smoothNormal, view)), input.second.rgb, scale);
                else if (pattern == 7) Leather(look, p, step, input.second.rgb, scale);
                else if (pattern == 8) Metal(look, p, step, input.second.rgb, scale);
                #endif
                float3 through = 0.0;
                #if defined(_INDOORS)
                through = TripFlesh(look, pattern, input.rest, step, input.positionWS, smoothNormal, view);
                #endif
                normal = Relief(normal, input.positionWS, look.height);

                float dust = _Dust * smoothstep(0.5, 0.95, smoothNormal.y);
                look.albedo = lerp(look.albedo, float3(0.3, 0.27, 0.23), 0.3 * dust);
                look.gloss *= 1.0 - 0.6 * dust;
                look.metal *= 1.0 - 0.5 * dust;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = look.albedo;
                surface.metallic = look.metal;
                surface.smoothness = look.gloss;
                surface.emission = input.color.rgb * input.surface.z;
                surface.emission += through;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;
                surface.normalTS = float3(0, 0, 1);

                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.normalWS = normal;
                data.viewDirectionWS = view;
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                BRDFData brdf = InitializeBRDFData(surface, false, false);
                float3 away = reflect(-view, normal), roomLight, roomMirror;
                float covered = FromRooms(input.positionWS, smoothNormal, normal, away, brdf.perceptualRoughness, roomLight, roomMirror);
                half3 mirror = 0.0;
                // What stands still has its light from the bake.
                [branch] if (covered < 1.0)
                {
                    GIParams indirect = (GIParams)0;
                    indirect.positionWS = data.positionWS;
                    indirect.normalWS = normal;
                    indirect.viewDirWS = view;
                    indirect.positionSS = input.positionCS.xy;
                    InitializeBakedGI(indirect, data.bakedGI, data.shadowMask);
                    #if defined(_INDOORS)
                    // Nothing here is smooth enough to show a picture.
                    mirror = data.bakedGI;
                    #else
                    mirror = GlossyEnvironmentReflection(away, data.positionWS, brdf.perceptualRoughness, 1.0, data.normalizedScreenSpaceUV, true);
                    #if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                    // The reflection was taken in the middle of the room. Where less light arrives than there, less is reflected.
                    half3 middle = GlossyEnvironmentReflection(normal, data.positionWS, 1.0, 1.0, data.normalizedScreenSpaceUV, true);
                    mirror *= saturate(Luminance(data.bakedGI) / max(Luminance(middle), 1e-4));
                    #endif
                    #endif
                }
                data.bakedGI = lerp(data.bakedGI, roomLight, covered) * (1.0 - _Dimmed);
                mirror = lerp(mirror, roomMirror, covered) * (1.0 - _Dimmed);
                #if !defined(PROBE_VOLUMES_L1) && !defined(PROBE_VOLUMES_L2)
                data.shadowMask = unity_ProbesOcclusion;
                #endif

                AmbientOcclusionFactor corners = CreateAmbientOcclusionFactor(data, surface, false);
                float3 around = data.bakedGI;
                half occlusion = corners.indirectAmbientOcclusion;
                #if defined(_INDOORS)
                // Corners keep more to themselves, and what no lamp reaches is cold.
                occlusion *= occlusion;
                around = Cold(around);
                mirror = Cold(mirror);
                #endif
                float3 color = surface.emission + shine + (around * brdf.diffuse + mirror * EnvironmentBRDFSpecular(brdf, Pow4(1.0 - saturate(dot(normal, view))))) * occlusion;
                color += FromLamps(brdf, data, corners) + FromGlass(brdf, data) + TripTorn(input.folded, input.positionWS);

                if (pattern == 2)
                {
                    // The low sun shines through the leaves towards you.
                    Light sun = GetMainLight(data.shadowCoord);
                    float through = 0.25 + pow(saturate(dot(-view, sun.direction)), 3.0);
                    color += look.albedo * sun.color * through * lerp(0.35, 1.0, sun.shadowAttenuation) * 0.55;
                }
                return half4(WithAir(TripColor(color, input.positionWS, normal, view), input.positionWS), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 second : SECOND; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 position = Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w), normal = TripTurn(TransformObjectToWorldNormal(input.normal));
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - position);
                #else
                float3 direction = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, normal, direction)));
            }

            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            struct Attributes { float4 position : POSITION; float4 second : SECOND; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; DoorwayCut cut; };
            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w);
                Varyings output;
                output.position = TransformWorldToHClip(Cliff(Screw(world)));
                output.cut = CutByDoorway(world);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return input.position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 second : SECOND; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; DoorwayCut cut; };
            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w);
                Varyings output;
                output.position = TransformWorldToHClip(Cliff(Screw(world)));
                output.cut = CutByDoorway(world);
                output.normal = CliffNormal(world, ScrewNormal(world, TripTurn(TransformObjectToWorldNormal(input.normal))));
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return half4(SafeNormalize(input.normal), 0); }
            ENDHLSL
        }

        // What the bake sees: colour for the bounce, glow as light.
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

            struct Attributes { float4 position : POSITION; float4 color : COLOR; float4 surface : TEXCOORD0; float2 chart : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float4 color : COLOR; float3 surface : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = UnityMetaVertexPosition(input.position.xyz, input.chart, input.chart);
                output.color = input.color;
                output.surface = input.surface.xyz;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                BRDFData brdf = InitializeBRDFData(input.color.rgb, input.surface.y, 0.0, input.surface.x, 1.0, false, false);
                UnityMetaInput meta;
                meta.Albedo = brdf.diffuse + brdf.specular * brdf.roughness * 0.5;
                meta.Emission = input.color.rgb * input.surface.z;
                return UnityMetaFragment(meta);
            }
            ENDHLSL
        }
    }
}
