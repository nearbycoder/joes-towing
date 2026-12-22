#ifndef TOW_GRADE
#define TOW_GRADE
// The cheap levels have no post-processing at all: exposure, colour and the film curve happen right here, in whatever is being drawn.
// Same curve as URP's ACES, near enough that you have to put two screenshots side by side.
half4 _TowTone;   // rgb = exposure and tint, a = saturation
half3 TowGrade(half3 c)
{
    c = min(c*_TowTone.rgb, 60); half l = dot(c, half3(.2126, .7152, .0722)); c = max(0, lerp(l.xxx, c, _TowTone.a));
    return saturate((c*(c*2.785085+.107772))/(c*(c*2.936045+.887122)+.806889));
}
#endif
