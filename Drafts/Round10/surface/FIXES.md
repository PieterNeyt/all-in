# Assets/Shaders/Clay.shader

The block of noise that all surfaces inside read.

old
```
Shader "All In/Clay"
{
```
new
```
Shader "All In/Clay"
{
    Properties
    {
        [NoScaleOffset] _Grit("Grit", 3D) = "" {}
    }

```

A second kind for inside, so that the outside stays exactly what it was and neither carries the other along. Air switches it.

old
```
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
```
new
```
            #pragma multi_compile_fragment _ _INDOORS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
```
old
```
            // Masonry and roof tiles: every stone has its own tint and a real edge in the light.
```
new
```
            #if defined(_INDOORS)
            #include "Indoors.hlsl"
            #else
            // Masonry and roof tiles: every stone has its own tint and a real edge in the light.
```
old
```
                look.height = large * 0.0015 / scale;
            }
```
new
```
                look.height = large * 0.0015 / scale;
            }
            #endif
```

Inside, High reads a shadow 9 times instead of 16. The edges get a little harder.

old
```
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
```
new
```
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
```

Whoever stands well inside one room does not have to be looked up in the others.

old
```
                        total += share * even.a;
                        covered = max(covered, share);
                    }
                }
```
new
```
                        total += share * even.a;
                        covered = max(covered, share);
                        if (share >= 1.0) break;
                    }
                }
```

URP looks up the shadow of every lamp in the neighbourhood, also when the lamp does not reach this place or shines on its back. Here that is asked first.

old
```
            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
```
new
```
            float3 FromLamp(Light light, BRDFData brdf, InputData data, uint layers)
            {
                return IsMatchingLightLayer(light, layers) ? LightingPhysicallyBased(brdf, light, data.normalWS, data.viewDirectionWS, true, false) : 0.0;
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
                #endif
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light light = GetAdditionalLight(lightIndex, inputData.positionWS);
                    // Less than this is not even one step of brightness on the screen.
                    [branch] if (Max3(light.color.r, light.color.g, light.color.b) * light.distanceAttenuation * dot(inputData.normalWS, light.direction) > 0.0008)
                        sum += FromLamp(GetAdditionalLight(lightIndex, inputData, inputData.shadowMask, corners, true, false), brdf, inputData, layers);
                LIGHT_LOOP_END
                #endif
                return sum;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
```
old
```
                [branch] if (pattern < 2)
                {
```
new
```
                #if defined(_INDOORS)
                float3 turnX = ddx(restNormal), turnY = ddy(restNormal);
                Draw(look, pattern, p, step, restNormal, saturate(dot(smoothNormal, view)), distance(_WorldSpaceCameraPos, input.positionWS), length(abs(turnX) + abs(turnY)) / (length(step) + 1e-5), input.second.rgb, scale);
                #else
                // What only shows its age inside: stone is spots without metal here, paper has flowers or a weave, skin is fine leather, the rest is plain.
                if (pattern > 8)
                {
                    pattern = pattern == 9 ? 8 : pattern == 11 ? (scale > 0.0 ? 1 : 6) : pattern == 13 ? 7 : 0;
                    scale = abs(scale);
                }
                [branch] if (pattern < 2)
                {
```
old
```
                else if (pattern == 8) Metal(look, p, step, input.second.rgb, scale);
```
new
```
                else if (pattern == 8) Metal(look, p, step, input.second.rgb, scale);
                #endif
```
old
```
                    InitializeBakedGI(indirect, data.bakedGI, data.shadowMask);
                    mirror
```
new
```
                    InitializeBakedGI(indirect, data.bakedGI, data.shadowMask);
                    #if defined(_INDOORS)
                    // Nothing here is smooth enough to show a picture.
                    mirror = data.bakedGI;
                    #else
                    mirror
```
old
```
                    mirror *= saturate(Luminance(data.bakedGI) / max(Luminance(middle), 1e-4));
                    #endif
                }
```
new
```
                    mirror *= saturate(Luminance(data.bakedGI) / max(Luminance(middle), 1e-4));
                    #endif
                    #endif
                }
```
old
```
                mirror = lerp(mirror, roomMirror, covered) * (1.0 - _Dimmed);

                half4 color = UniversalFragmentPBR(data, surface, false, true, false, false, true, false, false);
                // Without reflections URP puts one even colour in their place: that goes out, the mirror comes in.
                half occlusion = CreateAmbientOcclusionFactor(data, surface, false).indirectAmbientOcclusion;
                color.rgb += (mirror - _GlossyEnvironmentColor.rgb) * EnvironmentBRDFSpecular(brdf, Pow4(1.0 - saturate(dot(normal, view)))) * occlusion;
```
new
```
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
                float3 color = surface.emission + (around * brdf.diffuse + mirror * EnvironmentBRDFSpecular(brdf, Pow4(1.0 - saturate(dot(normal, view))))) * occlusion;
                color += FromLamps(brdf, data, corners);
```
old
```
                    color.rgb += look.albedo * sun.color
```
new
```
                    color += look.albedo * sun.color
```
old
```
                return half4(WithAir(color.rgb, input.positionWS), 1.0);
```
new
```
                return half4(WithAir(color, input.positionWS), 1.0);
```

# Assets/Editor/Models/Paint.cs

old
```
public enum Pattern { Plain, Flowers, Leaf, Masonry, Tiles, Wood, Cloth, Leather, Metal }
```
new
```
public enum Pattern { Plain, Flowers, Leaf, Masonry, Tiles, Wood, Cloth, Leather, Metal, Stone, Plaster, Paper, Glazed, Skin }
```

# Assets/Editor/Models/Stonework.cs

old
```
    // The metal pattern without metal gives stone its large soft blotches.
    public static Paint Weathered(string hex, string stain, float gloss = 0.16f) => Paint.Of(hex, gloss).With(Pattern.Metal, stain, 0.55f);
```
new
```
    public static Paint Weathered(string hex, string stain, float gloss = 0.16f) => Paint.Of(hex, gloss).With(Pattern.Stone, stain, 0.55f);
```

# Assets/Scripts/Air.cs

old
```
    public float Density, Floor, Height;
```
new
```
    public float Density, Floor, Height;
    // The clay shows its age inside, and nothing of it outside.
    public bool Indoors;
```
old
```
    void OnDisable() => Shader.SetGlobalVector(ShapeId, Vector4.zero);
```
new
```
    void OnDisable()
    {
        Shader.SetGlobalVector(ShapeId, Vector4.zero);
        Shader.DisableKeyword("_INDOORS");
    }
```
old
```
        if (Sun == null) return;
```
new
```
        if (Sun == null) return;
        if (Indoors) Shader.EnableKeyword("_INDOORS");
        else Shader.DisableKeyword("_INDOORS");
```

# Assets/Scripts/Settings.cs

old
```
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
```
new
```
    // How much of the fine detail of a surface goes, for every quality level.
    static readonly float[] plain = { 1f, 0.5f, 0f, 0f };

    public static void SetLevel(int level)
    {
        if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        Shader.SetGlobalFloat("_Plain", plain[level]);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
```
old
```
        if (QualitySettings.GetQualityLevel() != Quality.Value) QualitySettings.SetQualityLevel(Quality.Value, true);
```
new
```
        SetLevel(Quality.Value);
```

# Assets/Scripts/DevTools.cs

old
```
        QualitySettings.SetQualityLevel(level, true);
```
new
```
        Settings.SetLevel(level);
```

# Assets/Editor/HallScene.cs

old
```
        (air.Density, air.Floor, air.Height) = (0.012f, 0f, 14f);
```
new
```
        (air.Density, air.Floor, air.Height, air.Indoors) = (0.012f, 0f, 14f, true);
```
old
```
        RenderSettings.ambientSkyColor = new Color(0.07f, 0.05f, 0.045f);
        RenderSettings.ambientEquatorColor = new Color(0.085f, 0.055f, 0.042f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.04f, 0.025f);
```
new
```
        RenderSettings.ambientSkyColor = new Color(0.05f, 0.054f, 0.07f);
        RenderSettings.ambientEquatorColor = new Color(0.055f, 0.057f, 0.068f);
        RenderSettings.ambientGroundColor = new Color(0.045f, 0.042f, 0.045f);
```
old
```
        bloom.intensity.Override(0.55f);
```
new
```
        bloom.intensity.Override(0.35f);
```
old
```
        color.saturation.Override(-6f);
        Effect<Vignette>().intensity.Override(0.34f);
```
new
```
        color.saturation.Override(-18f);
        Effect<Vignette>().intensity.Override(0.4f);
```

# Assets/Editor/DinnerLook.cs

old
```
        (air.Density, air.Floor, air.Height) = (0.012f, 0f, 12f);
```
new
```
        (air.Density, air.Floor, air.Height, air.Indoors) = (0.012f, 0f, 12f, true);
```
old
```
(new Color(0.07f, 0.05f, 0.045f), new Color(0.085f, 0.055f, 0.042f), new Color(0.07f, 0.04f, 0.025f));
```
new
```
(new Color(0.05f, 0.054f, 0.07f), new Color(0.055f, 0.057f, 0.068f), new Color(0.045f, 0.042f, 0.045f));
```

# Assets/Editor/Ending/EndingScene.cs

What comes after dinner stays as it is.

old
```
        (Sun, Air) = (Root("Night").GetComponent<Light>(), Root("Dust").GetComponent<Air>());
```
new
```
        (Sun, Air) = (Root("Night").GetComponent<Light>(), Root("Dust").GetComponent<Air>());
        Air.Indoors = false;
```

# Assets/Editor/Models/Bedroom.cs

old
```
    static readonly Paint Stone = Paint.Of("#7d7580", 0.12f), Pale = Paint.Of("#9a9196", 0.14f), Dark = Paint.Of("#544e5a", 0.12f), Mortar = Paint.Of("#38333d", 0.05f), Flag = Paint.Of("#625b5c", 0.25f), Glaze = Paint.Of("#aca48f", 0.65f), Slate = Paint.Of("#373d3c", 0.6f),
```
new
```
    static readonly Paint Stone = Paint.Of("#7d7580", 0.12f).With(Pattern.Stone, "#544c56", 0.55f), Pale = Paint.Of("#9a9196", 0.14f).With(Pattern.Stone, "#6d6469", 0.55f), Dark = Paint.Of("#544e5a", 0.12f).With(Pattern.Stone, "#37323b", 0.55f), Mortar = Paint.Of("#38333d", 0.05f), Flag = Paint.Of("#625b5c", 0.25f).With(Pattern.Stone, "#433d3f", 0.55f), Glaze = Paint.Of("#aca48f", 0.65f), Slate = Paint.Of("#373d3c", 0.6f),
```

# Assets/Editor/Models/ClockRoom.cs

old
```
    static readonly Paint Stone = Paint.Of("#4d464a", 0.18f), Pale = Paint.Of("#62585a", 0.18f), Joint = Paint.Of("#1b181b", 0.1f), Ashlar = Paint.Of("#494248", 0.16f).With(Pattern.Masonry, "#201c21", 0.72f), Cells = Paint.Of("#3b353b", 0.16f).With(Pattern.Masonry, "#1b181d", 0.9f), Flag = Paint.Of("#474045", 0.3f),
```
new
```
    static readonly Paint Stone = Paint.Of("#4d464a", 0.18f).With(Pattern.Stone, "#322c30", 0.55f), Pale = Paint.Of("#62585a", 0.18f).With(Pattern.Stone, "#433b3d", 0.55f), Joint = Paint.Of("#1b181b", 0.1f), Ashlar = Paint.Of("#494248", 0.16f).With(Pattern.Masonry, "#201c21", 0.72f), Cells = Paint.Of("#3b353b", 0.16f).With(Pattern.Masonry, "#1b181d", 0.9f), Flag = Paint.Of("#474045", 0.3f).With(Pattern.Stone, "#2e292d", 0.55f),
```

# Assets/Editor/Models/ChairRoom.cs

old
```
    static readonly Paint Stone = Paint.Of("#8b7d7e", 0.14f), Pale = Paint.Of("#a2928f", 0.14f), Joint = Paint.Of("#3d3336", 0.08f), Ashlar = Paint.Of("#8a7a7c", 0.14f).With(Pattern.Masonry, "#574a4e", 0.75f), Cells = Paint.Of("#75666a", 0.12f).With(Pattern.Masonry, "#4a3e43", 0.95f),
```
new
```
    static readonly Paint Stone = Paint.Of("#8b7d7e", 0.14f).With(Pattern.Stone, "#5f5355", 0.55f), Pale = Paint.Of("#a2928f", 0.14f).With(Pattern.Stone, "#736462", 0.55f), Joint = Paint.Of("#3d3336", 0.08f), Ashlar = Paint.Of("#8a7a7c", 0.14f).With(Pattern.Masonry, "#574a4e", 0.75f), Cells = Paint.Of("#75666a", 0.12f).With(Pattern.Masonry, "#4a3e43", 0.95f),
```

old
```
        Paper = Paint.Of("#a8787a", 0.1f).With(Pattern.Flowers, "#8a5a60", 2.4f), Plaster = Paint.Of("#6d5a56", 0.06f), Backing = Paint.Of("#b3a595", 0.06f), Flag = Paint.Of("#6f6262", 0.2f),
```
new
```
        Paper = Paint.Of("#a8787a", 0.1f).With(Pattern.Paper, "#8a5a60", 2.4f), Plaster = Paint.Of("#6d5a56", 0.06f).With(Pattern.Plaster, "#4a3c36", 1f), Backing = Paint.Of("#b3a595", 0.06f), Flag = Paint.Of("#6f6262", 0.2f).With(Pattern.Stone, "#4b4142", 0.55f),
```

# Assets/Editor/Models/Library.cs

old
```
        Smooth = Paint.Of("#83847d", 0.16f), Flag = Paint.Of("#565b56", 0.28f), PaleFlag = Paint.Of("#7d7e74", 0.28f), Marble = Paint.Of("#1c352b", 0.6f),
```
new
```
        Smooth = Paint.Of("#83847d", 0.16f).With(Pattern.Stone, "#5a5b55", 0.55f), Flag = Paint.Of("#565b56", 0.28f).With(Pattern.Stone, "#393d39", 0.55f), PaleFlag = Paint.Of("#7d7e74", 0.28f).With(Pattern.Stone, "#56574f", 0.55f), Marble = Paint.Of("#1c352b", 0.6f),
```

# Assets/Editor/Models/Shared.cs

old
```
    static readonly Paint Fill = Paint.Of("#7d7580", 0.14f).With(Pattern.Masonry, "#554e5a", 0.72f), Block = Paint.Of("#867d84", 0.14f), DarkBlock = Paint.Of("#575059", 0.16f), Flag = Paint.Of("#625b5c", 0.24f), Joint = Paint.Of("#1c191d", 0.05f),
```
new
```
    static readonly Paint Fill = Paint.Of("#7d7580", 0.14f).With(Pattern.Masonry, "#554e5a", 0.72f), Block = Paint.Of("#867d84", 0.14f).With(Pattern.Stone, "#5b5359", 0.55f), DarkBlock = Paint.Of("#575059", 0.16f).With(Pattern.Stone, "#3a343c", 0.55f), Flag = Paint.Of("#625b5c", 0.24f).With(Pattern.Stone, "#433d3f", 0.55f), Joint = Paint.Of("#1c191d", 0.05f),
```

old
```
        Plank = Paint.Of("#4a3324", 0.22f).With(Pattern.Wood, "#1b110b", 1f), Batten = Paint.Of("#3a271b", 0.22f).With(Pattern.Wood, "#140c08", -1f), Plaster = Paint.Of("#9c9384", 0.06f), Dado = Paint.Of("#3b3a34", 0.1f), Paper = Paint.Of("#5a2229", 0.08f).With(Pattern.Flowers, "#7d6634", 7f), Dust = Paint.Of("#8d8780", 0.03f);
```
new
```
        Plank = Paint.Of("#4a3324", 0.22f).With(Pattern.Wood, "#1b110b", 1f), Batten = Paint.Of("#3a271b", 0.22f).With(Pattern.Wood, "#140c08", -1f), Plaster = Paint.Of("#9c9384", 0.06f).With(Pattern.Plaster, "#6a5847", 1f), Dado = Paint.Of("#3b3a34", 0.1f), Paper = Paint.Of("#5a2229", 0.08f).With(Pattern.Paper, "#7d6634", 7f), Dust = Paint.Of("#8d8780", 0.03f);
```

# Assets/Editor/Models/Hall.cs

old
```
    static readonly Paint Smooth = Stonework.Weathered("#8f868d", "#6b616a", 0.14f), SmoothTrim = Stonework.Weathered("#968d95", "#70666d", 0.14f), SmoothDeep = Stonework.Weathered("#58525e", "#3f3a45"), Flag = Paint.Of("#625b5c", 0.25f), Slate = Paint.Of("#332f38", 0.4f), Red = Paint.Of("#551019", 0.4f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f), Brass = Paint.Of("#8d6e34", 0.5f, 0.75f);
```
new
```
    static readonly Paint Smooth = Stonework.Weathered("#8f868d", "#6b616a", 0.14f), SmoothTrim = Stonework.Weathered("#968d95", "#70666d", 0.14f), SmoothDeep = Stonework.Weathered("#58525e", "#3f3a45"), Flag = Paint.Of("#625b5c", 0.25f).With(Pattern.Stone, "#433d3f", 0.55f), Slate = Paint.Of("#332f38", 0.4f).With(Pattern.Stone, "#211e25", 0.55f), Red = Paint.Of("#551019", 0.4f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f), Brass = Paint.Of("#8d6e34", 0.5f, 0.75f);
```

# Assets/Editor/Models/HallComforts.cs

old
```
    static readonly Paint Hearth = Paint.Of("#7d7580", 0.14f), HearthDark = Paint.Of("#544e5a", 0.16f), Soot = Paint.Of("#0d0a0a", 0.05f), Ember = Paint.Of("#ff5a14", 0.1f, 0f, 2.2f), Log = Paint.Of("#2a1c14", 0.1f).With(Pattern.Wood, "#120b08", 1f),
```
new
```
    static readonly Paint Hearth = Paint.Of("#7d7580", 0.14f).With(Pattern.Stone, "#544c56", 0.55f), HearthDark = Paint.Of("#544e5a", 0.16f).With(Pattern.Stone, "#37323b", 0.55f), Soot = Paint.Of("#0d0a0a", 0.05f), Ember = Paint.Of("#ff5a14", 0.1f, 0f, 2.2f), Log = Paint.Of("#2a1c14", 0.1f).With(Pattern.Wood, "#120b08", 1f),
```

# Assets/Editor/CastleThings.cs

old
```
    static readonly Paint Iron = Castle.Iron, Wax = Paint.Of("#cfc3a4", 0.4f), Wick = Paint.Of("#120d0c", 0.2f), Flame = Castle.Light.Times(1.6f), Stone = Paint.Of("#6d6670", 0.1f).With(Pattern.Masonry, "#2f2a33", 1f), Block = Paint.Of("#7a727d", 0.12f),
```
new
```
    static readonly Paint Iron = Castle.Iron, Wax = Paint.Of("#cfc3a4", 0.4f), Wick = Paint.Of("#120d0c", 0.2f), Flame = Castle.Light.Times(1.6f), Stone = Paint.Of("#6d6670", 0.1f).With(Pattern.Masonry, "#2f2a33", 1f), Block = Paint.Of("#7a727d", 0.12f).With(Pattern.Stone, "#514a53", 0.55f),
```

old
```
        Boards = Paint.Of("#3b291d", 0.15f).With(Pattern.Wood, "#1a110b", 1f), Paper = Paint.Of("#40323a", 0.08f).With(Pattern.Flowers, "#2c2129", 1.6f), Pyjama = Paint.Of("#8d93a3", 0.06f), Stripe = Paint.Of("#4c5570", 0.06f), Skin = Paint.Of("#c9a892", 0.35f),
```
new
```
        Boards = Paint.Of("#3b291d", 0.15f).With(Pattern.Wood, "#1a110b", 1f), Paper = Paint.Of("#40323a", 0.08f).With(Pattern.Paper, "#2c2129", 1.6f), Pyjama = Paint.Of("#8d93a3", 0.06f), Stripe = Paint.Of("#4c5570", 0.06f), Skin = Paint.Of("#c9a892", 0.35f),
```

# Assets/Editor/Models/Corridors.cs

old
```
    static readonly Paint Paper = Paint.Of("#5f7488", 0.12f).With(Pattern.Cloth, "#3d4d5c", 1f), PaperLight = Paint.Of("#7d8f9d", 0.14f), Panel = Paint.Of("#8d9296", 0.3f), PanelDeep = Paint.Of("#62696f", 0.25f), Plaster = Paint.Of("#a5a39b", 0.12f),
```
new
```
    static readonly Paint Paper = Paint.Of("#5f7488", 0.12f).With(Pattern.Paper, "#3d4d5c", -1f), PaperLight = Paint.Of("#7d8f9d", 0.14f).With(Pattern.Paper, "#5a6874", -1f), Panel = Paint.Of("#8d9296", 0.3f), PanelDeep = Paint.Of("#62696f", 0.25f), Plaster = Paint.Of("#a5a39b", 0.12f).With(Pattern.Plaster, "#6f6a60", 1f),
```

old
```
        TileLight = Paint.Of("#8d8a84", 0.5f), TileDark = Paint.Of("#2c3440", 0.55f), Plum = Paint.Of("#4d2136", 0.08f).With(Pattern.Cloth, "#27101b", 1f), DoorBlue = Paint.Of("#3a4d5c", 0.4f), Slate = Weathered("#6a6d78", "#4a4c56"), SlateFlag = Weathered("#565761", "#3c3d46", 0.3f);
```
new
```
        TileLight = Paint.Of("#8d8a84", 0.5f).With(Pattern.Glazed, "#6a665e", 1f), TileDark = Paint.Of("#2c3440", 0.55f).With(Pattern.Glazed, "#7a756a", 1f), Plum = Paint.Of("#4d2136", 0.08f).With(Pattern.Cloth, "#27101b", 1f), DoorBlue = Paint.Of("#3a4d5c", 0.4f), Slate = Weathered("#6a6d78", "#4a4c56"), SlateFlag = Weathered("#565761", "#3c3d46", 0.3f);
```

old
```
    static readonly Paint Sand = Weathered("#8b7f72", "#62584e"), SandPale = Weathered("#a5998a", "#776c5f"), SandFlag = Weathered("#6c6258", "#4b433c", 0.3f), Ochre = Paint.Of("#8a6a34", 0.1f).With(Pattern.Flowers, "#6d4f25", 3.2f), SandPlaster = Paint.Of("#75695c", 0.12f), Dust = Paint.Of("#8d8478", 0.05f);
```
new
```
    static readonly Paint Sand = Weathered("#8b7f72", "#62584e"), SandPale = Weathered("#a5998a", "#776c5f"), SandFlag = Weathered("#6c6258", "#4b433c", 0.3f), Ochre = Paint.Of("#8a6a34", 0.1f).With(Pattern.Paper, "#6d4f25", 3.2f), SandPlaster = Paint.Of("#75695c", 0.12f).With(Pattern.Plaster, "#4d4338", 1f), Dust = Paint.Of("#8d8478", 0.05f);
```

# Assets/Editor/Models/PortraitGallery.cs

old
```
        Damask = Paint.Of("#1f4638", 0.12f).With(Pattern.Cloth, "#0d211b", 1f), DamaskLight = Paint.Of("#2f5a48", 0.16f).With(Pattern.Cloth, "#173127", 1f),
```
new
```
        Damask = Paint.Of("#1f4638", 0.12f).With(Pattern.Paper, "#0d211b", -1f), DamaskLight = Paint.Of("#2f5a48", 0.16f).With(Pattern.Paper, "#173127", -1f),
```

# Assets/Editor/Models/BathHouse.cs

old
```
        Trim = Paint.Of("#98a096", 0.2f).With(Pattern.Masonry, "#646c63", 0.6f), Coping = Paint.Of("#8f998d", 0.42f), Pale = Paint.Of("#8b9a89", 0.5f), Green = Paint.Of("#2b6a50", 0.78f), Bottle = Paint.Of("#143a2c", 0.8f), Cream = Paint.Of("#b9b896", 0.7f), Pool = Paint.Of("#4d9578", 0.7f);
```
new
```
        Trim = Paint.Of("#98a096", 0.2f).With(Pattern.Masonry, "#646c63", 0.6f), Coping = Paint.Of("#8f998d", 0.42f).With(Pattern.Stone, "#626b61", 0.55f), Pale = Paint.Of("#8b9a89", 0.5f).With(Pattern.Glazed, "#6b6656", 1f), Green = Paint.Of("#2b6a50", 0.78f).With(Pattern.Glazed, "#a09a86", 1f), Bottle = Paint.Of("#143a2c", 0.8f).With(Pattern.Glazed, "#8a8572", 1f), Cream = Paint.Of("#b9b896", 0.7f).With(Pattern.Glazed, "#7a7360", 1f), Pool = Paint.Of("#4d9578", 0.7f).With(Pattern.Glazed, "#8f8a76", 1f);
```

old
```
    static readonly Paint China = Paint.Of("#cfd2c0", 0.82f), Linen = Paint.Of("#b9b39c", 0.06f).With(Pattern.Cloth, "#8d8872", 1f), Red = Paint.Of("#6e1420", 0.06f).With(Pattern.Cloth, "#430c14", 1f), Black = Paint.Of("#0b0e0c", 0.2f), Wet = Paint.Of("#13231c", 0.97f), Sky = Paint.Of("#4fa88a", 0.6f, 0f, 1.5f), Glow = Paint.Of("#ff9238", 0.4f, 0f, 3f);
```
new
```
    static readonly Paint China = Paint.Of("#cfd2c0", 0.82f).With(Pattern.Glazed, "#8d8672", 1f), Linen = Paint.Of("#b9b39c", 0.06f).With(Pattern.Cloth, "#8d8872", 1f), Red = Paint.Of("#6e1420", 0.06f).With(Pattern.Cloth, "#430c14", 1f), Black = Paint.Of("#0b0e0c", 0.2f), Wet = Paint.Of("#13231c", 0.97f), Sky = Paint.Of("#4fa88a", 0.6f, 0f, 1.5f), Glow = Paint.Of("#ff9238", 0.4f, 0f, 3f);
```

# Assets/Editor/Models/GreatClock.cs

old
```
    static readonly Paint Block = Paint.Of("#8d8489", 0.12f), Inside = Paint.Of("#17131a", 0.2f), Rim = Paint.Of("#2e1a10", 0.3f), Brass = Paint.Of("#6e5426", 0.5f, 0.8f),
```
new
```
    static readonly Paint Block = Paint.Of("#8d8489", 0.12f).With(Pattern.Stone, "#5f565b", 0.55f), Inside = Paint.Of("#17131a", 0.2f), Rim = Paint.Of("#2e1a10", 0.3f), Brass = Paint.Of("#6e5426", 0.5f, 0.8f),
```

# Assets/Editor/Models/SharedSeams.cs

old
```
    static readonly Paint Brick = Paint.Of("#8a4a34", 0.08f).With(Pattern.Metal, "#5a2f26", 0.8f), Depth = Paint.Of("#1d1716", 0.03f), Render = Paint.Of("#8b7a66", 0.05f), Chalk = Paint.Of("#c9bda6", 0.04f), Lath = Paint.Of("#8a6a48", 0.12f).With(Pattern.Wood, "#4a3420", 1f),
```
new
```
    static readonly Paint Brick = Paint.Of("#8a4a34", 0.08f).With(Pattern.Metal, "#5a2f26", 0.8f), Depth = Paint.Of("#1d1716", 0.03f), Render = Paint.Of("#8b7a66", 0.05f).With(Pattern.Plaster, "#5c4e3e", 1f), Chalk = Paint.Of("#c9bda6", 0.04f), Lath = Paint.Of("#8a6a48", 0.12f).With(Pattern.Wood, "#4a3420", 1f),
```
