Shader "Custom/ParticleShader"
{
    Properties
    {
        _ParticleSize ("Particle Size", Float) = 0.1
    }
    
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On 
        ZTest LEqual
        Cull Off
        LOD 100
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            
            #include "UnityCG.cginc"
            
            struct Particle
            {
                float3 pos;
                float3 color;
                float3 velocity;
            };
            
            StructuredBuffer<Particle> _Particles;
            float _ParticleSize;
            
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            
            v2f vert(uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                v2f o;
                
                uint particleIndex = instanceID;
                Particle particle = _Particles[particleIndex];
                
                float3 worldPos = particle.pos;
                
                float3 cameraRight = UNITY_MATRIX_V[0].xyz;
                float3 cameraUp = UNITY_MATRIX_V[1].xyz;
                
                uint localVertexID = vertexID % 4;
                
                float2 uv;
                float2 offset;
                
                if (localVertexID == 0) {
                    offset = float2(-1, -1);
                    uv = float2(0, 0);
                }
                else if (localVertexID == 1) {
                    offset = float2(1, -1);
                    uv = float2(1, 0);
                }
                else if (localVertexID == 2) {
                    offset = float2(1, 1);
                    uv = float2(1, 1);
                }
                else {
                    offset = float2(-1, 1);
                    uv = float2(0, 1);
                }
                
                worldPos += cameraRight * offset.x * _ParticleSize;
                worldPos += cameraUp * offset.y * _ParticleSize;
                
                o.pos = UnityWorldToClipPos(worldPos);
                o.color = particle.color;
                o.uv = uv;
                
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                float2 centeredUV = i.uv * 2.0 - 1.0;
                float dist = length(centeredUV);
                
                if (dist > 1.0) discard;
                
                float smoothness = fwidth(dist) * 1.5;
                float alpha = 1.0 - smoothstep(1.0 - smoothness, 1.0, dist);
                
                float gradient = 1.0 - dist * 0.3;
                float3 finalColor = i.color * gradient;
                
                return fixed4(finalColor, alpha);
            }
            ENDCG
        }
    }
}