Shader "CardFarm/Illustrated Surface"
{
    Properties { _MainTex ("Artwork", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True" }
        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex);
                // The card meshes are unit cubes. Project the top face along local Y.
                o.uv = vertex.xz + 0.5;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                clip(color.a - .45);
                return fixed4(color.rgb, 1);
            }
            ENDCG
        }
    }
}
