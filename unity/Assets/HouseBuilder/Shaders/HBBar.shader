// The whole bar in one draw. Every vertex knows its item; place and state of each item come in as two arrays, so
// moving, growing and fading cost nothing but those numbers.
// _Hud 1: laid straight onto the picture of the camera that draws it, so it cannot lag behind the view, in first
// or third person. _Hud 0: an ordinary object in the room, right for both eyes. Never in mirrors or hand cameras.
Shader "House Builder/Bar"
{
    Properties
    {
        _Pics ("Pictures", 2D) = "black" {}
        _Font ("Letters", 2D) = "black" {}
        _FontSpread ("Letter edge, texels", Float) = 10
        _Plate ("Plate", Color) = (0.075, 0.1, 0.135, 0.92)
        _Accent ("Chosen", Color) = (0.05, 0.56, 0.6, 0.97)
        _Danger ("Chosen, deletes", Color) = (0.78, 0.17, 0.13, 0.97)
        _Warn ("Asks", Color) = (0.86, 0.5, 0.05, 0.98)
        _Hud ("Fixed to the view", Float) = 1
        _Fit ("Widest row, units", Float) = 1280
        _Fade ("Fade", Range(0, 1)) = 1
        _Tip ("Line: far end, and the near end's height", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #define ITEMS 136 // HBBar.ARRAY
            sampler2D _Pics, _Font;
            float4 _Font_TexelSize;
            float _FontSpread, _Hud, _Fit, _Fade;
            float4 _Plate, _Accent, _Danger, _Warn, _Tip;
            float4 _Place[ITEMS]; // x, y, scale, alpha
            // Four items to a vector, for the 256 vectors of an older Quest. Each number holds tone (0 accent, 1 danger, 2 asks,
            // 3 stands at the right edge of the view) + 4 x state + 8 x chosen (0..255) + 2048 x pointed at (0..255).
            float4 _Look[ITEMS / 4];
            float4 Look (int i)
            {
                float4 four = _Look[i / 4];
                int part = i % 4;
                float n = part == 0 ? four.x : part == 1 ? four.y : part == 2 ? four.z : four.w;
                float hover = floor(n / 2048.0 + 0.0001); n -= hover * 2048.0;
                float chosen = floor(n / 8.0 + 0.0001); n -= chosen * 8.0;
                float state = floor(n / 4.0 + 0.0001);
                return float4(chosen / 255.0, hover / 255.0, floor(n - state * 4.0 + 0.5), state); // chosen, pointed at, tone, state
            }
            float _VRChatMirrorMode, _VRChatCameraMode;

            struct appdata
            {
                float4 vertex : POSITION;  // x, y in units about the item's middle, z = part: 0 plate, 1 picture, 2 letter, 3 key cap or lamp, 4 the line of the tap menu
                float4 color : COLOR;
                float2 uv : TEXCOORD0;     // picture or letter; for plates the place in units
                float2 item : TEXCOORD1;   // item number, when to show: 0 always, 1 desktop, 2 VR, 3 state on, 4 state off
                float2 half2 : TEXCOORD2;  // plates: half width and height
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 col : COLOR0;
                float2 uv : TEXCOORD0;
                float3 box : TEXCOORD1;    // half width, half height, part
                float4 look : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.item.x + 0.5);
                float4 p = _Place[i];
                o.look = Look(i);
                float when = v.item.y;
                bool show = p.w > 0.004 && _VRChatMirrorMode < 0.5 && (_VRChatCameraMode < 0.5 || _VRChatCameraMode > 2.5);
                if (when > 0.5) show = show && (when < 1.5 ? _Hud > 0.5 : when < 2.5 ? _Hud < 0.5 : when < 3.5 ? o.look.w > 0.5 : o.look.w < 0.5);
                float2 at = v.vertex.xy * p.z;
                if (_Hud > 0.5)
                {
                    float aspect = _ScreenParams.x / _ScreenParams.y;
                    float unit = 2.0 / 1080.0 * min(1.0, aspect * 1080.0 / _Fit);
                    float right = aspect / unit;
                    if (o.look.z > 2.5) p.xy = float2(min(right - 180, 830), right > 950 ? p.y : p.y + 206); // beside the bar, or above it when the picture is narrow
                    at += p.xy;
                    o.pos = float4(at.x * unit / aspect, (at.y * unit - 1.0) * _ProjectionParams.x, 0.5, 1);
                }
                else if (v.vertex.z > 3.5) o.pos = UnityObjectToClipPos(float4(lerp(float3(0, _Tip.w, 0), _Tip.xyz, v.uv.y) + float3(v.vertex.x, 0, 0), 1));
                else o.pos = UnityObjectToClipPos(float4(p.xy + at, -9.0 * max(o.look.x, o.look.y * 0.6), 1)); // chosen and pointed-at tiles stand a little nearer
                if (!show) o.pos = float4(2, 2, 2, 1);
                o.col = v.color; o.col.a *= p.w * _Fade;
                o.uv = v.uv;
                o.box = float3(v.half2, v.vertex.z);
                return o;
            }

            float Box (float2 p, float2 h, float r) { float2 q = abs(p) - h + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }

            float4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float part = i.box.z;
                float4 pic = tex2D(_Pics, i.uv);
                float letter = tex2D(_Font, i.uv).a;
                float px = max(max(fwidth(i.uv.x), fwidth(i.uv.y)), 1e-5);
                float4 c;
                if (part > 3.5) c = float4(1, 1, 1, 1);
                else if (part < 0.5)
                {
                    float d = Box(i.uv, i.box.xy, 13);
                    float4 on = i.look.z < 0.5 ? _Accent : i.look.z < 1.5 ? _Danger : _Warn;
                    if (i.look.z > 1.5) on.rgb *= 0.85 + 0.15 * sin(_Time.y * 7);
                    c = lerp(_Plate, on, i.look.x);
                    c.rgb *= 1 + 0.25 * i.uv.y / i.box.y;                                          // a little light from above
                    float rim = 1 - saturate((abs(d + 1) - 0.6) / px + 0.5);
                    c = lerp(c, float4(1, 1, 1, 1), rim * lerp(0.13, 0.5, i.look.x));
                    float ring = 1 - saturate((abs(d + 2) - 2) / px + 0.5);
                    c = lerp(c, float4(1, 1, 1, 1), ring * i.look.y);
                    float inside = saturate(0.5 - d / px);
                    float shadow = saturate(1 - max(d, 0) / 9); shadow *= shadow * 0.3;
                    c = lerp(float4(0, 0, 0, shadow), c, inside);
                }
                else if (part < 1.5) c = pic;
                else if (part < 2.5)
                {
                    float w = clamp(px * _Font_TexelSize.z / _FontSpread * 0.6, 0.02, 0.3);
                    c = float4(1, 1, 1, smoothstep(0.45 - w, 0.45 + w, letter));                    // a touch bolder than drawn
                }
                else { float2 h = i.box.x < 0.5 ? 4.5 : i.box.xy; c = float4(1, 1, 1, saturate(0.5 - Box(i.uv, h, min(5, h.y)) / px)); } // no size given: a dot
                return c * i.col;
            }
            ENDCG
        }
    }
}
