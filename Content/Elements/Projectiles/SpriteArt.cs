using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	public enum ArtFacing
	{
		// Drawn upright, whatever the motion.
		None,

		// The sprite points right; it turns to face along the motion.
		Velocity,

		// The sprite points up; it turns to face along the motion.
		VelocityUp,

		// Spins as it flies.
		Spin,
	}

	// A texture from Content/Assets/Utils (see CATALOG.md there) and how to draw it: its
	// frames, which way it points, its size and whether it glows. The generic spells
	// take one of these in their spec to be drawn with real art instead of shapes.
	public sealed class SpriteArt
	{
		private const string Root = "LunaticMovset/Content/Assets/Utils/";

		public readonly string Path;

		// Frames stacked top to bottom. Variants picks one frame per projectile instead of
		// animating through them.
		public int Frames = 1;
		public int FrameTicks = 5;
		public bool Variants;

		// Vanilla NPC sheets leave two blank pixels under each frame.
		public int Padding;

		public float Scale = 1f;
		public ArtFacing Facing = ArtFacing.Velocity;
		public float RotationOffset;
		public float Spin = 0.3f;

		// Glow draws additively, Lit takes the world's light, and neither draws as is.
		public bool Glow;
		public bool Lit;
		public Color Tint = Color.White;

		// NPC sprites face left; others are taken to face right.
		public bool FacesLeft;

		// For pillars: the point on the texture (0 to 1 on each axis) that sits on the
		// ground.
		public Vector2 Anchor = new Vector2(0f, 0.5f);

		// Opacity of the afterimages left behind by moving projectiles (0 for none).
		public float Trail = 0.4f;

		private Asset<Texture2D> asset;

		public SpriteArt(string path)
		{
			Path = path;
		}

		// Paths starting with "Terraria/" are the game's own textures (an item's sprite, say);
		// anything else is in Assets/Utils.
		public Texture2D Texture => (asset ??= ModContent.Request<Texture2D>(Path.StartsWith("Terraria/") ? Path : Root + Path, AssetRequestMode.ImmediateLoad)).Value;

		// The sprite of a vanilla item.
		public static SpriteArt Item(int itemId) => new($"Terraria/Images/Item_{itemId}");

		public int FrameHeight => (Texture.Height + Padding) / Frames - Padding;

		public Rectangle FrameRect(int frame)
		{
			int height = FrameHeight;
			return new Rectangle(0, (frame % Frames) * (height + Padding), Texture.Width, height);
		}

		// Which frame to show: a fixed variant per projectile, or the animation.
		public int FrameFor(int identity, float age)
		{
			return Variants ? identity % Frames : (int)(age / FrameTicks) % Frames;
		}

		// The rotation for something moving at this velocity, with spin carried in current.
		public float RotationFor(Vector2 velocity, float current)
		{
			return Facing switch
			{
				ArtFacing.Velocity => velocity.ToRotation() + RotationOffset,
				ArtFacing.VelocityUp => velocity.ToRotation() + MathHelper.PiOver2 + RotationOffset,
				ArtFacing.Spin => current + Spin * (velocity.X >= 0f ? 1f : -1f),
				_ => RotationOffset,
			};
		}

		public Color ColorFor(Color light, float opacity)
		{
			if (Glow)
			{
				return ProceduralTextures.Additive(Tint) * opacity;
			}

			return (Lit ? Tint.MultiplyRGB(light) : Tint) * opacity;
		}

		public void Draw(Vector2 screenPosition, int frame, float rotation, Color color, float scale, SpriteEffects effects = SpriteEffects.None)
		{
			Rectangle source = FrameRect(frame);
			Main.EntitySpriteDraw(Texture, screenPosition, source, Common.Ink.Apply(color), rotation, source.Size() / 2f, scale * Scale, effects, 0);
		}

		// Drawn with its anchor on the given point, as pillars rise from the ground.
		public void DrawAnchored(Vector2 screenPosition, int frame, float rotation, Color color, Vector2 scale, SpriteEffects effects = SpriteEffects.None)
		{
			Rectangle source = FrameRect(frame);
			Vector2 origin = source.Size() * Anchor;
			Main.EntitySpriteDraw(Texture, screenPosition, source, Common.Ink.Apply(color), rotation, origin, scale * Scale, effects, 0);
		}
	}
}
