// Aksesuar (2026-12-26, tool/karakter/aksesuar.py). Köşe rengi: r ikinci renk, g üçüncü renk, b metal, a gölge. _MainTex baskı maskesi: R ikinci,
// G üçüncü renk (şapkada top arması, bandanada desen); _KesimN kumaş dokusu (RG normal, B gölge), yalnız metal olmayan yerde.
// Yansıma Skin.shader'daki üç renkli geçiş: sahnede gökyüzü kutusu yok, gözlük ve metal onunla parlar.
Shader "TennisSmash/Aksesuar"
{
    Properties
    {
        _MainTex ("Baski maskesi", 2D) = "black" {}
        _KesimN ("Kumas", 2D) = "bump" {}
        _R1 ("Renk 1", Color) = (1,1,1,1)
        _R2 ("Renk 2", Color) = (0,0,0,1)
        _R3 ("Renk 3", Color) = (.8,.7,.3,1)
        _Dolgu ("Golgede renk", Float) = .13
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off   // şapkanın ve siperliğin içi de görünür (arka açıklık, ürün resmi): iç yüz koyu
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        sampler2D _MainTex, _KesimN; fixed4 _R1, _R2, _R3; half _Dolgu;
        struct Input { float2 b; fixed4 rk; float3 viewDir; float3 worldRefl; INTERNAL_DATA };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.b = v.texcoord.xy; o.rk = v.color; }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            fixed2 m = tex2D(_MainTex, i.b).rg; fixed3 k = tex2D(_KesimN, i.b * 7).rgb; half met = i.rk.b, kum = 1 - saturate(met * 8);
            fixed3 a = lerp(lerp(_R1.rgb, _R2.rgb, max(i.rk.r, m.r)), _R3.rgb, max(i.rk.g, m.g)) * i.rk.a * lerp(1, k.b * 1.08, kum); half2 xy = (k.xy * 2 - 1) * kum * .5; half ic = i.viewDir.z < 0 ? -1 : 1; o.Normal = half3(xy, sqrt(saturate(1 - dot(xy, xy))) * ic); a *= ic < 0 ? .42 : 1;
            half ac = kum * smoothstep(.55, .95, dot(a, fixed3(.333, .333, .333))); a *= 1 - .24 * ac;
            half par = lerp(.16, .80, saturate(met * 1.6)); o.Albedo = a; o.Metallic = met * .85; o.Smoothness = par;
            half3 r = WorldReflectionVector(i, o.Normal); half3 ort = UNITY_LIGHTMODEL_AMBIENT.rgb; half t = r.y;
            half3 cev = t < 0 ? lerp(ort * .9, ort * .35, saturate(-t * 1.6)) : lerp(ort * 1.1, half3(1, .97, .90) * (dot(ort, .33) * 4.2), smoothstep(.05, .75, t));
            half f = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 3); half3 yans = cev * lerp(half3(1, 1, 1) * (.04 + .5 * f) * par * par, a * (.55 + .45 * par) + .10 * f, met);
            o.Emission = a * _Dolgu * (1 + 1.2 * ac) * saturate(dot(ort, .33) * 3) + yans * i.rk.a * (ic < 0 ? .15 : 1) + a * f * .08 * kum;
        }
        ENDCG
    }
    Fallback "Standard"
}
