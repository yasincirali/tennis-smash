// Oyuncunun teni, gözü ve kirpiği (2026-12-26, tool/karakter/deri.py). Doku ten renginin çarpanıdır (÷1,25): altı ten rengi aynı dokuyu
// kullanır, yanak, dudak, eklem ve tırnak onunla birlikte açılır koyulur; alfa kaş telleridir (saç renginden). Köşe rengi: r = ten, g = göz.
// _KesimN: RG teğet normali, B gölge. Işık Standard; ek olarak derinin ışık sınırında sıcak geçiş (deri altı saçılması) ve gözde parlaklık.
Shader "TennisSmash/Deri"
{
    Properties
    {
        _MainTex ("Ten", 2D) = "white" {}
        _KesimN ("Normal ve golge", 2D) = "bump" {}
        _Ten ("Ten", Color) = (.85,.6,.42,1)
        _Kas ("Kas", Color) = (.2,.13,.08,1)
        _Dolgu ("Golgede renk", Float) = .13
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        CGPROGRAM
        #pragma surface surf Deri vertex:vert nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"
        sampler2D _MainTex, _KesimN; fixed4 _Ten, _Kas; half _Dolgu;
        struct Input { float2 b; fixed4 rk; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.b = v.texcoord.xy; o.rk = v.color; }
        inline half4 LightingDeri(SurfaceOutputStandard s, half3 viewDir, UnityGI gi)
        {
            half4 c = LightingStandard(s, viewDir, gi); half nl = dot(s.Normal, gi.light.dir); half sar = saturate((nl + .35) / 1.35) - saturate(nl);
            c.rgb += s.Albedo * gi.light.color * half3(1, .42, .26) * sar * .55 * s.Metallic; return c;   // Metallic burada "ten mi" bilgisini taşır
        }
        inline void LightingDeri_GI(SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi) { half m = s.Metallic; s.Metallic = 0; LightingStandard_GI(s, data, gi); s.Metallic = m; }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            fixed4 t = tex2D(_MainTex, i.b); fixed3 n = tex2D(_KesimN, i.b).rgb; half ten = i.rk.r, goz = i.rk.g; half3 a = lerp(t.rgb * 1.12, lerp(t.rgb * 1.25 * _Ten.rgb, _Kas.rgb, t.a), ten); a *= 1 - half3(.17, .25, .30) * ten * smoothstep(.56, .84, dot(a, half3(.333, .333, .333)));   // en açık ten güneşte beyaza yanmasın
           
            half2 xy = (n.xy * 2 - 1) * ten; o.Normal = half3(xy, sqrt(saturate(1 - dot(xy, xy)))); half g = lerp(1, n.b * 1.06, ten); o.Albedo = a * g; half cuk = lerp(1, smoothstep(.32, .85, n.b), ten); o.Smoothness = goz > .5 ? .74 : lerp(.05, .28, ten) * cuk; o.Occlusion = lerp(.25, 1, cuk); o.Metallic = ten;
            half3 ort = UNITY_LIGHTMODEL_AMBIENT.rgb; half f = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 3); o.Emission = a * g * _Dolgu * saturate(dot(ort, .33) * 3) * (1 - goz * .7) + a * half3(1, .72, .60) * f * .08 * ten * cuk;
        }
        ENDCG
    }
    Fallback "Standard"
}
