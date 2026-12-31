Shader "REPLACE_Custom/Piece" {
	Properties {
		_Color ("Color", Color) = (1,1,1,1)
		_Cutoff ("Alpha Cutoff", Range(0, 1)) = 0
		_MainTex ("Albedo (RGB)", 2D) = "white" {}
		_MetallicTex ("Metallic", 2D) = "white" {}
		_Metallic ("Metallic", Range(0, 1)) = 0
		_MetallicAlphaGloss ("Metal smoothness", Range(0, 1)) = 0
		[HDR] _MetalColor ("Metal color", Color) = (1,1,1,1)
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_BumpScale ("Normal intensity", Float) = 1
		[MaterialToggle] _TriplanarMap ("Use triplanar mapping", Float) = 0
		[MaterialToggle] _TriplanarLocalPos ("Triplanar local pos", Float) = 0
		_TriplanarScale ("Triplanar scale", Float) = 1
		_Glossiness ("Smoothness", Range(0, 1)) = 0.5
		_EmissionMap ("Emissive (RGB)", 2D) = "white" {}
		[HDR] _EmissionColor ("Emissive", Color) = (0,0,0,0)
		_RippleDistance ("Noise distance", Float) = 0
		_RippleFreq ("Noise freq", Float) = 1
		_ValueNoise ("ValueNoise", Float) = 0.5
		[MaterialToggle] _ValueNoiseVertex ("Value noise per vertex", Float) = 0
		[MaterialToggle] _TwoSidedNormals ("Twosided normals", Float) = 0
		[Enum(Off,0,Back,2)] _Cull ("Cull", Float) = 2
		[MaterialToggle] _AddRain ("Add Rain", Float) = 1
		[MaterialToggle] _MoveableObject ("Non-Static Object", Float) = 0
		_NoiseTex ("Noise", 2D) = "white" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" "DisableBatching"="true" }
		LOD 200
		Cull [_Cull]

		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows addshadow alphatest:_Cutoff
		#pragma target 3.0

		sampler2D _MainTex;
		sampler2D _MetallicTex;
		sampler2D _BumpMap;
		sampler2D _EmissionMap;
		sampler2D _NoiseTex;

		half _Glossiness;
		half _Metallic;
		half _MetallicAlphaGloss;
		half _BumpScale;
		fixed4 _Color;
		fixed4 _MetalColor;
		fixed4 _EmissionColor;
		half _TriplanarMap;
		half _TriplanarLocalPos;
		half _TriplanarScale;
		half _RippleDistance;
		half _RippleFreq;
		half _ValueNoise;
		half _ValueNoiseVertex;
		half _TwoSidedNormals;
		half _AddRain;
		half _MoveableObject;

		struct Input {
			float2 uv_MainTex;
			float2 uv_BumpMap;
			float3 worldPos;
			float3 worldNormal;
			INTERNAL_DATA
		};

		void surf (Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
			o.Albedo = c.rgb;
			o.Alpha = c.a;

			fixed4 metal = tex2D(_MetallicTex, IN.uv_MainTex);
			o.Metallic = metal.r * _Metallic;
			o.Smoothness = metal.a * _MetallicAlphaGloss + (1 - metal.a) * _Glossiness;

			o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_BumpMap), _BumpScale);

			fixed4 emission = tex2D(_EmissionMap, IN.uv_MainTex);
			o.Emission = emission.rgb * _EmissionColor.rgb;
		}
		ENDCG
	}
	FallBack "Standard"
}
