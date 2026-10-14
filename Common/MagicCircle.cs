using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;

namespace LunaticMovset.Common
{
	// A magic circle built from generated lines and rings instead of a sprite: a double
	// outer ring banded with rune ticks, nodes on the outer ring joined into a star, and
	// a counter-turning inner ring with its own polygon around a small core.
	//
	// Draws go through an emitter so the same circle can be drawn straight to the screen
	// or queued into a player's draw cache.
	public static class MagicCircle
	{
		private const int RuneTicks = 28;
		private const float OuterBand = 0.88f;
		private const float StarRadius = 0.86f;
		private const float InnerRadius = 0.5f;
		private const float CoreRadius = 0.16f;
		private const float NodeRadius = 0.075f;

		// The photon ring texture peaks at 93% of its radius; scaling by this puts the
		// bright band exactly on the requested radius.
		private const float RingPeak = 0.93f;

		public static void Draw(Vector2 center, float radius, Color color, float rotation, float opacity, int points = 6)
		{
			Draw(Main.EntitySpriteDraw, center, radius, color, rotation, opacity, points);
		}

		public static void Draw(Action<DrawData> emit, Vector2 center, float radius, Color color, float rotation, float opacity, int points = 6)
		{
			Draw(emit, center, radius, color, color, color, rotation, opacity, points);
		}

		// In three colours: the rings, the lines of the star and polygon, and the runes, nodes
		// and core.
		public static void Draw(Vector2 center, float radius, Color rings, Color lines, Color runes, float rotation, float opacity, int points = 6)
		{
			Draw(Main.EntitySpriteDraw, center, radius, rings, lines, runes, rotation, opacity, points);
		}

		public static void Draw(Action<DrawData> emit, Vector2 center, float radius, Color rings, Color lines, Color runes, float rotation, float opacity, int points = 6)
		{
			if (opacity <= 0f || radius <= 0f)
			{
				return;
			}

			Color glow = ProceduralTextures.Additive(rings) * opacity;
			Color lineGlow = ProceduralTextures.Additive(lines) * opacity;
			Color runeGlow = ProceduralTextures.Additive(runes) * opacity;
			float thickness = Math.Max(1.5f, radius * 0.014f);

			// A faint fill so the circle reads against busy backgrounds.
			Shape(emit, ProceduralTextures.Glow, center, glow * 0.25f, radius * 2.2f);

			Ring(emit, center, radius, glow);
			Ring(emit, center, radius * OuterBand, glow * 0.8f);
			RuneBand(emit, center, radius, rotation, thickness, runeGlow);

			// Nodes on the outer band, joined into a star that turns with it.
			Vector2[] nodes = PointsOnCircle(center, radius * StarRadius, points, rotation);
			int skip = points >= 5 ? 2 : 1;

			for (int i = 0; i < points; i++)
			{
				Line(emit, nodes[i], nodes[(i + skip) % points], thickness, lineGlow * 0.85f);
				Ring(emit, nodes[i], radius * NodeRadius, runeGlow);
			}

			// The inner ring turns the other way, carrying a simpler polygon.
			float innerRotation = -rotation * 1.6f;
			Ring(emit, center, radius * InnerRadius, glow * 0.9f);
			Vector2[] inner = PointsOnCircle(center, radius * InnerRadius, Math.Max(3, points / 2 + 1), innerRotation);

			for (int i = 0; i < inner.Length; i++)
			{
				Line(emit, inner[i], inner[(i + 1) % inner.Length], thickness, lineGlow * 0.7f);
				Line(emit, inner[i], center, thickness * 0.6f, lineGlow * 0.35f);
			}

			Ring(emit, center, radius * CoreRadius, runeGlow);
			Shape(emit, ProceduralTextures.Glow, center, lineGlow * 0.8f, radius * CoreRadius * 2.4f);
		}

		// Short radial marks between the two outer rings, with dots between them.
		private static void RuneBand(Action<DrawData> emit, Vector2 center, float radius, float rotation, float thickness, Color glow)
		{
			float inner = radius * (OuterBand + 0.02f);
			float outer = radius * 0.98f;

			for (int i = 0; i < RuneTicks; i++)
			{
				float angle = rotation * 0.5f + MathHelper.TwoPi * i / RuneTicks;
				Vector2 direction = angle.ToRotationVector2();

				if (i % 2 == 0)
				{
					Line(emit, center + direction * inner, center + direction * outer, thickness, glow * 0.7f);
				}
				else
				{
					Shape(emit, ProceduralTextures.Glow, center + direction * (inner + outer) / 2f, glow * 0.8f, thickness * 3.5f);
				}
			}
		}

		private static Vector2[] PointsOnCircle(Vector2 center, float radius, int count, float rotation)
		{
			Vector2[] points = new Vector2[count];

			for (int i = 0; i < count; i++)
			{
				float angle = rotation - MathHelper.PiOver2 + MathHelper.TwoPi * i / count;
				points[i] = center + angle.ToRotationVector2() * radius;
			}

			return points;
		}

		private static void Ring(Action<DrawData> emit, Vector2 center, float radius, Color color)
		{
			Shape(emit, ProceduralTextures.PhotonRing, center, color, radius * 2f / RingPeak);
		}

		private static void Shape(Action<DrawData> emit, Texture2D texture, Vector2 center, Color color, float diameter)
		{
			emit(new DrawData(texture, center, null, color, 0f, ProceduralTextures.Origin, ProceduralTextures.ScaleFor(diameter), SpriteEffects.None, 0f));
		}

		public static void Line(Action<DrawData> emit, Vector2 from, Vector2 to, float thickness, Color color)
		{
			Vector2 span = to - from;
			float length = span.Length();

			if (length < 0.5f)
			{
				return;
			}

			Vector2 origin = new Vector2(0f, ProceduralTextures.BandWidth / 2f);
			Vector2 scale = new Vector2(length / ProceduralTextures.BandLength, thickness * 2f / ProceduralTextures.BandWidth);
			emit(new DrawData(ProceduralTextures.Band, from, null, color, span.ToRotation(), origin, scale, SpriteEffects.None, 0f));
		}
	}
}
