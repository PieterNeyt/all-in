#ifndef ALLIN_TRIPFOLD
#define ALLIN_TRIPFOLD

// Folds one side of a room up like the page of a book, until its floor hangs upside down above the other side. Set by TripFolding; _FoldPage.x 0 is sober.
float4 _FoldPage;  // angle, metres of floor that become the bend, how long the bend is, how much the end of the page lags behind
float4 _FoldLine;  // the way it points in the world (x, z), where the hinge lies on that way, height of the floor
float4 _FoldRoom;  // middle and half of the room across that way, how far the page reaches past the hinge, height at which the page is torn off
float4 _FoldTear;  // on this side of the hinge: height, from how far behind the hinge the tear rises, how steeply, how bright its edge is

// Of the corner that is being placed: how far it moved along the way and up, over which angle, and how far it is from the tear. Asked right after TripFold.
static float4 tripFolded = float4(0.0, 0.0, 0.0, 1.0);

precise float3 TripFold(float3 world)
{
    precise float3 bent = world;
    [branch] if (_FoldPage.x + _FoldTear.w > 0.0)
    {
        float2 way = _FoldLine.xy;
        float s = dot(world.xz, way) - _FoldLine.z, up = world.y - _FoldLine.w, across = dot(world.xz, float2(way.y, -way.x)) - _FoldRoom.x;
        // Further off stands the mist, see TripFog.
        if (abs(across) < _FoldRoom.y && s < _FoldRoom.z && s > -16.0 && abs(up) < 14.0)
        {
            float ragged = 0.13 * sin(across * 5.3 + 1.7 * sin(s * 3.1)) + 0.09 * sin(s * 7.9 + across * 2.3);
            tripFolded.w = (s > 0.0 ? _FoldRoom.w : _FoldTear.x + max(0.0, _FoldTear.y - s) * _FoldTear.z) + ragged - up;
            if (s > 0.0 && _FoldPage.x > 0.0)
            {
                float bend = _FoldPage.y, round = _FoldPage.z / _FoldPage.x, inside = min(s, bend) / bend, turn = _FoldPage.x * inside, past = max(s - bend, 0.0), lag = _FoldPage.w * past;
                float sine, cosine;
                sincos(turn, sine, cosine);
                float2 along = float2(cosine, sine), off = float2(-sine, cosine);
                float2 at = float2(0.0, round) - off * round + along * past - off * lag * past * 0.5;
                turn -= lag;
                sincos(turn, sine, cosine);
                at += float2(-sine, cosine) * up;
                tripFolded.xyz = float3(at - float2(s, up), turn);
                bent.xz += way * tripFolded.x;
                bent.y += tripFolded.y;
            }
        }
    }
    return bent;
}

float3 TripTurned(float3 direction, float turn)
{
    float2 way = _FoldLine.xy, had = float2(dot(direction.xz, way), direction.y), turned;
    float sine, cosine;
    sincos(turn, sine, cosine);
    turned = float2(cosine * had.x - sine * had.y, sine * had.x + cosine * had.y);
    return float3(direction.xz + way * (turned.x - had.x), turned.y).xzy;
}

// A normal goes along with its corner.
float3 TripTurn(float3 normal)
{
    [branch] if (tripFolded.z != 0.0) normal = TripTurned(normal, tripFolded.z);
    return normal;
}

// Bounced light is looked up where it was worked out: in the room as it is.
void TripUnfold(float4 folded, inout float3 position, inout float3 smoothNormal, inout float3 normal, inout float3 away)
{
    [branch] if (folded.z != 0.0)
    {
        position.xz -= _FoldLine.xy * folded.x;
        position.y -= folded.y;
        smoothNormal = TripTurned(smoothNormal, -folded.z);
        normal = TripTurned(normal, -folded.z);
        away = TripTurned(away, -folded.z);
    }
}

// Where the room is torn it glows, in colours that run along the edge.
float3 TripTorn(float4 folded, float3 position)
{
    float3 glow = 0.0;
    [branch] if (_FoldTear.w > 0.0)
    {
        float near = saturate(1.0 - folded.w * 5.0), fine = saturate(1.0 - folded.w * 28.0);
        float3 color = 0.5 + 0.5 * cos(6.2832 * (dot(position, float3(0.11, 0.17, 0.13)) + _Time.y * 0.12) + float3(0.0, 2.1, 4.2));
        glow = _FoldTear.w * (color * near * near * near * 0.35 + (0.35 + color) * fine * fine * 2.2);
    }
    return glow;
}
#endif
