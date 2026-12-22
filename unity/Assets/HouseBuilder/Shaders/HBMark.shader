// Outline of one box: bright edges of even thickness whatever the size, a faint fill, stripes for "bad".
// Put on a unit cube. The edges get no thinner than about two pixels far away.
Shader "House Builder/Mark"
{
    Properties
    {
        _Color ("Edges", Color) = (1, 1, 1, 1)
        _Fill ("Fill", Range(0, 1)) = 0.12
        _Edge ("Edge, metres", Float) = 0.02
        _Stripes ("Stripes", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Color;
            fixed _Fill, _Stripes;
            float _Edge;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 to : TEXCOORD0; float3 room : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 size = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
                o.to = v.vertex.xyz * size; // metres from the middle
                o.room = size * 0.5 + abs(v.normal) * 100; // only the two directions across this face count
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = i.room - abs(i.to);
                float rim = min(d.x, min(d.y, d.z)), px = length(fwidth(i.to));
                half edge = 1 - smoothstep(_Edge, _Edge + px, rim - px);
                half stripe = _Stripes * step(0.5, frac((i.to.x + i.to.y + i.to.z) * 4)) * 0.45;
                return fixed4(_Color.rgb, _Color.a * max(edge, _Fill + stripe));
            }
            ENDCG
        }
    }
}
