// BayuBeat用の軽量ブルーム。
// しきい値より明るい部分だけを抜き出し→縮小バッファでガウスぼかし→元画像に加算する定番構成。
// Post Processing パッケージを使わず、ビルトインRPのOnRenderImageから4つのパスを順に呼ぶ。
// パス0: 明部抽出 / パス1: 横ぼかし / パス2: 縦ぼかし / パス3: 合成
Shader "Hidden/BayuBeat/Bloom"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        sampler2D _BloomTex;
        float _Threshold;
        float _Intensity;
        float _BlurSize;

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        v2f vert(appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }

        // パス0: しきい値より明るい部分だけを残す（色味は保つ）
        half4 fragPrefilter(v2f i) : SV_Target
        {
            half4 c = tex2D(_MainTex, i.uv);
            half br = max(c.r, max(c.g, c.b));
            half contrib = max(br - _Threshold, 0.0);
            c.rgb *= contrib / max(br, 0.0001);
            return c;
        }

        // 5タップのガウスぼかし（dir=(1,0)で横 / (0,1)で縦）
        half4 blur(v2f i, float2 dir)
        {
            float2 s = _MainTex_TexelSize.xy * dir * _BlurSize;
            half4 c = tex2D(_MainTex, i.uv) * 0.227;
            c += tex2D(_MainTex, i.uv + s * 1.3846) * 0.3162;
            c += tex2D(_MainTex, i.uv - s * 1.3846) * 0.3162;
            c += tex2D(_MainTex, i.uv + s * 3.2308) * 0.0703;
            c += tex2D(_MainTex, i.uv - s * 3.2308) * 0.0703;
            return c;
        }

        half4 fragBlurH(v2f i) : SV_Target { return blur(i, float2(1, 0)); }
        half4 fragBlurV(v2f i) : SV_Target { return blur(i, float2(0, 1)); }

        // パス3: 元画像にぼかした明部を加算
        half4 fragComposite(v2f i) : SV_Target
        {
            half4 c = tex2D(_MainTex, i.uv);
            c.rgb += tex2D(_BloomTex, i.uv).rgb * _Intensity;
            return c;
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPrefilter
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlurH
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlurV
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            ENDCG
        }
    }
    Fallback Off
}
