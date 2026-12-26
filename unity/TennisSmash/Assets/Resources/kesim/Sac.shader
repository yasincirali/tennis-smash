// Saç (2026-12-26, tool/karakter/sac.py). Tek renk (saç rengi) + tel dokusu: _KesimN RG normal, B gölge, A tel gürültüsü. Köşe rengi:
// r gölge (kökte koyu), g tutamın tonu, b yoğunluk (saç çizgisinde 0'a iner: teller tene karışır), a saç mı toka mı.
// Parlaklık tel yönünde uzar (Kajiya-Kay, iki şerit): normal değil, teğet okunur. Işık diffuse yarım sarar.
Shader "TennisSmash/Sac"
{
    Properties
    {
        _KesimN ("Tel", 2D) = "bump" {}
        _Color ("Sac", Color) = (.36,.2,.12,1)
        _Ten ("Ten", Color) = (.85,.6,.42,1)
        _Toka ("Toka", Color) = (.06,.23,.16,1)
        _Dolgu ("Golgede renk", Float) = .15
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        CGPROGRAM
        #pragma surface surf Sac vertex:vert addshadow nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        sampler2D _KesimN; fixed4 _Color, _Ten, _Toka; half _Dolgu;
        struct Input { float2 b; fixed4 rk; float3 viewDir; half3 tel; };
        struct SacCikis { fixed3 Albedo; half3 Normal; half3 Emission; half Specular; fixed Gloss; fixed Alpha; half Kay; half Sac; half Gol; half3 Tel; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.b = v.texcoord.xy; o.rk = v.color; half3 n = UnityObjectToWorldNormal(v.normal), t = UnityObjectToWorldDir(v.tangent.xyz); o.tel = cross(n, t) * v.tangent.w * unity_WorldTransformParams.w; }
        half Serit(half3 t, half3 h, half us) { half th = dot(t, h); half sn = sqrt(saturate(1 - th * th)); return smoothstep(-1, 0, th) * pow(sn, us); }
        half4 LightingSac(SacCikis s, half3 isik, half3 bakis, half atten)
        {
            half3 tel = normalize(s.Tel); half nl = dot(s.Normal, isik); half dif = saturate(nl * .75 + .25); half3 t = normalize(tel + s.Normal * (s.Kay - .12)), t2 = normalize(tel + s.Normal * (s.Kay + .10)), h = normalize(isik + bakis);
            half a = Serit(t, h, 90) * .22, b = Serit(t2, h, 22) * .55; half g = saturate(nl * 1.6 + .2) * s.Sac * s.Gol; half4 c;
            c.rgb = (s.Albedo * dif + (half3(1, .95, .88) * a + s.Albedo * 1.6 * b) * g) * _LightColor0.rgb * atten; c.a = 1; return c;
        }
        void surf(Input i, inout SacCikis o)
        {
            fixed4 n = tex2D(_KesimN, i.b); half k = smoothstep(-.12, .25, i.rk.b * 1.9 - n.a); clip(i.rk.b < .58 ? k - .5 : 1); half2 xy = (n.xy * 2 - 1) * lerp(.35, .9, i.rk.a); o.Normal = normalize(half3(xy, 1));
            half g = i.rk.r * n.b; fixed3 sac = _Color.rgb * lerp(.80, 1.28, i.rk.g) * lerp(.35, 1.12, g); fixed3 a = lerp(_Ten.rgb * .92, sac, k); a = lerp(_Toka.rgb * lerp(.7, 1.05, i.rk.r), a, i.rk.a);
            o.Albedo = a; o.Kay = (n.a - .5) * .5; o.Sac = k * i.rk.a; o.Gol = g; o.Tel = i.tel; o.Specular = 0; o.Gloss = 0; half3 ort = UNITY_LIGHTMODEL_AMBIENT.rgb; half f = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 3); o.Emission = a * (_Dolgu * saturate(dot(ort, .33) * 3) + f * .10); o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Standard"
}
