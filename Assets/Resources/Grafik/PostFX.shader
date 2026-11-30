// Nachbearbeitung für Deutschland – Das Videospiel (eingebaute Render-Pipeline).
// Pass 0: helle Stellen für Bloom, Pass 1: Weichzeichnen beim Skalieren, Pass 2: Zusammensetzen mit Farbkorrektur und Vignette.
Shader "Hidden/Deutschland/PostFX"
{
    Properties
    {
        _MainTex ("Bild", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold;
    float _BloomIntensity;
    float _Exposure;
    float _Contrast;
    float _Saturation;
    float _Warmth;
    float _Vignette;

    float4 FragPrefilter(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        float brightness = max(c.r, max(c.g, c.b));
        float k = saturate((brightness - _Threshold) / max(0.0001, 1.0 - _Threshold));
        return float4(c * k, 1.0);
    }

    float4 FragBlur(v2f_img i) : SV_Target
    {
        float2 o = _MainTex_TexelSize.xy;
        float3 c = tex2D(_MainTex, i.uv + o * float2(-1.0, -1.0)).rgb;
        c += tex2D(_MainTex, i.uv + o * float2(1.0, -1.0)).rgb;
        c += tex2D(_MainTex, i.uv + o * float2(-1.0, 1.0)).rgb;
        c += tex2D(_MainTex, i.uv + o * float2(1.0, 1.0)).rgb;
        return float4(c * 0.25, 1.0);
    }

    float4 FragFinal(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_BloomTex, i.uv).rgb * _BloomIntensity;
        c *= _Exposure;
        c.r *= 1.0 + _Warmth * 0.12;
        c.b *= 1.0 - _Warmth * 0.12;
        float l = dot(c, float3(0.2126, 0.7152, 0.0722));
        c = lerp(float3(l, l, l), c, _Saturation);
        c = (c - 0.5) * _Contrast + 0.5;
        float2 d = i.uv - 0.5;
        c *= saturate(1.0 - dot(d, d) * _Vignette * 2.0);
        return float4(saturate(c), 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragPrefilter
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragBlur
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragFinal
            ENDCG
        }
    }
    Fallback Off
}
