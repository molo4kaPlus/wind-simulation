Shader "Custom/SimpleDots"
{
    Properties
    {
        _PointSize ("Size", Float) = 0.1
        _PointColor ("Color", Color) = (1,1,1,1)
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        ZWrite On
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            
            #include "UnityCG.cginc"
            
            StructuredBuffer<float3> _PositionBuffer;
            int _PointCount;
            float _PointSize;
            float4 _PointColor;
            
            struct v2g
            {
                float4 pos : SV_POSITION;
                uint id : TEXCOORD0;
            };
            
            struct g2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            
            v2g vert(uint vertexID : SV_VertexID)
            {
                v2g output;
                output.pos = float4(_PositionBuffer[vertexID], 1);
                output.id = vertexID;
                return output;
            }
            
            [maxvertexcount(4)]
            void geom(point v2g input[1], inout TriangleStream<g2f> stream)
            {
                float3 center = input[0].pos.xyz;
                
                float3 viewDir = normalize(center - _WorldSpaceCameraPos);
                float3 up = float3(0, 1, 0);
                float3 right = normalize(cross(up, viewDir));
                up = normalize(cross(viewDir, right));
                
                float size = _PointSize;

                float3 vertices[4] = {
                    center + (-right - up) * size,
                    center + ( right - up) * size,
                    center + (-right + up) * size,
                    center + ( right + up) * size
                };
                
                float2 uv[4] = {
                    float2(0, 0),
                    float2(1, 0),
                    float2(0, 1),
                    float2(1, 1)
                };
                
                g2f output;
                for (int i = 0; i < 4; i++)
                {
                    output.pos = UnityWorldToClipPos(vertices[i]);
                    output.uv = uv[i];
                    stream.Append(output);
                }
            }
            
            fixed4 frag(g2f input) : SV_Target
            {
                float2 uvCentered = input.uv * 2 - 1;
                float dist = length(uvCentered);
                if (dist > 1) discard;
                
                return _PointColor;
            }
            
            ENDCG
        }
    }
}