using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// Shapes generated in code instead of loaded from sprites: smooth discs, rings and
	// glows at a resolution high enough to scale up cleanly. All are white with
	// premultiplied alpha, so they take their colour from the draw tint.
	public class ProceduralTextures : ModSystem
	{
		private const int Size = 256;

		private static Texture2D disc;
		private static Texture2D photonRing;
		private static Texture2D diskRing;
		private static Texture2D glow;
		private static Texture2D shell;
		private static Texture2D band;
		private static Texture2D spike;
		private static Texture2D star;

		// A filled circle with a thin anti-aliased edge.
		public static Texture2D Disc => disc ??= Build(r => Smooth(1f - r, 0.015f));

		// A thin bright band hugging the outer edge.
		public static Texture2D PhotonRing => photonRing ??= Build(r => Gaussian(r, 0.93f, 0.035f));

		// A broad band, hot on its inner edge and fading outward, for accretion disks.
		public static Texture2D DiskRing => diskRing ??= Build(r => r < 0.42f ? Smooth(r - 0.36f, 0.06f) : (float)Math.Pow(Math.Max(0f, 1f - (r - 0.42f) / 0.58f), 1.6f));

		// A soft radial falloff.
		public static Texture2D Glow => glow ??= Build(r => (float)Math.Pow(Math.Max(0f, 1f - r), 2.2f));

		// A blast shell: faint inside, building to a crisp front at the outer edge.
		public static Texture2D Shell => shell ??= Build(r => r < 0.97f ? (float)Math.Pow(Math.Max(0f, (r - 0.5f) / 0.47f), 2.5f) : Smooth(1f - r, 0.02f));

		// A strip that is solid through the middle and fades toward both long edges. Its
		// length runs along x, so stretching it along a rotation draws a beam.
		public static Texture2D Band => band ??= BuildBand(v => 1f - MathHelper.SmoothStep(0f, 1f, (v - 0.35f) / 0.65f));

		// An upward-pointing triangle, broad at the bottom edge and sharp at the top.
		public static Texture2D Spike => spike ??= BuildShape((u, v) => Smooth(0.5f * (1f - v) - Math.Abs(u - 0.5f), 0.01f));

		// A four-pointed sparkle: thin arms along both axes around a bright core.
		public static Texture2D Star => star ??= BuildShape((u, v) =>
		{
			float dx = Math.Abs(u - 0.5f) * 2f;
			float dy = Math.Abs(v - 0.5f) * 2f;
			float armX = (float)Math.Pow(Math.Max(0f, 1f - dx), 5f) * (float)Math.Exp(-(dy / 0.06f) * (dy / 0.06f));
			float armY = (float)Math.Pow(Math.Max(0f, 1f - dy), 5f) * (float)Math.Exp(-(dx / 0.06f) * (dx / 0.06f));
			float core = (float)Math.Pow(Math.Max(0f, 1f - (float)Math.Sqrt(dx * dx + dy * dy) / 0.25f), 2f);
			return Math.Max(Math.Max(armX, armY), core);
		});

		public static Vector2 SpikeBase => new Vector2(Size / 2f, Size);

		public const int BandLength = 8;
		public const int BandWidth = 128;

		// Half of a square texture, for drawing only the far or near side of a ring.
		public static Rectangle UpperHalf => new Rectangle(0, 0, Size, Size / 2);

		public static Rectangle LowerHalf => new Rectangle(0, Size / 2, Size, Size / 2);

		public static Vector2 UpperHalfOrigin => new Vector2(Size / 2f, Size / 2f);

		public static Vector2 LowerHalfOrigin => new Vector2(Size / 2f, 0f);

		public static Vector2 Origin => new Vector2(Size / 2f);

		// Scale that makes a texture from this class span the given diameter in pixels.
		public static float ScaleFor(float diameter) => diameter / Size;

		// Premultiplied colours with zero alpha add onto what is behind them, which is how
		// glows brighten the scene instead of painting over it.
		public static Color Additive(Color color) => color with { A = 0 };

		public static void Draw(Texture2D texture, Vector2 position, Color color, float diameter, float rotation = 0f)
		{
			Main.EntitySpriteDraw(texture, position, null, Ink.Apply(color), rotation, Origin, ScaleFor(diameter), SpriteEffects.None, 0);
		}

		// Stretched along its rotation: a soft glow drawn this way becomes a ray or flare.
		public static void DrawStretched(Texture2D texture, Vector2 position, Color color, float length, float thickness, float rotation)
		{
			Main.EntitySpriteDraw(texture, position, null, Ink.Apply(color), rotation, Origin, new Vector2(ScaleFor(length), ScaleFor(thickness)), SpriteEffects.None, 0);
		}

		// A ring squashed into an ellipse and turned, for orbits seen at an angle.
		public static void DrawTilted(Texture2D texture, Vector2 position, Color color, float diameter, float flatten, float rotation)
		{
			float scale = ScaleFor(diameter);
			Main.EntitySpriteDraw(texture, position, null, Ink.Apply(color), rotation, Origin, new Vector2(scale, scale * flatten), SpriteEffects.None, 0);
		}

		private static Texture2D Build(Func<float, float> alphaAtRadius)
		{
			Color[] pixels = new Color[Size * Size];
			float half = Size / 2f;

			for (int y = 0; y < Size; y++)
			{
				for (int x = 0; x < Size; x++)
				{
					// Radius normalised so 1 is the texture's edge.
					float dx = (x + 0.5f - half) / half;
					float dy = (y + 0.5f - half) / half;
					float r = (float)Math.Sqrt(dx * dx + dy * dy);
					float alpha = r > 1f ? 0f : MathHelper.Clamp(alphaAtRadius(r), 0f, 1f);

					pixels[y * Size + x] = Color.White * alpha;
				}
			}

			Texture2D texture = new Texture2D(Main.graphics.GraphicsDevice, Size, Size);
			texture.SetData(pixels);
			return texture;
		}

		// u runs left to right and v bottom to top, both from 0 to 1.
		private static Texture2D BuildShape(Func<float, float, float> alphaAt)
		{
			Color[] pixels = new Color[Size * Size];

			for (int y = 0; y < Size; y++)
			{
				for (int x = 0; x < Size; x++)
				{
					float u = (x + 0.5f) / Size;
					float v = 1f - (y + 0.5f) / Size;
					pixels[y * Size + x] = Color.White * MathHelper.Clamp(alphaAt(u, v), 0f, 1f);
				}
			}

			Texture2D texture = new Texture2D(Main.graphics.GraphicsDevice, Size, Size);
			texture.SetData(pixels);
			return texture;
		}

		// v is the distance from the strip's centre line, 0 in the middle and 1 at the edge.
		private static Texture2D BuildBand(Func<float, float> alphaAcross)
		{
			Color[] pixels = new Color[BandLength * BandWidth];
			float half = BandWidth / 2f;

			for (int y = 0; y < BandWidth; y++)
			{
				float v = Math.Abs(y + 0.5f - half) / half;
				Color color = Color.White * MathHelper.Clamp(alphaAcross(v), 0f, 1f);

				for (int x = 0; x < BandLength; x++)
				{
					pixels[y * BandLength + x] = color;
				}
			}

			Texture2D texture = new Texture2D(Main.graphics.GraphicsDevice, BandLength, BandWidth);
			texture.SetData(pixels);
			return texture;
		}

		private static float Smooth(float distanceInside, float softness)
		{
			return MathHelper.Clamp(distanceInside / softness + 0.5f, 0f, 1f);
		}

		private static float Gaussian(float r, float centre, float width)
		{
			float t = (r - centre) / width;
			return (float)Math.Exp(-t * t);
		}

		public override void Unload()
		{
			Texture2D[] textures = { disc, photonRing, diskRing, glow, shell, band, spike, star };
			disc = photonRing = diskRing = glow = shell = band = spike = star = null;

			// Textures must be released on the thread that owns the graphics device.
			Main.QueueMainThreadAction(() =>
			{
				foreach (Texture2D texture in textures)
				{
					texture?.Dispose();
				}
			});
		}
	}
}
