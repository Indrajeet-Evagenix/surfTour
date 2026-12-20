Shader "SurfTour/VertexColorLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Detail (RGB multiplies vertex colour)", 2D) = "white" {}
        _RimColor ("Rim Light", Color) = (1,0.9,0.75,1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        // Half-Lambert style wrap lighting with main-light shadows; vertex colours carry the palette.
        #pragma surface surf Wrap addshadow noforwardadd nolightmap nodynlightmap nodirlightmap nometa nolppv
        #pragma multi_compile_instancing
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _RimColor;
        half _RimPower;
        half _RimStrength;

        struct Input
        {
            float4 color : COLOR;
            float2 uv_MainTex;
            float3 viewDir;
        };

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        half4 LightingWrap (SurfaceOutput s, half3 lightDir, half atten)
        {
            half NdotL = dot(s.Normal, lightDir);
            half diff = saturate(NdotL * 0.6 + 0.4);
            half shadow = lerp(0.55, 1.0, atten);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * diff * shadow;
            c.a = s.Alpha;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = IN.color * UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            fixed3 detail = tex2D(_MainTex, IN.uv_MainTex).rgb;
            o.Albedo = c.rgb * detail;
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
            o.Emission = _RimColor.rgb * pow(rim, _RimPower) * _RimStrength;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Mobile/VertexLit"
}
