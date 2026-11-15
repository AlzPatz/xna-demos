//Test Shader File...Let's see how this pans out!

float4x4 xWorldViewProjection; //We send our World, View and Projection Matrices here, multiplied together
//its better to multiply them together in the xna code as in HLSL it would do the same calculation every pass

Texture xColoredTexture; //The texture we send to the shader

sampler ColoredTextureSampler = sampler_state
{ texture = <xColoredTexture>;
magfilter = LINEAR; minfilter = LINEAR; mipfilter=LINEAR;
AddressU = mirror; AddressV = mirror;};

Texture xDistortionTexture; //The texture we send to the shader to use in distortion

sampler DistortionTextureSampler = sampler_state
{ texture = <xDistortionTexture>;
magfilter = LINEAR; minfilter = LINEAR; mipfilter=LINEAR;
AddressU = mirror; AddressV = mirror;};

float timer;
float mousex;
float mousey;

struct VertexIn
{
	float4 position : POSITION;
	float2 textureCoordinates : TEXCOORD0;
};

struct VertexOut
{
	float4 Position : POSITION;
	float2 textureCoordinates : TEXCOORD0;
};

VertexOut VertexShader(VertexIn input)
{
	VertexOut Output = (VertexOut)0;
	Output.Position = mul(input.position, xWorldViewProjection);
	Output.textureCoordinates = input.textureCoordinates;
	
	return Output;
}





float4 PixelShaderTest(VertexOut input) : COLOR0
{
    float4 distcolor = tex2D(DistortionTextureSampler, float2(input.textureCoordinates.x, input.textureCoordinates.y));
	float4 color = tex2D(ColoredTextureSampler, float2(input.textureCoordinates.x +((distcolor.r - 0.5f)*0.012f),input.textureCoordinates.y + ((distcolor.g - 0.5f)*0.012f)));
	return (color);
}


float4 PixelShaderTextured(VertexOut input) : COLOR0
{
	float4 output = tex2D(ColoredTextureSampler, input.textureCoordinates);
	return output;
}

float4 PixelShaderNegative(VertexOut input) : COLOR0
{
	float4 output = 1- tex2D(ColoredTextureSampler, input.textureCoordinates);
	return output;
}

float4 PixelShaderBlurred(VertexOut input) : COLOR0
{
	//Take colour of all adjacent pixels to get blur effect (divide colour at the end)
	float4 Color;
	Color = tex2D(ColoredTextureSampler, input.textureCoordinates.xy);
	Color += tex2D(ColoredTextureSampler, input.textureCoordinates.xy + (0.004));
	Color += tex2D(ColoredTextureSampler, input.textureCoordinates.xy - (0.004));
	Color = Color / 3;
	return Color;
}

float4 PixelShaderGrayScale(VertexOut input) : COLOR0
{
	float4 color;
	color = tex2D(ColoredTextureSampler, input.textureCoordinates.xy);
	return dot(color, float3(0.3, 0.59, 0.11));
}

float4 PixelShaderShiftColoursOnce(VertexOut input) : COLOR0
{
	float4 color;
	color = tex2D(ColoredTextureSampler, input.textureCoordinates.xy);
	return (color.brga);
}

float4 PixelShaderShiftColoursTwice(VertexOut input) : COLOR0
{
	float4 color;
	color = tex2D(ColoredTextureSampler, input.textureCoordinates.xy);
	return (color.gbra);
}

float4 PixelShaderSharpenImage(VertexOut input) : COLOR0
{
	float sharpamount = 600.0f;
	float4 color;
	color = tex2D(ColoredTextureSampler, input.textureCoordinates);
	color += tex2D(ColoredTextureSampler, input.textureCoordinates - 0.0001) *sharpamount ;
	color -= tex2D(ColoredTextureSampler, input.textureCoordinates + 0.0001) * sharpamount;
	return (color);
}

float4 PixelShaderEmbossed(VertexOut input) : COLOR0
{
	float sharpamount = 600.0f;
	float4 color;
	color.rgb = 0.f;
	color.a = 1.0f;
	color += tex2D(ColoredTextureSampler, input.textureCoordinates - 0.0001) *sharpamount ;
	color -= tex2D(ColoredTextureSampler, input.textureCoordinates + 0.0001) * sharpamount;
	color = (color.r+color.g+color.b);
	return (color);
}

float4 PixelShaderChalk(VertexOut input) : COLOR0
{
	float sharpamount = 100.0f;
	float4 color =  tex2D(ColoredTextureSampler, input.textureCoordinates);
	color += tex2D(ColoredTextureSampler, input.textureCoordinates - 0.001) *sharpamount ;
	color -= tex2D(ColoredTextureSampler, input.textureCoordinates + 0.001) * sharpamount;
	color = (color.r+color.g+color.b);
	return (color);
}

float4 PixelShaderSimpleWavy(VertexOut input) : COLOR0
{
	float y = input.textureCoordinates.y;
	float x = input.textureCoordinates.x;
	y = y + (sin(x*20)*0.025);
	float4 color = tex2D(ColoredTextureSampler, float2(x,y));
	return (color);
}

float4 PixelShaderMovingWavy(VertexOut input) : COLOR0
{
	float y = input.textureCoordinates.y;
	float x = input.textureCoordinates.x;
	y = y + (sin((x*18)+(timer/70))*0.005);
	float4 color = tex2D(ColoredTextureSampler, float2(x,y));
	return (color);
}

float4 PixelShaderMovingWavyXandY(VertexOut input) : COLOR0
{
	float y = input.textureCoordinates.y;
	float y2 = y;
	float x = input.textureCoordinates.x;
	y = y + (sin((x*18)+(timer/70))*0.005);
	x = x + (sin((y2*18)+(timer/70))*0.005);
	float4 color = tex2D(ColoredTextureSampler, float2(x,y));
	return (color);
}

float4 PixelShaderSpotLight(VertexOut input) : COLOR0
{
	float brightness = 0.2f * rsqrt( ((mousex - input.textureCoordinates.x) * (mousex - input.textureCoordinates.x))
								+ ((0.562f * (mousey - input.textureCoordinates.y)) * (0.562 * (mousey - input.textureCoordinates.y))));
	float4 color = tex2D(ColoredTextureSampler, input.textureCoordinates);
	return (color - (color / brightness));
}

float4 PixelShader1DGravityWarp(VertexOut input) : COLOR0
{
		float Shift = 0.005f * rsqrt( ((mousex - input.textureCoordinates.x) * (mousex - input.textureCoordinates.x))
								+ ((0.562f * (mousey - input.textureCoordinates.y)) * (0.562 * (mousey - input.textureCoordinates.y))));
								float y = input.textureCoordinates.y;
	float4 color = tex2D(ColoredTextureSampler, float2(input.textureCoordinates.x - Shift,input.textureCoordinates.y));
	return (color);
}

float4 PixelShaderCurvedWallWarp(VertexOut input) : COLOR0
{
	float Scale = 0.5f / rsqrt( ((mousex - input.textureCoordinates.x) * (mousex - input.textureCoordinates.x))
								+ ((0.562f * (mousey - input.textureCoordinates.y)) * (0.562 * (mousey - input.textureCoordinates.y))));
	float4 color = tex2D(ColoredTextureSampler, float2(input.textureCoordinates.x +(Scale * (mousex - input.textureCoordinates.x)),input.textureCoordinates.y + (Scale * (mousey - input.textureCoordinates.y))));
	return (color);
}











technique Test
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderTest();
	}
}

technique Textured
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderTextured();
	}
}

technique Negative
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderNegative();
	}
}

technique Blurred
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderBlurred();
	}
}

technique GrayScale
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderGrayScale();
	}
}

technique ShiftColoursOnce
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderShiftColoursOnce();
	}
}
technique ShiftColoursTwice
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderShiftColoursTwice();
	}
}

technique SharpenImage
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderSharpenImage();
	}
}

technique Embossed
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderEmbossed();
	}
}

technique Chalk
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderChalk();
	}
}

technique SimpleWavy
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderSimpleWavy();
	}
}

technique MovingWavy
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderMovingWavy();
	}
}
technique MovingWavyXandY
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderMovingWavyXandY();
	}
}

technique SpotLight
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderSpotLight();
	}
}

technique GravityWarp1D
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShader1DGravityWarp();
	}
}

technique CurvedWallWarp
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderCurvedWallWarp();
	}
}






//Uber shader technique, didnt work cos im a noob


technique CombinedShader
{
	pass Pass0
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderTest();
	}
	
	pass Pass1
	{
			VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderTextured();
	}
	pass Pass2
	{
			VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderNegative();
	}
	
	pass Pass3
	{
			VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderBlurred();
	}
	
	pass Pass4
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderGrayScale();
	}
	
	pass Pass5
	{
			VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderShiftColoursOnce();
	}
	
	pass Pass6
	{
			VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_1 PixelShaderShiftColoursTwice();
	}
	
	pass Pass7
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderSharpenImage();
	}
	
	pass Pass8
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_1_4 PixelShaderEmbossed();
	}
	
	pass Pass9
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderChalk();
	}
	
	pass Pass10
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderSimpleWavy();
	}
	
	pass Pass11
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderMovingWavy();
	}
	
	pass Pass12
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderMovingWavyXandY();
	}
	
	pass Pass13
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderSpotLight();
	}
	
	pass Pass14
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShader1DGravityWarp();
	}
	
	pass Pass15
	{
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderCurvedWallWarp();
	}
	pass Pass16
	{
	//Unused
		VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderCurvedWallWarp();
	}
	
	pass Pass17
	{
	//Unused
			VertexShader = compile vs_1_1 VertexShader();
		PixelShader = compile ps_2_0 PixelShaderCurvedWallWarp();
	}


}