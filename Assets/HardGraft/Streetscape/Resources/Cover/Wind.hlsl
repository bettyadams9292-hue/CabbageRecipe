#ifndef HG_WIND
#define HG_WIND
// The one wind that everything leans to (Cover/Wind.cs sets it): grass, trees, shrubs, washing.
// _HGWind: xy which way it blows, z how hard (0.35 a light air, 1.3 a wet gale).
// _HGGust: xy how far the air has travelled, in metres; z how blustery it is just now, about 1.
float4 _HGWind, _HGGust;
/// The gust passing over a place, 0 a lull to about 1.1. Long fronts, bowed and uneven, that travel over the ground at the wind's own pace. Wind.Gust in Cover/Wind.cs is the same sum.
float HGGust(float2 at)
{
    float2 q = at - _HGGust.xy; float a = q.x * 0.83 + q.y * 0.56, b = q.y * 0.83 - q.x * 0.56;
    float front = sin(a * 0.105 + 1.7 * sin(b * 0.037 + 1.3) + 0.9 * sin(a * 0.023)), small = sin(a * 0.39 + b * 0.17 + 1.4 * sin(b * 0.21)), lull = 0.5 + 0.5 * sin(a * 0.019 - b * 0.013 + 2.1);
    float g = saturate(0.42 + 0.40 * front + 0.16 * small); return g * g * (0.45 + 0.75 * lull);
}
#endif
