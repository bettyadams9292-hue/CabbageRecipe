#ifndef HG_STREET
#define HG_STREET
// Where a point is in its street, a metre at a time, from the map each cell of ground makes as it's cut (Town/StreetMap.cs), so what's drawn on
// the ground knows the kerb, the wheel tracks, the gutter and the foot of the walls. Include after sampler_LinearClamp_HG is declared.
Texture2DArray<float4> _HGStreets; Texture2D<float4> _HGStreetsAt; float _HGStreetsOn;
/// x: metres past the kerb, less than 0 on the carriageway. y: metres past the back of the pavement, less than 0 on it. z: past the edge of a back lane
/// or a path, less than 0 on it. w: how much is driven on the road here, or how trodden the grass is off it. 12: nowhere near one.
float4 HGStreet(float2 at)
{
    if (_HGStreetsOn < 0.5) return float4(12, 12, 12, 0);
    int2 cell = (int2)floor(at / 64); int slot = (int)(_HGStreetsAt.Load(int3(cell & 31, 0)).r * 255 + 0.5) - 1; if (slot < 0) return float4(12, 12, 12, 0);
    return _HGStreets.SampleLevel(sampler_LinearClamp_HG, float3((at - cell * 64.0 + 0.5) / 65.0, slot), 0);
}
/// Which way a value read at each pixel grows over the ground.
float2 HGUphill(float v, float2 at)
{
    float2 px = ddx(at), py = ddy(at); float cx = ddx(v), cy = ddy(v), det = px.x * py.y - px.y * py.x; if (abs(det) < 1e-12) return 0;
    float2 g = float2(cx * py.y - cy * px.y, cy * px.x - cx * py.x) / det; float l = length(g); return l > 1.2 ? g / l : g;
}
/// The two lines the wheels take in a lane, by how far from the kerb: most cars keep to them, so they wear.
half HGTracks(float d) { float a = (d - 0.95) / 0.30, b = (d - 2.50) / 0.34; return exp(-a * a) + exp(-b * b); }
/// How wet a spot is still, from how wet the day is (_HGWet): what dries first (first: 1) is dry while the gutters are still dark.
half HGStillWet(half wet, half first) { return saturate(wet * 1.5 - saturate(first) * 0.5); }
#endif
