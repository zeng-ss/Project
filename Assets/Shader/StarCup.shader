// 星空杯材质：贴纸感（纯色 + 两段明暗 + 白色亮边），杯身叠一层浅色星星。
// 整杯只用 _BaseColor 换色（_TintScale 用来做同色系的带子/暗部），换色 = 改一个颜色。
Shader "Custom/StarCup"
{
    Properties
    {
        [Header(Base)]
        _BaseColor ("Base Color", Color) = (0.72, 0.18, 0.62, 1)
        _TintScale ("Tint Scale", Range(0.3, 1.5)) = 1.0

        [Header(Star Pattern)]
        _StarTex ("Star Pattern (A)", 2D) = "white" {}
        _StarTiling ("Star Tiling", Vector) = (1, 1, 0, 0)
        _StarStrength ("Star Strength", Range(0, 1)) = 0.85
        _StarBoost ("Star Boost", Range(0, 1.2)) = 0.55

        [Header(Flat Shading)]
        _ShadowAmount ("Shadow Amount", Range(0, 0.9)) = 0.26
        _HighlightAmount ("Highlight Amount", Range(0, 0.9)) = 0.22
        _RampStart ("Ramp Start", Range(0, 1)) = 0.42
        _RampSoft ("Ramp Soft", Range(0.01, 1)) = 0.20

        [Header(Rim)]
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.22
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 localPos : TEXCOORD3;
                LIGHTING_COORDS(4, 5)
            };

            fixed4 _BaseColor;
            float _TintScale;

            sampler2D _StarTex;
            float4 _StarTiling;
            float _StarStrength;
            float _StarBoost;

            float _ShadowAmount;
            float _HighlightAmount;
            float _RampStart;
            float _RampSoft;

            fixed4 _RimColor;
            float _RimStrength;
            float _RimPower;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.localPos = v.vertex.xyz;
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);

                float3 baseColor = _BaseColor.rgb * _TintScale;

                // 两段式明暗（贴纸感），全部由基色派生
                float halfLambert = saturate(dot(N, L) * 0.5 + 0.5);
                float ramp = smoothstep(_RampStart, _RampStart + _RampSoft, halfLambert);

                float3 shadowColor = baseColor * (1.0 - _ShadowAmount);
                float3 litColor = lerp(baseColor, 1.0.xxx, _HighlightAmount);

                float3 color = lerp(shadowColor, baseColor, ramp);
                // 顶部受光面只轻微提亮：之前 0.55 会把杯口/顶面洗成浅粉，俯视时星星对比度掉光
                color = lerp(color, litColor, smoothstep(0.72, 1.0, halfLambert) * 0.16);

                // 星星：浅一号的同色系，叠在明暗之后。
                // 杯子网格的 UV 是 ±44 的烘焙坐标，不能用，这里按"柱面展开"算 UV：绕一圈 4 张、上下 2 张
                float3 p = i.localPos - float3(0.0, 1.75, 0.0);
                float ang = atan2(p.x, p.z);
                float2 starUV = float2(ang * 0.6366, (p.y + 1.36) * 0.735) * _StarTiling.xy;
                float starMask = tex2D(_StarTex, starUV).a;
                float3 starColor = saturate(baseColor + _StarBoost);
                color = lerp(color, starColor, starMask * _StarStrength);

                // 轮廓白边（贴纸感）
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                color = lerp(color, _RimColor.rgb, fresnel * _RimStrength);

                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
                color *= lerp(0.82, 1.0, atten);

                return fixed4(color, _BaseColor.a);
            }

            ENDCG
        }
    }

    Fallback "Diffuse"
}
