#ifndef ALLIN_DOORWAY
#define ALLIN_DOORWAY
#include "TripFold.hlsl"

// Of a room behind a doorway only what the doorway shows, because two such rooms can stand in the same place. Set by House, see Sightlines.
// Every renderer knows its room (SetShaderUserValue: its number and one more); 0 is everywhere.
#define ROOM_NUMBERS 15
float4 _DoorwaySides[ROOM_NUMBERS * 8];
// A bit for every number whose light comes in.
float _DoorwayLights[ROOM_NUMBERS];

struct DoorwayCut { float4 first : SV_ClipDistance0; float4 second : SV_ClipDistance1; };

float4 DoorwayFour(float3 world, uint first)
{
    float4 place = float4(world, 1.0);
    return float4(dot(_DoorwaySides[first], place), dot(_DoorwaySides[first + 1], place), dot(_DoorwaySides[first + 2], place), dot(_DoorwaySides[first + 3], place));
}

DoorwayCut CutByDoorway(float3 world)
{
    uint room = min(unity_RendererUserValue, ROOM_NUMBERS - 1);
    DoorwayCut cut;
    cut.first = cut.second = tripFolded.w;
    if (room == 0) return cut;
    cut.first = DoorwayFour(world, room * 8);
    cut.second = min(DoorwayFour(world, room * 8 + 4), tripFolded.w);
    return cut;
}

bool IsLightOfRoom(float number)
{
    uint room = min(unity_RendererUserValue, ROOM_NUMBERS - 1);
    return room == 0 || number < 0.5 || ((uint)_DoorwayLights[room] >> (uint)number & 1) != 0;
}
#endif
