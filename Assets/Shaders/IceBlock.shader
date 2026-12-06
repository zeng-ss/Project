// 冰冻块材质：Built-in 管线用的半透明冰，边缘菲涅尔提亮 + 竖向条纹，杯子能透出来
Shader "Casual/IceBlock"
{
    Properties
    {
        _Color ("Ice Color", Color) = (0.42, 0.74, 1.0, 1)
        _RimColor ("Rim Color", Color) = (0.85, 0.97, 1.0, 1)
        _Alpha ("Base Alpha", Range(0, 1)) = 0.46
        _RimPower ("Rim Power", Range(1, 8)) = 2.2
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.8
        _StripeColor ("Stripe Color", Color) = (0.75, 0.92, 1.0, 1)
        _StripeStrength ("Stripe Strength", Range(0, 1)) = 0.22
        _StripeDensity ("Stripe Density", Float) = 7.0
        _StripeSpeed ("Stripe Speed", Float) = 0.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        // 背面先画一层，冰块才有厚度（不然只是一块玻璃片）
        Pass
        {
            Name "ICE_BACK"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front
            Lighting Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _RimColor;
            float _Alpha;
            float _RimPower;
            float _RimStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float fresnel = pow(1.0 - saturate(dot(normalize(i.worldNormal), normalize(i.viewDir))), _RimPower);
                float3 color = _Color.rgb * 0.82 + _RimColor.rgb * fresnel * _RimStrength * 0.5;
                return fixed4(color, saturate(_Alpha * 0.85 + fresnel * 0.2));
            }
            ENDCG
        }

        Pass
        {
            Name "ICE"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Lighting Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _RimColor;
            fixed4 _StripeColor;
            float _Alpha;
            float _RimPower;
            float _RimStrength;
            float _StripeStrength;
            float _StripeDensity;
            float _StripeSpeed;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float3 viewDir = normalize(i.viewDir);

                // 菲涅尔：边缘更不透明、更亮，中间透出杯子
                float fresnel = pow(1.0 - saturate(dot(n, viewDir)), _RimPower);

                // 竖向条纹：让冰块有体积感（世界坐标 y 上叠加缓慢流动）
                float stripe = sin((i.worldPos.y * _StripeDensity) + _Time.y * _StripeSpeed);
                stripe = saturate(stripe) * 0.5 + 0.5;

                float3 color = _Color.rgb;
                color = lerp(color, _StripeColor.rgb, stripe * _StripeStrength);
                color += _RimColor.rgb * fresnel * _RimStrength;

                float alpha = _Alpha + fresnel * (1.0 - _Alpha) * 0.85;
                alpha = saturate(alpha);

                return fixed4(color, alpha);
            }
            ENDCG
        }
    }

    Fallback "Transparent/Diffuse"
}
