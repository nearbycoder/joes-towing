#ifndef TOW_AIR
#define TOW_AIR
// The sky and the light that comes from it. The skies are photographs (Poly Haven, CC0), two at a time plus the grey one when it clouds over, tinted to the hour.
// Env.cs turns the same sky into _TowEnv (what shiny things see, blurrier with every mip) and _TowSH (what falls on everything from all around).
TEXTURE2D(_TowSky); SAMPLER(sampler_TowSky); TEXTURE2D(_TowCloud); SAMPLER(sampler_TowCloud);
float4 _SkyMap[3];   // row in the picture, how much of it, how high its sun was and how high ours is (1 = straight up)
float4 _SkyLow[3], _SkyHigh[3];   // tint at the horizon (w: which way it is turned) and overhead
half3 _SkyTop, _SkyHor, _SkyGround, _SunCol; float4 _SunDir; half _Clouds, _Stars, _Flash;
half3 SkyOne(int k, float az, float e, half t)
{
    float4 m = _SkyMap[k]; e = e < m.w ? e*m.z/m.w : 1-(1-e)*(1-m.z)/(1-m.w); float v = clamp(pow(saturate(e), .625), .004, .996);
    return SAMPLE_TEXTURE2D_LOD(_TowSky, sampler_TowSky, float2(az-_SkyLow[k].w+.5, (m.x+v)*.125), 0).rgb*lerp(_SkyLow[k].rgb, _SkyHigh[k].rgb, t)*m.y;
}
half3 SkyLight(float3 d)
{
    float y = abs(d.y), az = atan2(d.x, d.z)*.15915494, e = (1.5707963-acos(min(y, 1)))*.63661977; half t = sqrt(y); half3 c = 0;
    [branch] if (_SkyMap[0].y > .002) c += SkyOne(0, az, e, t); [branch] if (_SkyMap[1].y > .002) c += SkyOne(1, az, e, t); [branch] if (_SkyMap[2].y > .002) c += SkyOne(2, az, e, t);
    float sd = saturate(dot(d, _SunDir.xyz)); c += _SunCol*((pow(sd, 90)*.30+pow(sd, 9)*.10)*(1-_Clouds*.85)*saturate(y*30)); return c+_Flash*half3(.7,.75,.95)*(.4+.6*y);
}
#ifndef TOW_AIR_SKY_ONLY
TEXTURECUBE(_TowEnv); SAMPLER(sampler_TowEnv); half3 _TowSH[9]; float4 _TowFog;   // near haze, far haze, how fast it thins out going up, how much the sun lights it
half3 Around(half3 n) { return max(0, _TowSH[0]+_TowSH[1]*n.x+_TowSH[2]*n.y+_TowSH[3]*n.z+_TowSH[4]*(n.x*n.y)+_TowSH[5]*(n.y*n.z)+_TowSH[6]*(3*n.y*n.y-1)+_TowSH[7]*(n.x*n.z)+_TowSH[8]*(n.x*n.x-n.z*n.z)); }
half3 Env(half3 R, half rough) { return SAMPLE_TEXTURECUBE_LOD(_TowEnv, sampler_TowEnv, R, rough*5).rgb; }
// The colour of far away: the sky just above the horizon in that direction, brighter toward the sun.
half3 TowHaze(float3 away) { half3 q = normalize(half3(away.x, max(.05, away.y*.6), away.z)); half k = saturate(dot(away, _MainLightPosition.xyz)*.5+.5); k *= k; k *= k; return SAMPLE_TEXTURECUBE_LOD(_TowEnv, sampler_TowEnv, q, 2.6).rgb+_MainLightColor.rgb*(k*k*_TowFog.w); }
// How much of a thing still gets through the air: thick near the ground, thinner higher up.
half TowClear(float3 ws, float dist) { float a = _WorldSpaceCameraPos.y*_TowFog.z, b = (ws.y-_WorldSpaceCameraPos.y)*_TowFog.z; float h = exp(-max(a, -.2))*(abs(b) > .01 ? (1-exp(-b))/b : 1-b*.5); float t = dist*min(h, 1.2); return exp(-(t*_TowFog.x+t*t*_TowFog.y)); }
#endif
#endif
