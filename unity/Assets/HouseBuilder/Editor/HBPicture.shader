// Editor only: draws the little pictures on the bar's tiles. Strong flat shading, so shapes read at 50 pixels.
Shader "Hidden/House Builder/Picture"
{
    Properties { _Color ("Colour", Color) = (1, 1, 1, 1) _Glow ("Glow", Float) = 0 }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color; float _Glow;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float s = 0.24 + 0.72 * saturate(n.y) + 0.5 * saturate(n.x) + 0.2 * saturate(-n.z);
                return float4(_Color.rgb * lerp(min(s, 1), 1, _Glow), 1);
            }
            ENDCG
        }
    }
}
