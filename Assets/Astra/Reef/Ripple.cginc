#ifndef ASTRA_CAUSTIC_INCLUDED
#define ASTRA_CAUSTIC_INCLUDED
sampler2D _AstraRipple;
// Two sliding wave fields share a single repeating projected irradiance map.
// Both the reef and seabed use world positions to keep the light continuous.
half Caustic(float3 world)
{
    float2 p = world.xz * .119 + world.y * float2(.016,-.027);
    float2 drift = _Time.y * float2(.026,.013);
    half a = tex2D(_AstraRipple,p+drift).r;
    half b = tex2D(_AstraRipple,float2(-p.y,p.x)*1.24-drift).r;
    return saturate(.68h*a + .73h*b + 1.1h*a*b);
}
#endif
