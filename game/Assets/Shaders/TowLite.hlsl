// The world for computers that are having a hard time. All the thinking happens once per corner; a pixel looks up one texture and mixes it.
#ifndef TOW_LITE
#define TOW_LITE
#include "TowGrade.hlsl"
TEXTURE2D_ARRAY(_TowLite); SAMPLER(sampler_TowLite);
half3 _TowUp, _TowMid, _TowDown;   // light from above, the sides and the ground
half3 Around(half3 n) { return n.y > 0 ? lerp(_TowMid, _TowUp, n.y) : lerp(_TowMid, _TowDown, -n.y); }
float4x4 _TowLamp; half4 _TowLampCol; float4 _TowBeacon; half3 _TowBeaconCol;

struct LiteV
{
    float4 cs : SV_POSITION; half4 alb : COLOR0; half4 gi : TEXCOORD0; half4 em : TEXCOORD1; float4 uv : TEXCOORD2; float3 lamp : TEXCOORD3; half3 fog : TEXCOORD5;
    #if defined(_MAIN_LIGHT_SHADOWS)
    float4 sh : TEXCOORD4; float2 xz : TEXCOORD6;
    #endif
};

LiteV vert(Attributes v)
{
    LiteV o = (LiteV)0; UNITY_SETUP_INSTANCE_ID(v); int surf = (int)(v.uv1.x+.5), code = (int)(v.uv1.y+.5); float4x4 M = UNITY_MATRIX_M; float3 org = float3(M._m03, M._m13, M._m23), P = v.positionOS;
    float3 ws = Sway(TransformObjectToWorld(P), P, v.uv1); o.cs = TransformWorldToHClip(ws); half3 N = TransformObjectToWorldNormal(v.normalOS), No = v.normalOS, up = half3(0,1,0); float3 toCam = _WorldSpaceCameraPos-ws; float dist = length(toCam); half3 V = toCam/dist;
    half3 sun = _MainLightColor.rgb, L = _MainLightPosition.xyz, alb = SRGBToLinear(v.color.rgb), em = 0; half smooth = v.uv0.x, metal = v.uv0.y, alpha = 1;
    alb *= TowPaint(code, org); half nl = saturate(dot(N, L)); half3 gi = Around(N);

    // ---- where to look in the texture
    half3 a = abs(No); float2 uv = surf == 4 || surf == 5 || surf == 13 || (a.y > a.x && a.y > a.z) ? P.xz : a.x > a.z ? P.zy : P.xy; float layer = surf; uv /= TILE[surf];
    half3 R = reflect(-V, N); half fre = 1-saturate(dot(N, V)); half thin = fre; fre *= fre; fre *= fre; half3 env = Around(R);
    if (surf == 10)
    {
        uv = uv*TILE[10]/float2(15.2, 28)+floor(frac(org.xz*.13)*8)/8; half r = frac(org.x*.71+org.z*.37); em = lerp(half3(1,.72,.38), half3(.75,.9,1), step(.7, r))*_TowNight; gi += env*(.10+fre)*.9/max(.06, dot(alb, .333)); smooth = 0;
    }
    else if (code == 11 || code == 12)
    {
        float r = Hash31(float3(floor(org.xz), floor(v.color.r*255+.5)*.37)); bool shop = code == 11; float id = floor(r*15.99), r2 = frac(r*13.7), r3 = frac(r*31.1), r4 = frac(r*57.3); half lit = step(shop ? .22 : .52, r3); half3 warm = r4 > .84 ? half3(.45,.68,1) : lerp(half3(1,.62,.28), half3(1,.80,.52), r2);
        uv = (float2(fmod(id, 4), floor(id/4))+.03+.94*saturate(v.uv0))*.25; layer = shop ? 17 : 16; alb = 1; nl = 0; gi = (Around(up)+sun*.10)*(shop ? .75 : .42)+warm*lit*_TowNight*1.15; em = env*(.05+fre*.8); smooth = 0; metal = 0;
    }
    else
    {
        if (surf == 11)
        {
            float3 od = ws-org; half3 cn = normalize(half3(od.x*.36, 1.25, od.z*.36)); bool card = code == 15; N = normalize(lerp(N, cn, card ? .82 : .5)); nl = saturate(dot(N, L)); gi = Around(N); float h1 = Hash21(floor(org.xz)), h2 = Hash21(floor(org.zx)+3);
            alb *= lerp(.42, 1.30, card ? .66 : saturate(No.y*.35+.25))*lerp(.75, 1.25, h1)*lerp(half3(1,1,1), half3(1.28,1.02,.62), h2*h2); em += alb*sun*pow(saturate(dot(-V, L)), 3)*.22; smooth = 0; fre = 0;
            if (card) { float k = floor(v.uv0.x*.5+.001); uv = (float2(fmod(k, 4), floor(k/4))+float2(v.uv0.x-k*2, v.uv0.y))*float2(.25, .5); layer = -1; }
        }
        else if (a.y < .4 && (surf == 2 || surf == 3 || surf == 6 || surf == 8 || surf == 9)) alb *= .80+.20*saturate(P.y*.45);
        float t = _Time.y; half s1 = step(.5, frac(t*2.2))*step(.35, frac(t*13)), s2 = (1-step(.5, frac(t*2.2)))*step(.35, frac(t*13+.4)); half3 g = alb;
        if (code == 1) em += g*2; else if (code == 2) em += g*(.06+3.2*_LightsA.x); else if (code == 3) em += g*(.05+.9*_LightsA.x+4*_LightsA.y); else if (code == 4) em += g*(.05+7*_LightsA.z*s1); else if (code == 5) em += g*(.05+7*_LightsA.z*s2);
        else if (code == 6) { float r = Hash31(floor(org)+floor(P/float3(2.6,3,2.6))); em += lerp(half3(1,.70,.36), half3(.7,.85,1), step(.85, r))*step(.45, r)*_TowNight*1.1; }
        else if (code == 7) em += g*(.05+4*_LightsB.x*step(.5, frac(t*1.6))); else if (code == 8) em += g*(.05+4*_LightsB.y*step(.5, frac(t*1.6))); else if (code == 9) em += g*lerp(.18, 2.6, _TowNight); else if (code == 10) em += g*(.05+3*_LightsA.w);
    }
    // ---- weather
    half flat = saturate(N.y*1.6-.6); bool road = surf == 4 || surf == 3 || surf == 0; half w = _TowWet*(.35+.65*flat); alb *= lerp(1, road ? .55 : .74, surf == 1 ? 0 : w); smooth = lerp(smooth, max(smooth, road ? .62 : .4), surf == 11 ? 0 : w); if (surf == 4) em += env*w*(.10+fre*.5);
    if (_TowSnow > .01 && surf != 10) { half s = smoothstep(.35, .75, N.y)*_TowSnow*(surf == 4 ? .34 : 1)*(code == 0 || code >= 15 ? 1 : .2)*(_InstTint < -.5 ? .1 : 1); alb = lerp(alb, half3(.86,.89,.94), s); smooth = lerp(smooth, .2, s); metal *= 1-s; }
    alb = lerp(alb, alb*half3(.55,.42,.32), _LightsB.z*saturate(1.1-P.y*.6)*.8);
    // ---- a highlight and a bit of sky, once per corner
    if (smooth > .22)
    {
        half3 H = normalize(L+V), f0 = lerp(half3(.04,.04,.04), alb, metal); half pw = exp2(1+smooth*8), spec = pow(saturate(dot(N, H)), pw)*(pw+4)*.05*nl;
        em += f0*spec*sun+env*(f0+fre*smooth*.5)*smooth*lerp(.38, 1.35, smoothstep(-.12, .22, R.y+(N.x+N.z)*.06)); alb *= 1-metal*.75;
    }
    if (_TowBeacon.w > 0) { float3 tb = _TowBeacon.xyz-ws; gi += _TowBeaconCol*saturate(1-dot(tb, tb)*_TowBeacon.w)*(.3+.7*saturate(dot(N, normalize(tb)))); }
    #if _GLASS
    alpha = saturate(_Alpha+thin*thin*thin*.75);
    #endif
    o.alb = half4(alb, alpha); o.gi = half4(gi, nl); o.em = half4(em, .35+.65*saturate(1.3-thin)); o.uv = float4(uv, layer, o.cs.w); o.lamp = mul(_TowLamp, float4(ws, 1)).xyz; o.fog = TowHaze(-V);
    #if defined(_MAIN_LIGHT_SHADOWS)
    o.sh = TransformWorldToShadowCoord(ws); o.sh.w = dist; o.xz = ws.xz;
    #endif
    return o;
}

half4 frag(LiteV i) : SV_Target
{
    half4 t = SAMPLE_TEXTURE2D_ARRAY(_TowLite, sampler_TowLite, i.uv.xy, max(i.uv.z, 0)); t.rgb *= 2;
    #if _TOW_LEAF
    half2 lf = SAMPLE_TEXTURE2D(_TowLeaf, sampler_TowLeaf, i.uv.xy).rg; if (i.uv.z < -.5) { clip(lf.r-.5); t = half4(lerp(.72, 1.25, lf.g).xxx, 1); }
    #endif
    half sun = i.gi.a;
    #if defined(_MAIN_LIGHT_SHADOWS)
    half s = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, i.sh.xyz); s = lerp(1, s, _MainLightShadowParams.x); sun *= lerp(s, 1, saturate(i.sh.w*i.sh.w*_MainLightShadowParams.z+_MainLightShadowParams.w))*CloudShade(i.xz);
    #endif
    half3 l = i.gi.rgb+_MainLightColor.rgb*sun;
    if (_TowLampCol.a > 0) { float2 q = i.lamp.xy/max(i.lamp.z, .3); half c = saturate(1-dot(q, q)), z = saturate(1-i.lamp.z*_TowLampCol.a); l += _TowLampCol.rgb*(c*z*z*i.em.a*step(.05, i.lamp.z)); }
    half3 c = i.alb.rgb*t.rgb*l+i.em.rgb*t.a;
    #if defined(FOG_EXP2)
    float f = unity_FogParams.x*i.uv.w; c = lerp(i.fog, c, exp2(-f*f));
    #endif
    return half4(TowGrade(c), i.alb.a);
}
#endif
