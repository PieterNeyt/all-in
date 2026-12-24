# castle: changes in the shaders (apart from FIXES.md, because check.sh has no shaders)

## Assets/Shaders/Clay.shader
Every pass that is seen by the eye, and not the one for shadows.

OLD
```
        #include "Air.hlsl"
```
NEW
```
        #include "Air.hlsl"
        #include "Doorway.hlsl"
```
OLD
```
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // What a pattern may change.
```
NEW
```
                float4 color : COLOR;
                DoorwayCut cut;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // What a pattern may change.
```
OLD
```
            float _RoomPower[ROOMS];
```
NEW
```
            float _RoomPower[ROOMS], _RoomNumber[ROOMS];
```
OLD
```
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
```
NEW
```
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.cut = CutByDoorway(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
```
OLD
```
                    [branch] if (share > 0.0)
```
NEW
```
                    [branch] if (share > 0.0 && IsLightOfRoom(_RoomNumber[i]))
```
OLD
```
            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w));
            }
            half4 Fragment(float4 position : SV_POSITION) : SV_Target { return position.z; }
```
NEW
```
            struct Varyings { float4 position : SV_POSITION; DoorwayCut cut; };
            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w);
                Varyings output;
                output.position = TransformWorldToHClip(world);
                output.cut = CutByDoorway(world);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return input.position.z; }
```
OLD
```
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.position = TransformWorldToHClip(Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w));
```
NEW
```
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; DoorwayCut cut; };
            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = Sway(TransformObjectToWorld(input.position.xyz), input.position.y, input.second.w);
                Varyings output;
                output.position = TransformWorldToHClip(world);
                output.cut = CutByDoorway(world);
```

## Assets/Shaders/Blood.shader
OLD
```
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            UNITY_INSTANCING_BUFFER_START
```
NEW
```
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Doorway.hlsl"

            UNITY_INSTANCING_BUFFER_START
```
OLD
```
                float4 film : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
```
NEW
```
                float4 film : TEXCOORD3;
                DoorwayCut cut;
                UNITY_VERTEX_INPUT_INSTANCE_ID
```
OLD
```
                output.positionWS = TransformObjectToWorld(input.position.xyz);
```
NEW
```
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.cut = CutByDoorway(output.positionWS);
```

## Assets/Shaders/Water.shader
OLD
```
            #include "Assets/Shaders/Air.hlsl"
```
NEW
```
            #include "Assets/Shaders/Air.hlsl"
            #include "Assets/Shaders/Doorway.hlsl"
```
OLD
```
                float3 rest : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
```
NEW
```
                float3 rest : TEXCOORD1;
                DoorwayCut cut;
                UNITY_VERTEX_INPUT_INSTANCE_ID
```
OLD
```
                output.positionWS = TransformObjectToWorld(input.position.xyz);
```
NEW
```
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.cut = CutByDoorway(output.positionWS);
```
