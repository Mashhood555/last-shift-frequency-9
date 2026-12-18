// The view from the watchtower: storm sky, layered ridges and tiered pines with
// mist drifting between them, warning beacons on the far ridge, and heavy rain on
// the pane. StormLightning drives _Flash. Drawn on a single quad; depth comes from
// shifting each layer by the view angle.
Shader "LastShift/StormWindow"
{
    Properties
    {
        _SkyTop ("Sky Top", Color) = (0.02, 0.035, 0.07, 1)
        _SkyHorizon ("Sky Horizon", Color) = (0.17, 0.25, 0.36, 1)
        _FarRidge ("Far Ridge", Color) = (0.065, 0.11, 0.17, 1)
        _MidRidge ("Middle Pines", Color) = (0.035, 0.085, 0.095, 1)
        _NearRidge ("Near Pines", Color) = (0.018, 0.055, 0.050, 1)
        _Pines ("Foreground Pines", Color) = (0.004, 0.012, 0.012, 1)
        _MistColor ("Mist", Color) = (0.20, 0.29, 0.37, 1)
        _BeaconRed ("Tower Beacon", Color) = (1, 0.16, 0.08, 1)
        _BeaconAmber ("Dam Beacon", Color) = (1, 0.62, 0.16, 1)
        _RainColor ("Rain", Color) = (0.45, 0.6, 0.8, 1)
        _Aspect ("Width / Height", Float) = 2.5
        _PaneHeight ("Pane Height (m)", Float) = 1.08
        _Flash ("Lightning", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTop, _SkyHorizon, _FarRidge, _MidRidge, _NearRidge, _Pines;
                half4 _MistColor, _BeaconRed, _BeaconAmber, _RainColor;
                float _Aspect;
                float _PaneHeight;
                float _Flash;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Ridge(float x, float base, float height, float scale, float seed)
            {
                float n = Noise(float2(x * scale, seed)) * 0.65
                        + Noise(float2(x * scale * 2.7, seed + 3.1)) * 0.25
                        + Noise(float2(x * scale * 7.3, seed + 7.9)) * 0.10;
                return base + height * n;
            }

            // Coverage of one pine: stacked boughs that are wide at the bottom of
            // each tier and pinch in toward the next.
            float Pine(float2 d, float height, float width, float tiers, float soft)
            {
                float h = d.y / height;
                float tier = frac(h * tiers);
                float half_ = width * (1.0 - h) * (1.0 - 0.6 * tier) + 0.004 * step(h, 0.96);
                return smoothstep(-soft, soft, half_ - abs(d.x)) * step(h, 1.0);
            }

            // A wooded slope: ground under "base" with a row of pines standing on it.
            float Forest(float2 p, float spacing, float minHeight, float varHeight,
                         float base, float relief, float seed, float sway, float soft)
            {
                float ground = base + relief * Noise(float2(p.x * 1.7, seed));
                float cover = step(p.y, ground);
                float cell = floor(p.x / spacing);

                for (int i = -1; i <= 1; i++)
                {
                    float id = cell + i;
                    float r = Hash(float2(id, seed));
                    float centre = (id + 0.5 + (Hash(float2(id, seed + 5.0)) - 0.5) * 0.6) * spacing;
                    float foot = base + relief * Noise(float2(centre * 1.7, seed)) - 0.03;
                    float height = minHeight + varHeight * r;
                    float2 d = float2(p.x - centre, p.y - foot);
                    float up = saturate(d.y / height);
                    d.x -= sway * up * up * (sin(_Time.y * (1.1 + r) + id) + 0.5 * sin(_Time.y * 2.7 + r * 9.0));
                    cover = max(cover, Pine(d, height, spacing * 0.75, 4.0 + floor(r * 3.0), soft));
                }

                return cover;
            }

            float Mist(float2 p, float level, float thickness, float speed, float seed)
            {
                float n = Noise(float2(p.x * 2.1 - _Time.y * speed, p.y * 7.0 + seed)) * 0.65
                        + Noise(float2(p.x * 5.3 - _Time.y * speed * 1.7, p.y * 15.0 + seed)) * 0.35;
                float band = 1.0 - saturate(abs(p.y - level - (n - 0.5) * 0.1) / thickness);
                return band * smoothstep(0.25, 0.8, n);
            }

            float Box(float2 d, float2 halfSize)
            {
                float2 q = abs(d) - halfSize;
                return step(max(q.x, q.y), 0.0);
            }

            // A small lookout on stilts, standing on the far ridge.
            float Tower(float2 d)
            {
                float legs = Box(d - float2(-0.022 + d.y * 0.12, 0.04), float2(0.004, 0.06))
                           + Box(d - float2(0.022 - d.y * 0.12, 0.04), float2(0.004, 0.06))
                           + Box(d - float2(0.0, 0.045), float2(0.018, 0.003));
                float cabin = Box(d - float2(0.0, 0.112), float2(0.032, 0.018))
                            + Box(d - float2(0.0, 0.134), float2(0.042, 0.005))
                            + Box(d - float2(0.0, 0.152), float2(0.002, 0.016));
                return saturate(legs + cabin);
            }

            // Slow swell, never a hard strobe.
            float Pulse(float offset)
            {
                float s = 0.5 + 0.5 * sin(_Time.y * 2.4 + offset);
                return 0.2 + 0.8 * s * s * s;
            }

            half3 Glow(float2 d, half3 colour, float strength)
            {
                float r = length(d);
                return colour * strength * (exp(-r * r * 9000.0) * 1.6 + exp(-r * 26.0) * 0.35);
            }

            // One sheet of falling rain: thin slanted streaks in random columns.
            float Streaks(float2 uv, float columns, float speed, float len)
            {
                float2 p = float2((uv.x + uv.y * 0.2) * columns, uv.y);
                float column = floor(p.x);
                float offset = Hash(float2(column, columns));
                float y = frac(p.y * (1.0 / len) * 0.25 + _Time.y * speed * (0.8 + 0.4 * offset) + offset);
                float tail = smoothstep(0.55, 1.0, y) * step(y, 0.995);
                float thin = 1.0 - smoothstep(0.03, 0.18, abs(frac(p.x) - 0.5));
                return tail * thin * step(0.2, Hash(float2(column, 9.0)));
            }

            // Droplets that stick to the pane, then slide down leaving a wet trail.
            float Runners(float2 uv)
            {
                float column = floor(uv.x * 17.0);
                float seed = Hash(float2(column, 17.0));
                float t = frac(_Time.y * (0.05 + 0.09 * seed) + seed * 7.0);
                float headY = 1.05 - 1.2 * t * t;
                float wobble = 0.12 * sin(uv.y * 26.0 + seed * 40.0);
                float dx = (frac(uv.x * 17.0) - 0.5 - wobble) / 17.0;
                float head = 1.0 - smoothstep(0.004, 0.012, length(float2(dx, uv.y - headY)));
                float trail = (1.0 - smoothstep(0.001, 0.004, abs(dx)))
                            * step(headY, uv.y) * (1.0 - smoothstep(0.0, 0.35, uv.y - headY));
                return (head + trail * 0.45) * step(0.2, seed);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = float2(input.uv.x * _Aspect, input.uv.y);
                float soft = max(fwidth(p.y), 0.001);

                // How far a layer one metre behind the glass appears to shift.
                float3 ray = input.positionWS - GetCameraPositionWS();
                float2 shift = ray.xy / max(ray.z, 0.1) / _PaneHeight;

                float cloud = Noise(p * float2(1.6, 3.5) + float2(_Time.y * 0.07, 0.0)) * 0.65
                            + Noise(p * float2(4.0, 8.0) + float2(_Time.y * 0.15, 3.0)) * 0.35;
                half3 col = lerp(_SkyHorizon.rgb, _SkyTop.rgb, smoothstep(0.4, 1.0, p.y));
                col *= 0.55 + 0.9 * cloud;
                col += _Flash * half3(0.55, 0.68, 0.95) * (0.35 + cloud * cloud * 1.4);

                // Far ridge, with the lookout tower and the dam on it.
                float2 q = p + shift * 0.35;
                const float towerX = 2.02;
                const float damX = 0.42;
                float ridge = Ridge(q.x, 0.36, 0.34, 1.9, 1.0);
                float towerFoot = Ridge(towerX, 0.36, 0.34, 1.9, 1.0) - 0.02;
                float solid = max(step(q.y, ridge), Tower(q - float2(towerX, towerFoot)));
                solid = max(solid, Box(q - float2(damX, 0.50), float2(0.17, 0.028)));
                col = lerp(col, _FarRidge.rgb + _Flash * 0.10, solid);

                col = lerp(col, _MistColor.rgb + _Flash * 0.25, Mist(q, 0.45, 0.12, 0.05, 2.0) * 0.6);

                col += Glow(q - float2(towerX, towerFoot + 0.17), _BeaconRed.rgb, Pulse(0.0));
                col += Glow(q - float2(damX - 0.12, 0.535), _BeaconAmber.rgb, Pulse(2.0) * 0.8);
                col += Glow(q - float2(damX + 0.12, 0.535), _BeaconAmber.rgb, Pulse(2.0) * 0.8);

                q = p + shift * 0.22;
                float forest = Forest(q, 0.075, 0.07, 0.09, 0.24, 0.20, 11.0, 0.002, soft);
                col = lerp(col, _MidRidge.rgb + _Flash * 0.07, forest);

                col = lerp(col, _MistColor.rgb * 0.8 + _Flash * 0.2, Mist(q, 0.29, 0.11, 0.09, 8.0) * 0.65);

                q = p + shift * 0.11;
                forest = Forest(q, 0.14, 0.13, 0.17, 0.09, 0.13, 23.0, 0.006, soft);
                col = lerp(col, _NearRidge.rgb + _Flash * 0.04, forest);

                col = lerp(col, _MistColor.rgb * 0.55, Mist(q, 0.12, 0.09, 0.14, 15.0) * 0.45);

                // Tall trees close to the glass, clustered at the sides so the
                // middle of the view stays open. These catch the wind.
                q = p + shift * 0.04;
                float sides = saturate(abs(q.x - _Aspect * 0.5) / (_Aspect * 0.5));
                float tall = smoothstep(0.3, 0.9, sides);
                forest = Forest(q, 0.23, 0.12 + 0.42 * tall, 0.22, -0.02, 0.07, 37.0, 0.022, soft);
                col = lerp(col, _Pines.rgb + _Flash * 0.012, forest);

                float rain = Streaks(p, 34.0, 1.5, 0.18) * 0.65
                           + Streaks(p + 0.31, 61.0, 1.2, 0.12) * 0.45
                           + Streaks(p + 0.77, 19.0, 1.9, 0.26) * 0.65
                           + Streaks(p + 0.53, 97.0, 0.9, 0.09) * 0.30;
                col += _RainColor.rgb * rain * (0.23 + _Flash * 0.5);
                col += _RainColor.rgb * Runners(p) * (0.36 + _Flash * 0.4);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
