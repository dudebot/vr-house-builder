// The one light of the house: a warm sun from the front left and cool shade, worked out per corner.
// No real lights, no shadows, so it costs nothing on Quest.
half3 HBLight(float3 n)
{
    half sun = dot(n, float3(-0.36, 0.78, -0.51)) * 0.5 + 0.5;
    half3 c = lerp(half3(0.40, 0.45, 0.56), half3(1.0, 0.985, 0.95), sun);
    return c * (0.97 + 0.06 * n.x);
}
