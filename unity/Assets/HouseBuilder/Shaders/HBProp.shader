// Everything with a shape of its own: one mesh a piece, all colours from one small palette. The second UV
// holds the palette column, the vertex colour a little darkening towards the bottom of each part.
// Palette alpha is glow. The same shader draws the see-through looks (x-ray, ghosts) with other settings.
Shader "House Builder/Prop"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Palette", 2D) = "white" {}
        _Tint ("Tint, alpha how much", Color) = (1, 1, 1, 0)
        _Alpha ("Opacity", Range(0, 1)) = 1
        _Stripes ("Stripes", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 0
        _ZWrite ("Depth write", Float) = 1
        _Offset ("Depth offset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Blend [_Src] [_Dst]
            ZWrite [_ZWrite]
            Offset [_Offset], [_Offset]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "HBShade.cginc"
            sampler2D _Palette;
            fixed4 _Tint;
            fixed _Alpha, _Stripes;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed3 col : COLOR0; float stripe : TEXCOORD0; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                fixed4 p = tex2Dlod(_Palette, float4(v.uv1.x, 0.5, 0, 0));
                p.rgb = lerp(p.rgb, _Tint.rgb, _Tint.a);
                o.col = p.rgb * lerp(HBLight(UnityObjectToWorldNormal(v.normal)) * v.color.r, 1, p.a);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.stripe = (w.x + w.y + w.z) * 5;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 c = fixed4(i.col, _Alpha);
                c.rgb *= 1 - _Stripes * step(0.5, frac(i.stripe));
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
