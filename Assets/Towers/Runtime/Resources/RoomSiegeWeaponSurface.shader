Shader "RoomSiege/WeaponSurface"
{
    Properties
    {
        _Color("Body tint",Color)=(.3,.6,.7,.8)
        _RimColor("Energy circuit",Color)=(.31,.85,1,1)
        _DetailTex("Micro surface",2D)="white"{}
        _Opacity("Presentation opacity",Range(0,1))=1
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct v2f {float4 vertex:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;fixed4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
            fixed4 _Color,_RimColor;float _Opacity;sampler2D _DetailTex;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;o.color=v.color;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.normal);
                float rim=pow(1-saturate(dot(n,normalize(UnityWorldSpaceViewDir(i.world)))),3);
                float key=.58+.42*saturate(dot(n,normalize(float3(-.4,.8,-.25))));
                float detail=lerp(.94,1,tex2D(_DetailTex,i.uv).r);
                float3 view=normalize(UnityWorldSpaceViewDir(i.world));
                float3 halfLight=normalize(view+normalize(float3(-.4,.8,-.25)));
                float spec=pow(saturate(dot(n,halfLight)),32)*.28;
                float circuit=1-step(.5,i.color.a);
                float3 body=lerp(float3(.15,.21,.26),_Color.rgb,.32)*key*detail;
                body+=float3(.75,.88,.94)*spec+_RimColor.rgb*rim*.28;
                return fixed4(lerp(body,_RimColor.rgb*1.12,circuit),lerp(.86,.94,circuit)*_Opacity);
            }
            ENDCG
        }
    }
}
