// Comic-Konturlinie für Fahrzeuge (eingebaute Render-Pipeline).
// Inverted Hull: das Mesh wird entlang der Normalen aufgebläht und nur die Rückseiten werden gezeichnet,
// so bleibt um das Modell ein dunkler Rand stehen. Breite in Metern, Farbe fest.
Shader "Hidden/Deutschland/Kontur"
{
    Properties
    {
        _Color ("Farbe", Color) = (0.09, 0.07, 0.11, 1)
        _Width ("Breite", Float) = 0.022
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Kontur"
            Cull Front
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Width;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                UNITY_FOG_COORDS(0)
            };

            v2f vert (appdata v)
            {
                v2f o;
                // In der Ferne etwas dicker, damit die Linie nicht verschwindet.
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float dist = distance(world, _WorldSpaceCameraPos);
                float width = _Width * clamp(dist / 12.0, 1.0, 3.0);
                v.vertex.xyz += normalize(v.normal) * width;
                o.pos = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = _Color;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
