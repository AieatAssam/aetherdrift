// Editor-only. Blurs a chapter's sky into its reflection cube. The sky itself is rendered by Art/Sky.
Shader "Hidden/Aetherdrift/SkyBake"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"
        float3 _Sun, _SunTint; float4 _FaceX, _FaceY, _FaceZ; float _Rough; sampler2D _Pano;
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
        ENDHLSL

        Pass // one mip of one face of the specular-convolved reflection cube
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float2 PanoUV(float3 d) { return float2(.5 - atan2(d.z, d.x) / (2 * UNITY_PI), 1 - acos(clamp(d.y, -1, 1)) / UNITY_PI); }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1; float3 N = normalize(_FaceX.xyz * p.x + _FaceY.xyz * p.y + _FaceZ.xyz);
                float3 up = abs(N.y) < .9 ? float3(0, 1, 0) : float3(1, 0, 0); float3 X = normalize(cross(up, N)), Y = cross(N, X);
                float a = max(_Rough * _Rough, .02); float3 sum = 0; float w = 0; const int K = 512;
                for (int k = 0; k < K; k++)
                {
                    float2 h = float2((k + .5) / K, frac(k * .61803398875)); float phi = h.y * 2 * UNITY_PI; float c = sqrt((1 - h.x) / (1 + (a * a - 1) * h.x)), s = sqrt(1 - c * c);
                    float3 H = X * cos(phi) * s + Y * sin(phi) * s + N * c; float3 L = 2 * dot(N, H) * H - N; float nl = dot(N, L); if (nl <= 0) continue;
                    float3 c0 = tex2Dlod(_Pano, float4(PanoUV(L), 0, 0)).rgb;
                    c0 += _SunTint * pow(saturate(dot(L, _Sun)), 900);        // the star itself, for glints
                    sum += min(c0, 30) * nl; w += nl;
                }
                return float4(sum / max(w, 1e-4), 1);
            }
            ENDHLSL
        }
    }
}
