Shader "Custom/Ethereal"
{
    Properties
    {
        _MainColor ("Color", Color) = (0.6, 0.8, 1.0, 0.3)
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _ScrollSpeed ("Scroll Speed", Float) = 0.1
        _DistortionStrength ("Distortion", Float) = 0.05
        _FresnelPower ("Fresnel Power", Float) = 2.0
        _PulseSpeed ("Pulse Speed", Float) = 1.0
        _PulseAmount ("Pulse Amount", Float) = 0.1
    }
    
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                float3 worldPos : TEXCOORD3;
            };
            
            float4 _MainColor;
            sampler2D _NoiseTex;
            float _ScrollSpeed;
            float _DistortionStrength;
            float _FresnelPower;
            float _PulseSpeed;
            float _PulseAmount;
            
            v2f vert(appdata v)
            {
                v2f o;
                
                // Sample noise to distort the vertex position
                float2 noiseUV = v.uv + _Time.y * _ScrollSpeed;
                float noise = tex2Dlod(_NoiseTex, float4(noiseUV, 0, 0)).r;
                
                // Pulse the whole mesh in and out
                float pulse = sin(_Time.y * _PulseSpeed) * _PulseAmount;
                
                // Push vertices along their normals
                float3 displaced = v.vertex.xyz + v.normal * 
                    (noise * _DistortionStrength + pulse);
                
                o.pos = UnityObjectToClipPos(float4(displaced, 1.0));
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(WorldSpaceViewDir(v.vertex));
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                // Scrolling noise for transparency variation
                float2 uv1 = i.uv + _Time.y * _ScrollSpeed * float2(1, 0.5);
                float2 uv2 = i.uv + _Time.y * _ScrollSpeed * float2(-0.5, 1);
                float noise1 = tex2D(_NoiseTex, uv1).r;
                float noise2 = tex2D(_NoiseTex, uv2).r;
                float combinedNoise = (noise1 + noise2) * 0.5;
                
                // Fresnel effect — edges glow more than center
                float fresnel = pow(1.0 - saturate(dot(i.worldNormal, i.viewDir)), 
                    _FresnelPower);
                
                // Final alpha: noise modulates transparency, fresnel adds edge glow
                float alpha = _MainColor.a * combinedNoise * (0.3 + fresnel * 0.7);
                
                // Slightly brighter at edges
                float3 color = _MainColor.rgb + fresnel * 0.2;
                
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
    FallBack "Unlit/Transparent"
}