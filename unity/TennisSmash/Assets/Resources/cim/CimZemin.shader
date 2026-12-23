// Çim zemin: tek geçiş, üç doku örneği, güneş gölgesi. Standard yerine: ortam yansıması yok (aşınan yeri pembeye çeken pus oydu).
// Işık Standard'ın mat yüzeyiyle aynı kabul: albedo × (güneş × gölge + ortam).
Shader "TennisSmash/CimZemin"
{
    Properties
    {
        _Tel ("Tel", 2D) = "gray" {}
        _Harita ("Harita", 2D) = "black" {}
        _Cizgi ("Cizgi", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "CimRenk.cginc"
            sampler2D _Tel, _Harita; half _Cizgi;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 ortam : TEXCOORD1; SHADOW_COORDS(2) };
            v2f vert(appdata_base v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.ortam = ShadeSH9(half4(0, 1, 0, 1)); TRANSFER_SHADOW(o); return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 p = float2(i.w.x + 4.115, 11.885 - i.w.z);              // Kit.W'nin tersi
                half4 b = tex2D(_Tel, float2(p.y, p.x) * 0.13 + 0.37); half3 h = tex2D(_Harita, CimHaritaUV(p)).rgb;
                float kenar, yon = CimYon(p.x, (b.r - 0.5) * 0.10, kenar), parlak;
                // Şerit sınırında doku yönü döner; türev sıçrayıp en küçük mip'i seçmesin diye mip elle verilir.
                float2 u = float2(p.x, i.w.z) / CIM_KARO; half4 t = tex2Dgrad(_Tel, float2(u.x, u.y * yon), ddx(u), ddy(u) );
                float3 V = normalize(_WorldSpaceCameraPos - i.w), L = _WorldSpaceLightPos0.xyz;
                float3 a = CimZemin(p, t, b, h, yon * kenar, V, L, _Cizgi, parlak);
                half g = SHADOW_ATTENUATION(i); half3 gunes = _LightColor0.rgb * g;
                return half4(a * (gunes * saturate(L.y) + i.ortam) + float3(0.09, 0.09, 0.04) * parlak * gunes, 1);
            }
            ENDCG
        }
        // Derinlik ve gölge haritası (masaüstünde ekran uzayı gölgesi derinliği buradan okur).
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
