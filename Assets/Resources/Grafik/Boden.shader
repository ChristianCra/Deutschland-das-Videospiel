Shader "Deutschland/Boden"
{
    Properties
    {
        _Color ("Farbe", Color) = (1,1,1,1)
        _Surface ("Oberfläche", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert
        #pragma target 3.0

        fixed4 _Color;
        half _Surface;

        struct Input
        {
            float3 worldPos;
            fixed4 color : COLOR;
        };

        float hash(float2 p)
        {
            p = frac(p * float2(0.1031, 0.1173));
            p += dot(p, p.yx + 19.19);
            return frac((p.x + p.y) * p.x);
        }

        float noise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                        lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
        }

        float detail(float2 p)
        {
            float width = max(length(ddx(p)), length(ddy(p)));
            return (noise(p) - 0.5) * (1.0 - smoothstep(0.4, 1.4, width));
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 p = IN.worldPos.xz;
            fixed3 tint = _Color.rgb;
            float variation = detail(p * 21.0) * 0.20 + detail(p * 4.7) * 0.16;

            if (_Surface < 0.5)
            {
                tint *= IN.color.rgb;
                variation += detail(p * 0.55) * 0.18 + detail(p * 0.08) * 0.18;
            }
            else if (_Surface < 1.5)
            {
                float2 tile = p / float2(0.55, 0.36);
                tile.x += fmod(abs(floor(tile.y)), 2.0) * 0.5;
                float2 f = frac(tile);
                float2 edge = min(f, 1.0 - f);
                float2 aa = clamp(fwidth(tile), 0.003, 0.2);
                float seam = 1.0 - smoothstep(0.018, 0.018 + aa.x, edge.x) *
                                   smoothstep(0.026, 0.026 + aa.y, edge.y);
                float visible = 1.0 - smoothstep(0.13, 0.5, max(aa.x, aa.y) + length(fwidth(p)) * 0.7);
                variation += visible * ((hash(floor(tile)) - 0.5) * 0.20 - seam * 0.24);
            }

            o.Albedo = tint * (1.0 + variation);
        }
        ENDCG
    }

    FallBack "Diffuse"
}
