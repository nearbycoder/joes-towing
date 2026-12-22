// The world with everything on. Same rule as TowLite: whatever can be decided once per corner is decided there.
// A pixel looks at the scanned material (colour, then bumps and roughness), at the clouds, at the shadow map if the sun can reach it at all,
// and at the photographed sky for its reflections. On the best levels also at what TowScreen worked out: contact shadows and what is on screen anyway.
#ifndef TOW_FULL
#define TOW_FULL
#if defined(_SCREEN_SPACE_OCCLUSION)
TEXTURE2D(_TowSsr); SAMPLER(sampler_TowSsr); TEXTURE2D(_TowTouch); SAMPLER(sampler_TowTouch);
#endif
// What a shiny thing sees: the sky as it is right now, the ground, and between them the buildings going by.
half3 Shine(half3 R, half rough, float3 ws)
{
    half b = .03+rough*.8, y = R.y; half3 c = Env(R, rough)+_TowNight*lerp(half3(.10,.10,.14), half3(.015,.025,.055), sqrt(saturate(y))); half town = saturate(1-rough*1.8);
    [branch] if (town > 0 && y < .5)
    {
        float u = R.x/(abs(R.x)+abs(R.z)+.001)*(R.z > 0 ? 7 : -7)+(ws.x+ws.z)*.035, k = floor(u), f = u-k; half h = lerp(.05, .36, Hash21(float2(k, 3))), e = saturate(min(f, 1-f)*(.5/b)+.3), wall = smoothstep(h+b, h-b*.5, y)*e*town, r = Hash21(float2(k, 9));
        half lit = step(.55, Hash21(floor(float2(u*7, y*42))))*_TowNight*saturate(1-rough*5)*step(.02, y); c = lerp(c, _TowMid*lerp(half3(.62,.40,.30), half3(.62,.62,.60), r)+half3(1,.66,.32)*(lit*.8+_TowNight*.05), wall*.85);
    }
    return c;
}
// Big soft patches need no fancy filtering: say which size of the picture to use and it is one cheap look.
half3 Patches(float2 p, float size, half dist) { return SAMPLE_TEXTURE2D_LOD(_TowNoise, sampler_TowNoise, p/size, max(0, log2(dist*4/size))).rgb; }
#define Patch(p, size, dist, layer) Patches(p, size, dist)[layer == 3 ? 0 : layer == 13 ? 1 : 2]

// Nothing here is "nointerpolation": Windows browsers emulate that with a geometry shader, for every triangle in town.
struct Varyings
{
    float4 cs : SV_POSITION; float4 ws : TEXCOORD0; /* w: depth */ half4 n : TEXCOORD1; /* w: surface */ half4 t : TEXCOORD2; /* w: code */ half4 b : TEXCOORD3; /* w: 1 on walls */
    half4 col : COLOR; /* w: how leafy */ float4 uv : TEXCOORD4; /* zw: gloss, metal */ float4 x : TEXCOORD5; /* place on the thing, and its number; leaves and windows keep their own things here */
};
Varyings vert(Attributes v)
{
    Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); int surf = (int)(v.uv1.x+.5), code = (int)(v.uv1.y+.5); float4x4 M = UNITY_MATRIX_M; float3 org = float3(M._m03, M._m13, M._m23), P = v.positionOS; half3 No = v.normalOS;
    o.ws.xyz = Sway(TransformObjectToWorld(P), P, v.uv1); o.cs = TransformWorldToHClip(o.ws.xyz); o.ws.w = o.cs.w; half3 N = TransformObjectToWorldNormal(No); half3 ax = normalize(M._m00_m10_m20), az = normalize(M._m02_m12_m22), ay = cross(az, ax);
    half3 a = abs(No); float2 uv; half3 T = ax, B = ay; if (a.y > a.x && a.y > a.z) { uv = P.xz; B = az; } else if (a.x > a.z) { uv = P.zy; T = az; } else uv = P.xy;
    half3 col = SRGBToLinear(v.color.rgb)*TowPaint(code, org); o.col.w = 1; o.uv = float4(uv, v.uv0); float3 o5 = floor(org)+.5; o.x = float4(P, surf == 10 ? floor(dot(o5.xz-.5, 1))+round(No.x)*3+round(No.z)*7 : dot(floor(o5), float3(1, 37, 7)));
    if (surf == 11)
    {   // lighter tops, every tree its own green, and light that rolls over the whole crown
        float3 od = o.ws.xyz-o5; half3 cn = normalize(half3(od.x*.36, 1.25, od.z*.36)); half wrap = code == 15 ? .68 : saturate(N.y*.35+.25); float h1 = Hash21(floor(org.xz)), h2 = Hash21(floor(org.zx)+3);
        N = normalize(lerp(N, cn, code == 15 ? .82 : .5)); col *= lerp(.42, 1.30, wrap)*lerp(.75, 1.25, h1)*lerp(half3(1,1,1), half3(1.28,1.02,.62), h2*h2); o.uv.zw = half2(.34, 0); o.x = float4(v.uv0, dot(TransformObjectToWorldNormal(No), normalize(_WorldSpaceCameraPos-o.ws.xyz)), 0);
    }
    else if (code == 11 || code == 12)
    {   // windows: where the eye looks, measured from the pane
        half3 Tw = normalize(cross(No, half3(0,1,0))); float3 V = o.ws.xyz-_WorldSpaceCameraPos; V = float3(dot(V, ax), dot(V, ay), dot(V, az)); float2 sz = v.color.gb*16;
        T = half3(0,0,0); B = half3(Hash31(float3(floor(org.xz), floor(v.color.r*255+.5)*.37)), sz); o.x = float4(dot(V, Tw), V.y, -dot(V, No), 0); o.uv = float4(saturate(v.uv0)*sz, .95, 0); col = .015;
    }
    o.n = half4(N, surf); o.t = half4(T, code); o.b = half4(B, a.y < .4 && (surf == 2 || surf == 3 || surf == 6 || surf == 8 || surf == 9) ? 1 : 0); o.col.rgb = col; return o;
}

struct Stuff { half3 diff, spec; half rough, r2, norm; };
half3 Lit(Stuff s, half3 N, half3 V, half3 L)
{   // URP's own highlight formula
    half3 H = SafeNormalize(L+V); float nh = saturate(dot(N, H)); half lh = saturate(dot(L, H)); float d = nh*nh*(s.r2-1)+1.00001; half t = min(s.r2/(d*d*max(.1h, lh*lh)*s.norm), 60); return s.diff+s.spec*t;
}

half4 frag(Varyings i) : SV_Target
{
    int surf = (int)(i.n.w+.5), code = (int)(i.t.w+.5); half3 albedo = i.col.rgb, emis = 0, Ng = normalize(i.n.xyz), N = Ng; half smooth = i.uv.z, metal = i.uv.w; float3 toCam = _WorldSpaceCameraPos-i.ws.xyz; half dist = length(toCam); half3 V = toCam/max(dist, .01); float2 uv = i.uv.xy; float3 P = i.x.xyz; float tt = _Time.y;
    half3 sun = _MainLightColor.rgb, L = _MainLightPosition.xyz; bool room = code == 11 || code == 12;
    float2 tuv = uv/TILE[surf]; half3 dc = SAMPLE_TEXTURE2D_ARRAY(_TowColor, sampler_TowColor, tuv, surf).rgb; dc *= dc*4;
    #if _TOW_LEAF
    half2 ls = LeafSpray(i.x.xy);
    #endif

    [branch] if (surf == 10)
    {   // curtain wall: floors, mullions, blinds, the one guy still working at 2am
        float2 c = float2(uv.x/1.9, uv.y/3.5); float2 id = floor(c), f = c-id; float r = Hash31(float3(id, round(i.x.w)));
        half fade = saturate(1-dist/420); half frame = 1-step(.07, f.x)*step(f.x, .93)*step(.12, f.y)*step(f.y, .95); frame *= .35+.65*fade;
        half blind = step(1-r*.55, f.y); albedo = lerp(albedo*(0.7+.6*r), half3(.30,.30,.28), blind*.55); albedo = lerp(albedo, half3(.20,.20,.21), frame); smooth = lerp(.93, .45, max(frame, blind*.4));
        half lit = step(.60, r)*(1-frame); half3 warm = lerp(half3(1,.72,.38), half3(.75,.9,1), step(.86, r)); emis += warm*lit*_TowNight*(.85-blind*.45)*(.25+.75*frac(r*17))*(f.y > .35 ? 1 : .55);
    }
    else if (room)
    {   // real-ish rooms behind the glass
        float3 e = normalize(i.x.xyz); e.z = max(.05, e.z); half cover; emis = Interior(uv, i.b.yz, e, i.b.x, code == 11, _TowNight, _TowUp+sun*.10, cover); smooth = lerp(.95, .55, cover*.6);
    }
    else
    {
        half k = surf == 1 ? 0 : 1, fade = saturate(1.15-dist/260); half3 ds = half3(.5,.5,.5); [branch] if (fade > 0 && surf != 1) ds = SAMPLE_TEXTURE2D_ARRAY(_TowSurface, sampler_TowSurface, tuv, surf).rgb;
        albedo *= lerp(half3(1,1,1), dc, k*lerp(.45, 1, fade)); smooth = saturate(smooth-(ds.b-.5)*1.5*k);
        half2 nxy = (ds.xy*2-1)*(BUMP[surf]*fade*(surf == 4 || surf == 3 ? 1-.75*_TowWet : 1));
        [branch] if (surf == 12)
        {   // where the paint has come off, and it always comes off in the same places
            half r = smoothstep(.80, .45, dot(dc, half3(.33,.34,.33)))*smoothstep(.46, .60, Patch(uv.yx+1.7, 3.1, dist*.3, 13)*.6+Patch(uv, 1.4, dist*.3, 3)*.4); albedo = lerp(i.col.rgb*lerp(half3(1,1,1), dc, .16), lerp(half3(.20,.075,.03), i.col.rgb, .25)*lerp(half3(1,1,1), dc, .5)*1.5, r); smooth = lerp(smooth+.10, .18, r); metal *= 1-r;
        }
        else if (surf == 11)
        {   // ragged leafy edges
            #if _TOW_LEAF
            if (code == 15) { clip(ls.x-.5); albedo *= lerp(.72, 1.25, ls.y); smooth = .34; } else if (dist < 170) clip(saturate(i.x.z)-(1.05-Patch(uv, 1.35, dist*.12, 11)*1.15)*.62*saturate(1.3-dist/170));
            #endif
            half s = saturate(dot(-V, L)); emis += albedo*sun*(s*s*s*.32);
        }
        else if (surf == 5 || surf == 13)
        {   // no two lawns are the same
            albedo *= lerp(.55, 1.25, Patch(i.ws.xz, 61, dist, 3)); albedo = lerp(albedo, albedo*half3(1.30,1.02,.66), saturate((Patch(i.ws.zx, 173, dist, 13)-.42)*2.4));
        }
        else if (surf == 4 || surf == 3 && i.b.w < .5)
        {   // where the oil dripped and the sun bleached it
            half3 q = Patches(i.ws.xz, 34, dist); half o = lerp(.80, 1.18, q.r)*lerp(.90, 1.08, q.g); albedo *= o; smooth = saturate(smooth+(1-o)*.35);
        }
        else if (i.b.w > .5 && dist < 200)
        {   // grime: splash-back at the bottom, streaks from the top
            half near = saturate(1.6-dist/125), gn = Patch(float2(uv.x*.21, uv.y*.035), 1, dist*.12, 13), g2 = Patch(uv, 11, dist, 3);
            albedo *= (1-.34*smoothstep(1.5, 0, P.y+(g2-.5)*1.6)*near)*lerp(1, .72+.5*gn, .7*near); albedo *= lerp(1, half3(.86,.80,.72), saturate((g2-.5)*2)*near);
        }
        N = normalize(Ng+i.t.xyz*nxy.x+i.b.xyz*nxy.y);
    }

    // ---- light codes
    [branch] if (code != 0 && !room)
    {
        half s1 = step(.5, frac(tt*2.2))*step(.35, frac(tt*13)), s2 = (1-step(.5, frac(tt*2.2)))*step(.35, frac(tt*13+.4)); half3 g = albedo;
        if (code == 1) emis += g*2;
        else if (code == 2) emis += g*(.06+3.2*_LightsA.x);
        else if (code == 3) emis += g*(.05+.9*_LightsA.x+4.0*_LightsA.y);
        else if (code == 4) emis += g*(.05+7.0*_LightsA.z*s1);
        else if (code == 5) emis += g*(.05+7.0*_LightsA.z*s2);
        else if (code == 6 && surf != 10) { float r = Hash31(round(i.x.w)*float3(.37,1.7,.71)+floor(P/float3(2.6,3.0,2.6))); emis += lerp(half3(1,.70,.36), half3(.7,.85,1), step(.85, r))*step(.45, r)*_TowNight*1.1; }
        else if (code == 7) emis += g*(.05+4*_LightsB.x*step(.5, frac(tt*1.6)));
        else if (code == 8) emis += g*(.05+4*_LightsB.y*step(.5, frac(tt*1.6)));
        else if (code == 9) emis += g*lerp(.18, 2.6, _TowNight);
        else if (code == 10) emis += g*(.05+3*_LightsA.w);
    }

    // ---- weather
    [branch] if (_TowWet > .01)
    {
        half up = saturate(N.y*1.4-.3), geoUp = saturate(Ng.y*1.6-.6), pud = Patch(i.ws.xz, 23, dist*.5, 13); bool hard = surf == 4 || surf == 3 || surf == 0;
        half w = _TowWet*(.35+.65*up)*(hard ? lerp(.55, 1, smoothstep(.42, .62, pud)) : 1); albedo *= lerp(1, hard ? .50 : .72, w*(surf == 1 ? 0 : 1)); smooth = lerp(smooth, max(smooth, hard ? .76 : .5), w);
        if ((surf == 4 || surf == 3) && geoUp > 0)
        {
            half p = smoothstep(.52, .60, pud)*geoUp*_TowWet; half3 fl = half3(0,1,0);
            if (dist < 35 && _TowRain > .02) { float2 q = i.ws.xz*2.2; float2 c = floor(q); float2 f = frac(q)-.5; float h = Hash21(c); float ph = frac(tt*1.3+h); float rr = length(f+(h-.5)*.4); half rip = sin((rr-ph*.6)*42)*smoothstep(.12, 0, abs(rr-ph*.6))*(1-ph)*_TowRain*saturate(1-dist/35); fl = normalize(half3(f.x*rip*.6, 1, f.y*rip*.6)); }
            N = normalize(lerp(N, fl, p*.93)); smooth = lerp(smooth, .955, p); albedo *= lerp(1, .62, p);
        }
    }
    [branch] if (_TowSnow > .01 && surf != 10)
    {
        half n = Patch(i.ws.xz, 9, dist*.5, 13), amt = surf == 4 ? .42 : surf == 11 ? .5 : 1, s = smoothstep(.35, .75, Ng.y+(n-.5)*.7)*_TowSnow*amt*(code == 0 || code >= 20 ? 1 : .2)*(_InstTint < -.5 ? .1 : 1); /* -1: somebody, who shakes it off */
        if (surf == 4) s *= smoothstep(.40, .62, n); albedo = lerp(albedo, half3(.86,.89,.94), s); smooth = lerp(smooth, .28, s); metal *= 1-s; N = normalize(lerp(N, Ng, s*.6));
    }
    albedo = lerp(albedo, albedo*half3(.55,.42,.32), _LightsB.z*saturate(1.1-P.y*.6)*.8);

    // ---- light: the sky all around, the sun, whatever lamps there are
    half cloud = CloudShade(i.ws.xz); albedo = saturate(albedo*cloud); Stuff s; half pr = 1-smooth, ref = lerp(.04, 1, metal), nv = saturate(dot(N, V)), fr = 1-nv; fr *= fr; fr *= fr; s.diff = albedo*(1-ref); s.spec = lerp(half3(.04,.04,.04), albedo, metal); s.rough = max(pr*pr, .0079); s.r2 = s.rough*s.rough; s.norm = s.rough*4+2;
    // bumps smaller than a pixel still scatter light: what the normal does between neighbours goes into the roughness, so nothing sparkles
    half3 dnx = ddx(N), dny = ddy(N); s.r2 = min(1, s.r2+min(.18, .5*(dot(dnx, dnx)+dot(dny, dny)))); s.rough = sqrt(s.r2); s.norm = s.rough*4+2; pr = sqrt(s.rough);
    half3 R = reflect(-V, N), env = Shine(R, pr, i.ws.xyz); half nl = dot(N, L), shade = 1, occ = 1; half3 dir = 0;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    float2 suv = GetNormalizedScreenSpaceUV(i.cs); AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(suv); occ = ao.indirectAmbientOcclusion; shade = ao.directAmbientOcclusion*SAMPLE_TEXTURE2D_LOD(_TowTouch, sampler_TowTouch, suv, 0).r;
    half4 ssr = 0;
    #if !_GLASS
    [branch] if (smooth > .4 && dist < 140) { float2 bend = (mul((float3x3)UNITY_MATRIX_V, N-Ng).xy)*float2(.05, -.05); ssr = SAMPLE_TEXTURE2D_LOD(_TowSsr, sampler_TowSsr, suv+bend, 0); env = env*(1-ssr.a)+ssr.rgb; }
    #endif
    #endif
    // how much of what is around a surface of this roughness throws back at this angle (Karis' fit of the real integral)
    half4 kr = pr*half4(-1, -.0275, -.572, .022)+half4(1, .0425, 1.04, -.04); half a4 = min(kr.x*kr.x, exp2(-9.28*nv))*kr.x+kr.y; half2 ab = half2(-1.04, 1.04)*a4+kr.zw; half so = saturate(pow(abs(nv+occ), exp2(-16*pr-1))-1+occ);   /* corners do not mirror the sky */
    half3 gi = s.diff*Around(N)*occ+env*(s.spec*ab.x+ab.y)*so;
    [branch] if (nl > 0)
    {
        #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        half gone = GetMainLightShadowFade(i.ws.xyz); [branch] if (gone < 1) shade *= lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(i.ws.xyz)), 1, gone);
        #endif
        if (shade > 0) dir = Lit(s, N, V, L)*sun*(nl*shade);
    }
    half3 c = gi+dir+emis;
    #if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0; inputData.positionWS = i.ws.xyz; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); uint many = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(many)
        Light l = GetAdditionalLight(lightIndex, i.ws.xyz, half4(1,1,1,1)); half k = saturate(dot(N, l.direction))*l.distanceAttenuation*l.shadowAttenuation; if (k > .0005) c += Lit(s, N, V, l.direction)*l.color*k;
    LIGHT_LOOP_END
    #endif

    [branch] if (surf == 1 && smooth > .55 && metal < .6 && dist < 90)
    {   // car paint: a wet looking clear coat with the sky in it, and little flakes that catch the sun
        half f = 1-saturate(dot(Ng, V)); f *= f*f; half3 cc = Shine(reflect(-V, Ng), .06, i.ws.xyz); half fc = .04+.96*f*(1-nv)*(1-nv);
        #if defined(_SCREEN_SPACE_OCCLUSION)
        half4 sr = SAMPLE_TEXTURE2D_LOD(_TowSsr, sampler_TowSsr, suv, 0); cc = cc*(1-sr.a)+sr.rgb;
        #endif
        fc *= saturate(1.6-dist/60)*so; c = c*(1-fc)+cc*fc;
        if (dist < 16 && nl > 0) { float3 q = floor(P*210); half3 fl = normalize(Ng+(half3(Hash31(q), Hash31(q+7), Hash31(q+19))-.5)*.55); half sp = pow(saturate(dot(fl, normalize(V+L))), 70)*saturate(1.3-dist/14); c += (albedo+.08)*sun*(sp*1.6*shade); }
    }
    half alpha = 1;
    #if _GLASS
    half g = 1-nv; alpha = saturate(_Alpha+g*g*g*.75);
    #endif
    c = lerp(TowHaze(-V), c, TowClear(i.ws.xyz, dist));
    return half4(min(c, 200), alpha);
}
#endif
