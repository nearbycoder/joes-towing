#ifndef TOW_COMMON
#define TOW_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
half4 _Paint, _Paint2;
half4 _LightsA;   // x head, y brake, z strobe, w reverse
half4 _LightsB;   // x blink L, y blink R, z dirt, w ghost pulse
half  _InstTint;  // 1 = pick paint from the object position (houses, warehouses)
half  _Alpha;
CBUFFER_END

TEXTURE2D_ARRAY(_TowColor); SAMPLER(sampler_TowColor); TEXTURE2D_ARRAY(_TowSurface); SAMPLER(sampler_TowSurface);   // scanned materials, see blender/make_pbr.py
TEXTURE2D(_TowNoise); SAMPLER(sampler_TowNoise);
half _TowWet, _TowNight, _TowSnow, _TowRain;

#include "TowAir.hlsl"
half4 _TowShade;   // shadows of the clouds: how dark, how much of the sky, where they are now
half CloudShade(float2 xz) { return 1-_TowShade.x*smoothstep(_TowShade.y, _TowShade.y+.20, SAMPLE_TEXTURE2D(_TowCloud, sampler_TowCloud, xz*.0011+_TowShade.zw).r); }
half3 _TowUp, _TowMid, _TowDown;   // light from above, the sides and the ground, for whoever does not need more than that

float Hash31(float3 p) { p = frac(p*float3(.1031, .1030, .0973)); p += dot(p, p.yzx+33.33); return frac((p.x+p.y)*p.z); }
float Hash21(float2 p) { return Hash31(float3(p, 7.13)); }

static const half TILE[16] = { 3, 3, 2.6, 3.2, 2.6, 2.8, 2.4, 3.0, 1.3, 2.4, 3, 2.2, 2.2, 3.0, .30, 1.2 };
static const half BUMP[16] = { .4, .05, 1.1, 1, 1, 1, 1, 1.1, 1, 1.1, 0, 1, .8, 1, .6, 1.2 };
static const half3 HOUSE[8] = { half3(.86,.84,.78), half3(.50,.60,.66), half3(.62,.66,.52), half3(.74,.60,.44), half3(.58,.36,.30), half3(.80,.76,.62), half3(.42,.48,.56), half3(.72,.72,.74) };

static const half3 CARS[10] = { half3(.80,.80,.78), half3(.035,.035,.04), half3(.36,.37,.38), half3(.13,.14,.15), half3(.32,.03,.03), half3(.05,.11,.27), half3(.50,.45,.36), half3(.06,.15,.09), half3(.62,.63,.64), half3(.28,.13,.06) };

struct Attributes {
    float3 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
// The colour that is not in the mesh: paint, or the house and car colours that come from the instance itself.
half3 TowPaint(int code, float3 org)
{
    half3 c = half3(1,1,1); if (code == 20) c = _InstTint > 1.5 ? CARS[(int)clamp(round((length(UNITY_MATRIX_M._m00_m10_m20)-1)*2000), 0, 9)] : _InstTint > .5 ? HOUSE[(int)(Hash31(floor(org)+.5)*7.99)] : _Paint.rgb;
    else if (code == 21) c = _Paint2.rgb; return c;
}

// ---- things that move in the Oklahoma wind
float3 Sway(float3 ws, float3 os, float2 uv1)
{
    float3 o = float3(UNITY_MATRIX_M._m03, 0, UNITY_MATRIX_M._m23); float t = _Time.y;
    if (uv1.x > 10.5 && uv1.x < 11.5) { float a = saturate(os.y*.12)*.09; ws.xz += a*float2(sin(t*1.4+o.x*.7+os.y*.5)+.4*sin(t*4.3+os.x*2+os.z), cos(t*1.1+o.z*.7+os.y*.4)); }
    else if (uv1.y > 12.5 && uv1.y < 13.5) { float h = os.y*.22; ws.x += h*h*(sin(t*3.1+o.x)*.9+sin(t*7.3+os.y*1.3)*.45); ws.z += h*h*(cos(t*2.3+o.z)*.8+sin(t*8.1+os.y*1.7)*.4); ws.y += -abs(sin(t*3.1+o.x))*h*h*.5+sin(t*9+os.x*3)*abs(os.x)*.35; }
    else if (uv1.y > 13.5 && uv1.y < 14.5) { float a = saturate(abs(os.x)*.5); ws += a*float3(sin(t*5+os.x*2.4)*.05, sin(t*4+os.x*2)*.08, sin(t*6.5-os.x*3.2+o.x)*.28); }
    return ws;
}

// ---- sprays of leaves on quads. uv.x also carries which of the 8 sprays (blender/make_lite.py draws them). r > .5 inside a leaf, g = which leaf
#if _TOW_LEAF
TEXTURE2D(_TowLeaf); SAMPLER(sampler_TowLeaf);
half2 LeafSpray(float2 uv) { float k = floor(uv.x*.5+.001); return SAMPLE_TEXTURE2D(_TowLeaf, sampler_TowLeaf, (float2(fmod(k, 4), floor(k/4))+float2(uv.x-k*2, uv.y))*float2(.25, .5)).rg; }
#define LEAF_VARY float3 leaf : TEXCOORD5;
#define LEAF_VERT(o, v) o.leaf = float3(v.uv0, v.uv1.y);
#define LEAF_CLIP(i) half lf = LeafSpray(i.leaf.xy).r; if (i.leaf.z > 14.5 && i.leaf.z < 15.5) clip(lf-.5);
#else
#define LEAF_VARY
#define LEAF_VERT(o, v)
#define LEAF_CLIP(i)
#endif

// ---- fake rooms behind the glass. u, v in metres from the pane's corner; d = view ray (right, up, into the wall)
half3 Interior(float2 uv, float2 sz, float3 d, float r, bool shop, half night, half3 amb, out half cover)
{
    float D = shop ? 5.5 : 3.4; float3 mn = float3(shop ? -1.5 : -.9, shop ? -.45 : -.8, 0), mx = float3(sz.x+(shop ? 1.5 : .9), sz.y+(shop ? .35 : .5), D);
    float3 p = float3(uv, 0); float3 inv = 1/(d+step(abs(d), 1e-4)*1e-3); float3 tt = max((mn-p)*inv, (mx-p)*inv); float t = min(tt.x, min(tt.y, tt.z)); float3 q = p+d*t;
    float r1 = frac(r*7.31), r2 = frac(r*13.7), r3 = frac(r*31.1), r4 = frac(r*57.3); half3 c; half lit = shop ? step(.22, r3) : step(.52, r3);
    half3 wall = r1 < .25 ? half3(.62,.55,.42) : r1 < .5 ? half3(.42,.52,.52) : r1 < .75 ? half3(.60,.42,.34) : half3(.66,.64,.58);
    if (t == tt.y) { c = d.y > 0 ? half3(.62,.62,.60) : (shop ? lerp(.22, .42, fmod(abs(floor(q.x*1.6)+floor(q.z*1.6)), 2)).xxx : half3(.30,.19,.12)); if (d.y > 0 && shop) c += step(abs(frac(q.x*.42)-.5), .12)*step(abs(frac(q.z*.5)-.5), .36)*1.2; }
    else if (shop)
    {
        bool back = t == tt.z; float x = back ? q.x : q.z; float y = q.y-mn.y; c = wall*.9; float kind = frac(r*83.7);
        if (kind < .42 && y < 2.05) { float2 g = float2(x/.17, y/.41); float2 id = floor(g); float2 f = g-id; float hh = Hash21(id+r*77); float3 pc = .5+.5*cos(6.28*(hh*3.1+float3(0,.33,.67))); c = f.y < .78*frac(hh*9)+.12 && f.x > .06 ? lerp(pc, .42, .62)*.62 : half3(.10,.08,.06); if (f.y > .93) c = half3(.36,.29,.21); if (fmod(id.x+400, 11) < 1) c = half3(.26,.20,.15); }
        else if (kind < .68 && y > .55 && y < 1.65 && abs(frac(x*.31+r2)-.5) < .40) { float k = floor(x/.11); float hh = Hash21(float2(k, floor(r*99))); float3 pc = .5+.5*cos(6.28*(hh*2.3+r2+float3(0,.33,.67))); c = lerp(pc, .38, .55)*(.45+.35*frac(x/.11)); if (y > 1.60) c = .55; if (y < .8+.35*hh) c = wall*.5; }
        else if (y < .95 && (kind < .68 || back)) c = abs(frac(x*.45+r3)-.5) < .33 ? (y > .86 ? half3(.55,.42,.28) : half3(.24,.16,.10)) : wall*.55;
        else if (back && abs(frac(x*.5+r2)-.5) < .28 && y > 2.2 && y < 2.75) c = .5+.5*cos(6.28*(r2+floor(x*.5+r2)*.37+float3(0,.33,.67)));
    }
    else
    {
        c = wall; if (t == tt.z) { float2 f = abs(float2(q.x-sz.x*(.3+.4*r2), q.y-sz.y*.62)); if (f.x < .34 && f.y < .26) c = f.x < .29 && f.y < .21 ? .35+.35*cos(6.28*(r4+q.y*.8+float3(0,.33,.67))) : half3(.12,.08,.05); if (q.y < .15+.25*r4) c = half3(.20,.12,.10)+.18*r2; }
    }
    half fall = 1-.55*saturate(q.z/D); c *= fall; half3 warm = r4 > .84 ? half3(.45,.68,1) : lerp(half3(1,.62,.28), half3(1,.80,.52), r2);
    half3 col = c*(amb*(shop ? .75 : .42)+warm*lit*night*(shop ? 1.25 : 1.05));
    // curtains and blinds sit on the glass
    cover = 0; if (!shop) { float u = uv.x/sz.x, cw = r2*.30; half fold = .78+.22*sin(uv.x*46+r*50); half3 cc = r1 < .5 ? half3(.72,.68,.60) : r1 < .7 ? half3(.45,.30,.28) : half3(.46,.52,.56); if (u < cw || u > 1-cw) { cover = 1; col = cc*fold*(amb*.8+warm*lit*night*.55); } else if (r4 < .4 && uv.y/sz.y > .35+r3*.6) { cover = 1; col = half3(.70,.68,.62)*(.70+.30*step(.3, frac(uv.y*17)))*(amb*.8+warm*lit*night*.5); } }
    else if (uv.y < .5 && r2 < .6) { float hh = Hash21(float2(floor(uv.x/.5), floor(r*99))); if (hh > .55 && uv.y < .12+.38*frac(hh*7) && abs(frac(uv.x/.5)-.5) < .30 && uv.y > .02) { col = (.30+.16*cos(6.28*(hh*5+float3(0,.33,.67))))*(amb*.9+warm*lit*night*.8); cover = .6; } }
    return col;
}
#endif
