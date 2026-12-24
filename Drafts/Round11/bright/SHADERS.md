# bright: the least light of a room (goes with block 1 of FIXES.md)

## Assets/Shaders/Clay.shader

OLD
```
            float _RoomPower[ROOMS], _RoomNumber[ROOMS];
```
NEW
```
            float _RoomPower[ROOMS], _RoomNumber[ROOMS];
            float4 _RoomLeast[ROOMS];  // light from everywhere
```

OLD
```
                        light += share * _RoomPower[i] * max(even.rgb + 2.0 * mul(side, mul(turn, normal)), 0.0);
```
NEW
```
                        light += share * (_RoomPower[i] * max(even.rgb + 2.0 * mul(side, mul(turn, normal)), 0.0) + even.a * (0.75 + 0.25 * normal.y) * _RoomLeast[i].rgb);
```

OLD
```
                        mirror += share * _RoomPower[i] * max(even.rgb + lerp(3.0, 2.0, roughness) * mul(side, mul(turn, away)), 0.0);
```
NEW
```
                        mirror += share * (_RoomPower[i] * max(even.rgb + lerp(3.0, 2.0, roughness) * mul(side, mul(turn, away)), 0.0) + even.a * (0.75 + 0.25 * away.y) * _RoomLeast[i].rgb);
```
