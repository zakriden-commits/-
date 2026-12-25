Shader "Ataginsk/PostFX"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Intensity ("Intensity", Range(0,2)) = 0.35
        _Threshold ("Threshold", Range(0.1,2)) = 0.75
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Intensity;
            float _Threshold;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 original = tex2D(_MainTex, i.uv);
                fixed3 bloom = fixed3(0,0,0);
                float2 stepUV = float2(1.0 / 1024.0, 1.0 / 1024.0);
                bloom += tex2D(_MainTex, i.uv + float2(stepUV.x, 0)).rgb;
                bloom += tex2D(_MainTex, i.uv - float2(stepUV.x, 0)).rgb;
                bloom += tex2D(_MainTex, i.uv + float2(0, stepUV.y)).rgb;
                bloom += tex2D(_MainTex, i.uv - float2(0, stepUV.y)).rgb;
                bloom *= 0.25;
                float brightness = max(bloom.r, max(bloom.g, bloom.b));
                bloom *= max(0, brightness - _Threshold) * _Intensity;
                return fixed4(original.rgb + bloom, original.a);
            }
            ENDCG
        }
    }
}
