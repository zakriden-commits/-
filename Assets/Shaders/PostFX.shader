Shader "Ataginsk/PostFX"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv  : TEXCOORD0;
    };

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;

    float4 _Dir;
    float _Threshold;
    float _BloomStrength;
    float _Saturation;
    float _Contrast;
    float _Vignette;
    float _Aberration;
    float4 _GradeTint;

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    fixed4 fragBright(v2f i) : SV_Target
    {
        fixed4 c = tex2D(_MainTex, i.uv);
        float l = dot(c.rgb, float3(0.299, 0.587, 0.114));
        float k = saturate((l - _Threshold) / max(0.0001, 1.0 - _Threshold));
        return fixed4(c.rgb * k, 1.0);
    }

    fixed4 fragBlur(v2f i) : SV_Target
    {
        float2 d = _Dir.xy;
        fixed4 s = tex2D(_MainTex, i.uv) * 0.227027;
        s += tex2D(_MainTex, i.uv + d * 1.3846154) * 0.3162162;
        s += tex2D(_MainTex, i.uv - d * 1.3846154) * 0.3162162;
        s += tex2D(_MainTex, i.uv + d * 3.2307692) * 0.0702703;
        s += tex2D(_MainTex, i.uv - d * 3.2307692) * 0.0702703;
        return s;
    }

    fixed4 fragComposite(v2f i) : SV_Target
    {
        float2 uv = i.uv;
        float2 c0 = uv - 0.5;
        float k = _Aberration * dot(c0, c0);

        float3 col;
        col.r = tex2D(_MainTex, uv + c0 * k).r;
        col.g = tex2D(_MainTex, uv).g;
        col.b = tex2D(_MainTex, uv - c0 * k).b;

        col += tex2D(_BloomTex, uv).rgb * _BloomStrength;

        float lum = dot(col, float3(0.299, 0.587, 0.114));
        col = lerp(float3(lum, lum, lum), col, _Saturation);
        col *= _GradeTint.rgb;
        col = (col - 0.5) * _Contrast + 0.5;

        float vig = 1.0 - _Vignette * saturate(dot(c0, c0) * 2.4);
        col *= vig;

        return fixed4(saturate(col), 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBright
            #pragma target 3.0
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlur
            #pragma target 3.0
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            #pragma target 3.0
            ENDCG
        }
    }

    Fallback Off
}
