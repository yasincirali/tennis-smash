// Skin baskısı (2026-12-26, Core/Skin.cs): Standard ışığı + metal yaldız, kor ışıması, kumaş kenar parıltısı. Tek anahtar kelime yok (shader
// varyantı bir tane): malzeme koddan kurulduğu için Standard'ın metal/ışıma varyantları derlemede budanabilirdi, burada budanacak bir şey yok.
// Yansıma: sahnede gökyüzü kutusu yok, Standard'da metal simsiyah kalırdı; yansıma yönünden üç renkli geçiş okunur (tavan, ufuk, zemin).
// _Yeni: Blender kesimi (SporcuView.Kesim.cs); normal ve gölge tek dokudan, uv0'da.
// _BaskiUv: baskının açılımı (0 = uv0 raket ve bant, 1 = uv1 ayakkabı, 2 = uv3 kalıp: forma ve şort). _DetayUv: gri detayın açılımı (0 ya da 1).
Shader "TennisSmash/Skin"
{
    Properties
    {
        _MainTex ("Baski", 2D) = "white" {}
        _Maske ("Maske (R metal, G isima, B parlaklik)", 2D) = "black" {}
        _Color ("Renk", Color) = (1,1,1,1)
        _DetailAlbedoMap ("Detay", 2D) = "gray" {}
        _DetailNormalMap ("Kivrim", 2D) = "bump" {}
        _DetayK ("Detay carpani", Float) = 2
        _BaskiUv ("Baski acilimi", Float) = 0
        _DetayUv ("Detay acilimi", Float) = 1
        _Glossiness ("Taban parlaklik", Float) = .18
        _Isi ("Isima", Float) = 1
        _Kenar ("Kenar pariltisi", Float) = .10
        _Dolgu ("Golgede renk", Float) = .13
        _KesimN ("Kesim: RG normal, B golge", 2D) = "bump" {}
        _Yeni ("Blender kesimi", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        sampler2D _MainTex, _Maske, _DetailAlbedoMap, _DetailNormalMap, _KesimN; fixed4 _Color; half _Yeni, _DetayK, _BaskiUv, _DetayUv, _Glossiness, _Isi, _Kenar, _Dolgu;
        struct Input { float2 b; float2 d; float3 viewDir; float3 worldRefl; INTERNAL_DATA };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.b = _BaskiUv < .5 ? v.texcoord.xy : _BaskiUv < 1.5 ? v.texcoord1.xy : v.texcoord2.xy;
            o.d = _DetayUv < .5 ? v.texcoord.xy : v.texcoord1.xy;
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, i.b); fixed3 a = c.rgb * lerp(fixed3(1, 1, 1), _Color.rgb, c.a); half3 m = tex2D(_Maske, i.b).rgb; half det, ac = 0;   // alfa: seçilen rengin boyadığı yer (temel ayakkabıda yalnız saya)
            if (_Yeni > .5) { fixed3 k = tex2D(_KesimN, i.d).rgb; half2 xy = k.xy * 2 - 1; o.Normal = half3(xy, sqrt(saturate(1 - dot(xy, xy)))); det = k.b * 1.12; }   // tool/skin/doku.py
            else { det = tex2D(_DetailAlbedoMap, i.d).r * _DetayK; o.Normal = UnpackNormal(tex2D(_DetailNormalMap, i.d)); }
            if (_Yeni > .5) { ac = smoothstep(.55, .95, dot(a.rgb, half3(.333, .333, .333))); a.rgb *= 1 - .27 * ac; }   // beyaz kumaş sahne ışığında patlıyordu: kıvrımı ışıkla görünsün, gölgesi leke gibi durmasın (r285, r290)
            half par = max(_Glossiness, m.b * .92); o.Albedo = a * det; o.Metallic = m.r * .85; o.Smoothness = par;
            // yansıma: zemin → ufuk → tavan; ortam ışığıyla ölçeklenir (gece kortunda parlamaz)
            half3 r = WorldReflectionVector(i, o.Normal); half3 ort = UNITY_LIGHTMODEL_AMBIENT.rgb; half t = r.y;
            half3 cev = t < 0 ? lerp(ort * .9, ort * .35, saturate(-t * 1.6)) : lerp(ort * 1.1, half3(1, .97, .90) * (dot(ort, .33) * 4.2), smoothstep(.05, .75, t));
            half f = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 3);
            half3 yans = cev * lerp(half3(1, 1, 1) * (.04 + .5 * f) * par * par, a * (.55 + .45 * par), m.r);
            // maçta sırt güneşe dönük değil: baskının rengi gölgede de okunsun diye küçük dolgu (iki oyuncuda aynı; ortam ışığıyla ölçekli)
            o.Emission = a * det * _Dolgu * (1 + 1.2 * ac) * saturate(dot(ort, .33) * 3) + yans * det + a * m.g * _Isi + a * f * _Kenar * (1 - m.r);
        }
        ENDCG
    }
    Fallback "Standard"
}
