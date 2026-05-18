Shader "Hidden/ParticlePressurePreview"
{
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
        }

        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _PressureTexture;
            sampler2D _MaxTexture;
            float _Opacity;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float3 Heat(float t)
            {
                if (t < 0.33)
                    return lerp(float3(0,0,1), float3(0,1,0), t / 0.33);

                if (t < 0.66)
                    return lerp(float3(0,1,0), float3(1,1,0), (t - 0.33) / 0.33);

                return lerp(float3(1,1,0), float3(1,0,0), (t - 0.66) / 0.34);
            }

            float4 frag(v2f i) : SV_Target
            {
                float maxValue = tex2D(_MaxTexture, float2(0.5, 0.5)).r;
                maxValue = max(maxValue, 0.0001);

                float d = tex2D(_PressureTexture, i.uv).r / maxValue;
                d = saturate(d);

                float3 c = Heat(d);

                return float4(c, d * _Opacity);
            }

            ENDHLSL
        }
    }
}