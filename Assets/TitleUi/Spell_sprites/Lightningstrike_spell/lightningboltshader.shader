Shader "Unlit/LightningSpriteSheet"
{
    Properties
    {
        _MainTex ("Sprite Sheet", 2D) = "white" {}
        _Columns ("Columns", Float) = 4
        _Rows ("Rows", Float) = 1
        _Speed ("Animation Speed", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            sampler2D _MainTex;
            float _Columns;
            float _Rows;
            float _Speed;
            float4 _MainTex_ST;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float frame = floor(_Time.y * _Speed);
                float totalFrames = _Columns * _Rows;
                float index = fmod(frame, totalFrames);

                float2 uv = i.uv;
                uv.x = (uv.x + fmod(index, _Columns)) / _Columns;
                uv.y = (uv.y + floor(index / _Columns)) / _Rows;

                return tex2D(_MainTex, uv);
            }
            ENDCG
        }
    }
}