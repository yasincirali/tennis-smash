// Yakın plandaki çim telleri (Game/CimTel.cs): tel başına bir üçgen, yeri dünyaya sabit. Köşe: xz telin dibi, y telin boyunca 0 (dip) ya da
// 1 (uç); uv.x eninde −1..1, uv.y telin rastgelesi. Aşınan yerde tel kısalır ve sararır, toprakta kaybolur; çizginin üstünde beyaz.
// Zeminle aynı renk işlevi: tel bittiği yerde zemin dokusu kaldığı yerden sürer.
Shader "TennisSmash/CimTel"
{
    Properties
    {
        _Harita ("Harita", 2D) = "black" {}
        _Merkez ("Merkez", Vector) = (0, 0, 2, 3)
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "CimRenk.cginc"
    #include "CimTel.cginc"
    sampler2D _Harita; float4 _Merkez;
    float3 Yer(appdata_base v, out float3 h, out float yatis, out float boy)
    {
        float3 w = mul(unity_ObjectToWorld, float4(v.vertex.x, 0, v.vertex.z, 1)).xyz; float2 p = float2(w.x + 4.115, 11.885 - w.z);
        h = tex2Dlod(_Harita, float4(CimHaritaUV(p), 0, 0)).rgb;
        return CimTelYer(w, p, v.vertex.y, v.texcoord.xy, h, _Merkez, _WorldSpaceCameraPos, yatis, boy);
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            struct v2f { float4 pos : SV_POSITION; half3 renk : TEXCOORD0; half3 gunes : TEXCOORD1; SHADOW_COORDS(2) };
            v2f vert(appdata_base v)
            {
                v2f o; float3 h; float yatis, boy, parlak; float3 w = Yer(v, h, yatis, boy);
                float3 a = CimTelRenk(float2(w.x + 4.115, 11.885 - w.z), v.vertex.y, v.texcoord.y, h, yatis, normalize(_WorldSpaceCameraPos - w), _WorldSpaceLightPos0.xyz, parlak);
                v.vertex = mul(unity_WorldToObject, float4(w, 1)); o.pos = UnityObjectToClipPos(v.vertex);
                o.renk = a * ShadeSH9(half4(0, 1, 0, 1)); o.gunes = (a * saturate(_WorldSpaceLightPos0.y) + float3(0.09, 0.09, 0.04) * parlak * v.vertex.y) * _LightColor0.rgb;
                TRANSFER_SHADOW(o); return o;
            }
            half4 frag(v2f i) : SV_Target { return half4(i.renk + i.gunes * SHADOW_ATTENUATION(i), 1); }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v)
            {
                v2f o; float3 h; float yatis, boy; v.vertex = mul(unity_WorldToObject, float4(Yer(v, h, yatis, boy), 1)); v.normal = float3(0, 1, 0);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
