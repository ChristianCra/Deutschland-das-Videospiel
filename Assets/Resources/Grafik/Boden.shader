Shader "Deutschland/Boden"
{
    Properties
    {
        _Color ("Farbe", Color) = (1,1,1,1)
        _Surface ("Oberfläche", Float) = 0
        _Rasen ("Nahes Gras", Float) = 0
        _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert addshadow
        #pragma target 3.0

        fixed4 _Color;
        half _Surface;
        half _Rasen;
        float4 _GrasFrei[32];

        struct Input
        {
            float3 worldPos;
            fixed4 color : COLOR;
        };

        // Nahes Gras: texcoord ist der Abstand zur Wurzel. In der Ferne und an Questobjekten sinkt es ein.
        void vert(inout appdata_full v)
        {
            if (_Rasen < 0.5) return;
            float3 offset = v.texcoord.xyz;
            float3 root = v.vertex.xyz - offset;
            float size = 1.0 - smoothstep(30.0, 42.0, distance(root, _WorldSpaceCameraPos));
            for (int i = 0; i < 32; i++)
                if (_GrasFrei[i].w > 0.0)
                    size = min(size, max(0.12, smoothstep(0.5, 1.0, distance(root.xz, _GrasFrei[i].xz) / _GrasFrei[i].w)));
            v.vertex.xyz = root + offset * size;
            if (_Surface > 2.5)
                v.vertex.xz += offset.y * size * 0.22 * sin(_Time.y * 1.7 + root.x * 0.45 + root.z * 0.3);
        }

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

            else if (_Surface > 2.5)
            {
                tint *= IN.color.rgb;
                variation = detail(p * 0.55) * 0.18 + detail(p * 0.08) * 0.18;
            }

            o.Albedo = tint * (1.0 + variation);
        }
        ENDCG
    }

    FallBack "Diffuse"
}
