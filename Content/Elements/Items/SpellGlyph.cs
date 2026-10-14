using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace LunaticMovset.Content.Elements.Items
{
	// The sign of each element, drawn in code on the cover of its spell tomes: a drop for
	// water, a flame for fire, a bolt for lightning and so on. Everything is built from the
	// shapes in ProceduralTextures, so it stays sharp at any size.
	public static class SpellGlyph
	{
		public static void Draw(Element element, Vector2 center, float size, ElementPalette palette, float time)
		{
			Color hot = ProceduralTextures.Additive(palette.Hot);
			Color core = ProceduralTextures.Additive(palette.Core);
			Color cool = ProceduralTextures.Additive(palette.Cool);

			switch (element)
			{
				case Element.Water:
				case Element.Blood:
					// A drop: a round belly under a sharp tip.
					Disc(center + new Vector2(0f, size * 0.15f), size * 0.55f, hot);
					Spike(center - new Vector2(0f, size * 0.25f), size * 0.5f, size * 0.7f, hot, 0f);
					Disc(center + new Vector2(0f, size * 0.15f), size * 0.22f, core);
					break;

				case Element.Fire:
				case Element.Solar:
					// A flame, with a bright heart.
					Spike(center, size * 0.75f, size * 1.1f, hot, 0f);
					Spike(center + new Vector2(0f, size * 0.15f), size * 0.4f, size * 0.6f, core, 0f);

					if (element == Element.Solar)
					{
						Rays(center, size * 1.1f, 8, hot, time * 0.4f);
					}

					break;

				case Element.Earth:
					// A block, cut by its own grain.
					Line(center + new Vector2(-size * 0.5f, -size * 0.5f), center + new Vector2(size * 0.5f, -size * 0.5f), size * 0.16f, hot);
					Line(center + new Vector2(-size * 0.5f, size * 0.5f), center + new Vector2(size * 0.5f, size * 0.5f), size * 0.16f, hot);
					Line(center + new Vector2(-size * 0.5f, -size * 0.5f), center + new Vector2(-size * 0.5f, size * 0.5f), size * 0.16f, hot);
					Line(center + new Vector2(size * 0.5f, -size * 0.5f), center + new Vector2(size * 0.5f, size * 0.5f), size * 0.16f, hot);
					Line(center + new Vector2(-size * 0.5f, size * 0.1f), center + new Vector2(size * 0.5f, -size * 0.1f), size * 0.12f, core);
					break;

				case Element.Air:
					// Three streaks of wind, the middle one longest.
					for (int i = -1; i <= 1; i++)
					{
						float length = size * (i == 0 ? 1.5f : 1f);
						Vector2 at = center + new Vector2(0f, i * size * 0.45f);
						ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, i == 0 ? core : hot, length, size * 0.3f, 0f);
					}

					break;

				case Element.Lightning:
					// A bolt, drawn as three strokes.
					Line(center + new Vector2(size * 0.35f, -size * 0.7f), center + new Vector2(-size * 0.15f, 0f), size * 0.18f, hot);
					Line(center + new Vector2(-size * 0.15f, 0f), center + new Vector2(size * 0.25f, 0f), size * 0.18f, hot);
					Line(center + new Vector2(size * 0.25f, 0f), center + new Vector2(-size * 0.3f, size * 0.7f), size * 0.18f, core);
					break;

				case Element.Void:
					// A hole: a dark eye inside a bright rim.
					ProceduralTextures.Draw(ProceduralTextures.Glow, center, cool, size * 2f);
					ProceduralTextures.Draw(ProceduralTextures.Disc, center, Color.Black, size * 0.9f);
					ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, hot, size * 1.05f);
					break;

				case Element.Light:
					// A four-pointed star.
					Rays(center, size * 1.4f, 4, hot, MathHelper.PiOver4);
					Disc(center, size * 0.3f, core);
					break;

				case Element.Dark:
					// A crescent: a disc with a bite taken out of it.
					Disc(center, size * 0.85f, hot);
					ProceduralTextures.Draw(ProceduralTextures.Disc, center + new Vector2(size * 0.35f, -size * 0.2f), Color.Black, size * 1.3f);
					break;

				case Element.Ice:
					// A six-armed snowflake.
					Rays(center, size * 1.3f, 6, hot, time * 0.15f);
					Disc(center, size * 0.22f, core);
					break;

				case Element.Nebula:
					// A cloud around a ring.
					ProceduralTextures.Draw(ProceduralTextures.Glow, center, cool, size * 2.2f);
					ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, hot, size * 1.4f, 0.45f, time * 0.3f);
					Disc(center, size * 0.3f, core);
					break;

				case Element.Stardust:
					// A star with three lesser ones around it.
					Rays(center, size * 1.2f, 4, hot, 0f);
					Disc(center, size * 0.25f, core);

					for (int i = 0; i < 3; i++)
					{
						float angle = time * 0.4f + MathHelper.TwoPi * i / 3f;
						Disc(center + angle.ToRotationVector2() * size * 1.1f, size * 0.15f, core);
					}

					break;

				case Element.Vortex:
					// Rings winding inward.
					for (int i = 0; i < 3; i++)
					{
						float turn = time * 0.5f + i * 0.8f;
						ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, i == 1 ? core : hot, size * (1.4f - i * 0.4f), 0.4f, turn);
					}

					break;

				default:
					// The null cultist and anything else: an empty ring.
					ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, hot, size * 1.3f);
					break;
			}
		}

		private static void Disc(Vector2 center, float radius, Color color)
		{
			ProceduralTextures.Draw(ProceduralTextures.Disc, center, color, radius * 2f);
		}

		// A triangle standing on its base, pointing up.
		private static void Spike(Vector2 center, float width, float height, Color color, float rotation)
		{
			Texture2D texture = ProceduralTextures.Spike;
			Vector2 scale = new(width / texture.Width, height / texture.Height);
			Main.EntitySpriteDraw(texture, center + new Vector2(0f, height / 2f), null, color, rotation, ProceduralTextures.SpikeBase, scale, SpriteEffects.None, 0);
		}

		private static void Line(Vector2 from, Vector2 to, float thickness, Color color)
		{
			Vector2 span = to - from;
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, from + span / 2f, color, span.Length(), thickness, span.ToRotation());
		}

		// Spokes radiating from a point, as a star or a sun.
		private static void Rays(Vector2 center, float length, int count, Color color, float rotation)
		{
			for (int i = 0; i < count; i++)
			{
				float angle = rotation + MathHelper.Pi * i / count;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, color, length, MathHelper.Max(2f, length * 0.12f), angle);
			}
		}
	}
}
