#ifndef ALLIN_DOORWAY
#define ALLIN_DOORWAY
#include "TripFold.hlsl"

// Of a room behind a doorway only what the doorway shows, because two such rooms can stand in the same place. Set by House, see Sightlines.
// Every renderer knows its room (SetShaderUserValue: its number and one more); 0 is everywhere. Only the rooms that stand around the player have one of the slots, see Doorway.cs.
// Slot 0 is everywhere, 1 is nowhere, and the last one is the secret duct (Ducts).
#define ROOM_NUMBERS 24
#define ROOM_NAMES 256
// The slot of every room, four in one.
float4 _DoorwayNames[ROOM_NAMES / 4];
uint DoorwaySlot(uint number)
{
    number = min(number, ROOM_NAMES - 1);
    return (uint)_DoorwayNames[number >> 2][number & 3];
}
float4 _DoorwaySides[ROOM_NUMBERS * 8];
// A bit for every slot whose light comes in.
float _DoorwayLights[ROOM_NUMBERS];
// Of a room behind an open door: its doorway on the floor and the slot of the room before it; the way out of that room and half of how wide it is open; and its height.
float4 _DoorwayAt[ROOM_NUMBERS], _DoorwayWay[ROOM_NUMBERS];
float _DoorwayHigh[ROOM_NUMBERS], _DoorwayHere;

struct DoorwayCut { float4 first : SV_ClipDistance0; float4 second : SV_ClipDistance1; };

// Precise: see Screw.
precise float4 DoorwayFour(float3 world, uint first)
{
    float4 place = float4(world, 1.0);
    precise float4 inside = float4(dot(_DoorwaySides[first], place), dot(_DoorwaySides[first + 1], place), dot(_DoorwaySides[first + 2], place), dot(_DoorwaySides[first + 3], place));
    return inside;
}

DoorwayCut CutByDoorway(float3 world)
{
    uint room = DoorwaySlot(unity_RendererUserValue);
    DoorwayCut cut;
    cut.first = cut.second = tripFolded.w;
    if (room == 0) return cut;
    cut.first = DoorwayFour(world, room * 8);
    cut.second = min(DoorwayFour(world, room * 8 + 4), tripFolded.w);
    return cut;
}

bool IsLightOfRoom(float number)
{
    uint room = DoorwaySlot(unity_RendererUserValue);
    return room == 0 || number < 0.5 || ((uint)_DoorwayLights[room] >> DoorwaySlot((uint)(number + 0.5)) & 1) != 0;
}

// How much of a lamp comes through the door between its room and this one. The layers of a lamp have the slot of its room in bits 4 to 8; without one it shines everywhere.
float ThroughDoorway(uint layers, float3 place, float3 toLamp)
{
    uint lamp = layers >> 4 & 31, room = DoorwaySlot(unity_RendererUserValue);
    if (room == 0) room = (uint)_DoorwayHere;
    if (lamp == 0 || room == 0 || lamp == room) return 1.0;
    bool isBehind = (uint)_DoorwayAt[lamp].w == room;
    if (!isBehind && (uint)_DoorwayAt[room].w != lamp) return 0.0;
    uint own = isBehind ? lamp : room;
    float3 way = isBehind ? _DoorwayWay[own].xyz : -_DoorwayWay[own].xyz, to = _DoorwayAt[own].xyz - place;
    float away = dot(to, way), pace = dot(toLamp, way), wide = _DoorwayWay[own].w;
    // Already past the door.
    if (away <= 0.0) return 1.0;
    if (pace <= 0.0) return 0.0;
    float3 hit = toLamp * (away / pace) - to;
    float soft = 0.06 + 0.05 * away, aside = abs(dot(hit, float3(way.z, 0.0, -way.x)));
    // Nothing of a room gets past the bend of a duct, so that nothing changes there when the room does.
    if (own == ROOM_NUMBERS - 1 && !isBehind) soft /= max(saturate((1.4 - away) / 1.1), 1e-4);
    return saturate((wide - aside) / soft + 0.5) * saturate((_DoorwayHigh[own] - hit.y) / soft + 0.5) * saturate(wide * 10.0);
}
// The light grid of a room fills the box around it, and the secret duct may stand in that: there it comes in by the mouth only, and like the lamps not past the bend.
float RoomLightInDuct(float3 place)
{
    if (DoorwaySlot(unity_RendererUserValue) != ROOM_NUMBERS - 1) return 1.0;
    float3 from = place - _DoorwayAt[ROOM_NUMBERS - 1].xyz;
    float deep = max(dot(from, _DoorwayWay[ROOM_NUMBERS - 1].xyz), length(from.xz));
    return saturate((1.4 - deep) / 1.1) * saturate(_DoorwayWay[ROOM_NUMBERS - 1].w * 2.5);
}
#endif
