using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// The Lunatic Cultist's own colours, taken from the night sky on his robe: a deep violet
	// void, magenta and teal nebula clouds, white starlight and the gold of his trim. Every
	// spell of his that is not a planet draws in these, so they read as one caster.
	// Eclipse is the darker variant for his corrupted spells: the same sky, burning crimson.
	public static class CosmicPalette
	{
		public static readonly Color Void = new(22, 10, 48);
		public static readonly Color Violet = new(125, 55, 215);
		public static readonly Color Magenta = new(235, 75, 195);
		public static readonly Color Teal = new(75, 215, 235);
		public static readonly Color Star = new(245, 238, 255);
		public static readonly Color Gold = new(255, 214, 120);

		public static readonly Color EclipseHot = new(255, 60, 130);
		public static readonly Color EclipseCool = new(80, 10, 60);
		public static readonly Color EclipseEdge = new(255, 150, 200);

		// A colour drifting through the nebula (magenta, violet, teal and back), for things
		// that should shimmer. offset staggers several of them.
		public static Color Nebula(float offset = 0f)
		{
			float t = (Main.GlobalTimeWrappedHourly * 0.35f + offset) % 3f;

			if (t < 1f)
			{
				return Color.Lerp(Magenta, Violet, t);
			}

			return t < 2f ? Color.Lerp(Violet, Teal, t - 1f) : Color.Lerp(Teal, Magenta, t - 2f);
		}

		// Dust in the palette, alternating between the nebula's colours.
		public static int Dust(int i)
		{
			return (i % 3) switch
			{
				0 => DustID.PurpleTorch,
				1 => DustID.PinkTorch,
				_ => DustID.IceTorch,
			};
		}
	}

	// Draws sprites filled with the same drifting night sky as the cultist's robe (the
	// FillPass of Assets/Effects/CosmicRobe): the sprite's brightness becomes the sky's
	// shade and its brightest parts burn white. Wrap the draws in Begin and End, which
	// restart the batch that projectiles are drawn in.
	public static class CosmicFill
	{
		// How many screen pixels one pixel of sky covers on the procedural shapes.
		private const float SkyPixel = 2f;

		private static Asset<Effect> effect;

		private static Effect Effect => (effect ??= ModContent.Request<Effect>("LunaticMovset/Assets/Effects/CosmicRobe", AssetRequestMode.ImmediateLoad)).Value;

		// ui restarts the batch the interface is drawn in rather than the world's, for sky
		// drawn on an item in the inventory.
		public static void Begin(bool ui = false)
		{
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, ui ? Main.UIScaleMatrix : Main.GameViewMatrix.TransformationMatrix);
		}

		public static void End(bool ui = false)
		{
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, ui ? Main.UIScaleMatrix : Main.GameViewMatrix.TransformationMatrix);
		}

		// grain is how many texture pixels make one pixel of sky, so big sprites drawn small
		// still show their stars; grainDown, when set, is the same down the texture, for
		// sprites stretched more one way than the other.
		public static void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects = SpriteEffects.None, float grain = 1f, bool alphaShade = false, float grainDown = 0f)
		{
			Rectangle frame = source ?? texture.Bounds;
			Effect shader = Effect;
			shader.Parameters["uImageSize0"].SetValue(new Vector2(texture.Width, texture.Height));
			shader.Parameters["uSourceRect"].SetValue(new Vector4(frame.X, frame.Y, frame.Width, frame.Height));
			shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
			shader.Parameters["uShaderSpecificData"].SetValue(new Vector4(grain, alphaShade ? 1f : 0f, grainDown, 0f));
			shader.CurrentTechnique.Passes["FillPass"].Apply();
			Main.spriteBatch.Draw(texture, position, frame, color, rotation, origin, scale, effects, 0f);
		}

		public static void Draw(Texture2D texture, Vector2 position, Rectangle? source, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects = SpriteEffects.None, float grain = 1f, bool alphaShade = false)
		{
			Draw(texture, position, source, color, rotation, origin, new Vector2(scale), effects, grain, alphaShade);
		}

		// A frame of the cultist's own sheet (Content/Players/CultistBodyLayer) with his robe
		// painted as it is on him, for his illusions.
		public static void Robe(Texture2D texture, Vector2 position, Rectangle source, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects)
		{
			Effect shader = Effect;
			shader.Parameters["uImageSize0"].SetValue(new Vector2(texture.Width, texture.Height));
			shader.Parameters["uSourceRect"].SetValue(new Vector4(source.X, source.Y, source.Width, source.Height));
			shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
			shader.CurrentTechnique.Passes["RobePass"].Apply();
			Main.spriteBatch.Draw(texture, position, source, color, rotation, origin, scale, effects, 0f);
		}

		// One of the soft white shapes of ProceduralTextures filled with sky, burning white where
		// it is most solid. The sky keeps pixels about two screen pixels wide at any size.
		public static void Shape(Texture2D texture, Vector2 position, Color color, float diameter, float rotation = 0f)
		{
			float scale = ProceduralTextures.ScaleFor(diameter);
			Draw(texture, position, null, color, rotation, ProceduralTextures.Origin, scale, SpriteEffects.None, SkyPixel / scale, alphaShade: true);
		}

		// A beam of sky from start along rotation, soft along both long edges.
		public static void Beam(Vector2 start, float rotation, float length, float width, Color color)
		{
			Vector2 origin = new(0f, ProceduralTextures.BandWidth / 2f);
			Vector2 scale = new(length / ProceduralTextures.BandLength, width / ProceduralTextures.BandWidth);
			Draw(ProceduralTextures.Band, start, null, color, rotation, origin, scale, SpriteEffects.None, SkyPixel / scale.X, true, SkyPixel / scale.Y);
		}

		// A shape stretched along its rotation, as ProceduralTextures.DrawStretched.
		public static void Stretched(Texture2D texture, Vector2 position, Color color, float length, float thickness, float rotation)
		{
			Vector2 scale = new(ProceduralTextures.ScaleFor(length), ProceduralTextures.ScaleFor(thickness));
			Draw(texture, position, null, color, rotation, ProceduralTextures.Origin, scale, SpriteEffects.None, SkyPixel / scale.X, true, SkyPixel / scale.Y);
		}
	}
}
