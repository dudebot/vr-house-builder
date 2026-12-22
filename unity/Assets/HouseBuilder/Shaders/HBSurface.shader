// Walls and floors. A wall has two looks: boards outside, on the +x side of its box and its ends, plain paint
// inside. A floor has planks on top and is a plain ceiling below. The lines are in world metres and fade out
// before they get thinner than a pixel, so nothing shimmers.
Shader "House Builder/Surface"
{
    Properties
    {
        _Color ("Outside, or planks", Color) = (1, 1, 1, 1)
        _Inside ("Inside, or ceiling", Color) = (1, 1, 1, 1)
        [Toggle] _Floor ("Floor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local _FLOOR_ON
            #include "UnityCG.cginc"
            #include "HBShade.cginc"
            fixed4 _Color, _Inside;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR0; float3 at : TEXCOORD0; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = mul(unity_ObjectToWorld, v.vertex).xyz;
                #if _FLOOR_ON
                    fixed pattern = v.normal.y > 0.5;
                #else
                    fixed pattern = v.normal.x > -0.5 && abs(v.normal.y) < 0.5;
                #endif
                o.col = fixed4(lerp(_Inside.rgb, _Color.rgb, pattern) * HBLight(UnityObjectToWorldNormal(v.normal)), pattern);
                #if _FLOOR_ON
                    if (v.normal.y < -0.5) o.col.rgb = _Inside.rgb * 0.88; // a ceiling gets the light of the room
                #endif
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 c = fixed4(i.col.rgb, 1);
                #if _FLOOR_ON
                    float board = i.at.z / 0.16, row = floor(board), edge = frac(board);
                    float along = i.at.x / 1.8 + frac(row * 0.387), plank = floor(along);
                    half tone = frac(sin(row * 12.99 + plank * 78.2) * 43.7);
                    half px = saturate(fwidth(i.at.z) / 0.08), qx = saturate(fwidth(i.at.x) / 0.03);
                    half gap = max((1 - px) * step(edge, 0.03), (1 - qx) * step(frac(along), 0.003));
                    c.rgb *= 1 - i.col.a * ((0.16 * tone - 0.05) * (1 - px * 0.6) + 0.35 * gap);
                #else
                    float lap = i.at.y / 0.18;
                    half px = saturate(fwidth(lap) * 2), up = frac(lap);
                    c.rgb *= 1 - i.col.a * (1 - px) * (0.10 * (1 - up) + 0.25 * step(0.93, up));
                #endif
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
