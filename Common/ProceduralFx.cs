using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace LunaticMovset.Common
{
	// Energy effects built from ProceduralTextures, shared by the spells: beams, orbs and
	// blasts. Positions are in screen space. Colours are added onto the scene, except a
	// dark core, which is painted so it can read as a void.
	public static class ProceduralFx
	{
		private const int BeamPulses = 5;

		private static Color Glow(Color color) => ProceduralTextures.Additive(color);

		// Dark colours cannot brighten anything, so they are painted instead of added.
		private static Color CoreTint(Color core) => core.R + core.G + core.B < 120 ? core : Glow(core);

		// A straight beam: a wide soft halo, the body, a bright core, a flare at the muzzle
		// and a glow at the end, with pulses of light running down its length.
		public static void DrawBeam(Vector2 start, Vector2 direction, float length, float width, Color outer, Color core, float time, float opacity = 1f)
		{
			if (length <= 0f || width <= 0f || opacity <= 0f)
			{
				return;
			}

			float rotation = direction.ToRotation();
			float throb = 0.92f + 0.08f * (float)Math.Sin(time * 0.5f);
			Vector2 end = start + direction * length;

			DrawStrip(start, rotation, length, width * 2.4f, Glow(outer) * (0.35f * opacity));
			DrawStrip(start, rotation, length, width * throb, Glow(outer) * (0.9f * opacity));
			DrawStrip(start, rotation, length, width * 0.38f * throb, CoreTint(core) * opacity);

			for (int i = 0; i < BeamPulses; i++)
			{
				float along = (time * 0.035f + i / (float)BeamPulses) % 1f;
				Vector2 point = start + direction * (along * length);
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, point, Glow(core) * (0.5f * opacity), width * 2.2f, width * 0.9f, rotation);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, start, Glow(outer) * (0.8f * opacity), width * 3f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, start, CoreTint(core) * opacity, width * 1.3f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, end, Glow(outer) * (0.7f * opacity), width * 2.4f);
		}

		private static void DrawStrip(Vector2 start, float rotation, float length, float width, Color color)
		{
			Vector2 origin = new Vector2(0f, ProceduralTextures.BandWidth / 2f);
			Vector2 scale = new Vector2(length / ProceduralTextures.BandLength, width / ProceduralTextures.BandWidth);
			Main.EntitySpriteDraw(ProceduralTextures.Band, start, null, color, rotation, origin, scale, SpriteEffects.None, 0);
		}

		// A glowing sphere: a two-tone corona, an opaque body coloured at the rim with a
		// white-hot centre, and a bright edge. Flares add a four-point glint.
		public static void DrawOrb(Vector2 center, float radius, Color hot, Color cool, Color core, float time, bool flares = false, float opacity = 1f)
		{
			float flicker = 0.9f + 0.1f * (float)Math.Sin(time * 0.45f);
			float diameter = radius * 2f;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(cool) * (0.4f * opacity), diameter * 2.2f * flicker);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(hot) * (0.7f * opacity), diameter * 1.2f * flicker);
			ProceduralTextures.Draw(ProceduralTextures.Disc, center, hot * opacity, diameter);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, CoreTint(core) * opacity, diameter * 1.05f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(core) * (0.8f * opacity), diameter * 1.1f);

			if (!flares)
			{
				return;
			}

			float spin = time * 0.06f;

			for (int i = 0; i < 2; i++)
			{
				float angle = spin + MathHelper.PiOver2 * i;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(Color.White) * (0.8f * opacity), diameter * 2.6f, diameter * 0.12f, angle);
			}
		}

		// An explosion at a given progress: a shell with a crisp front, a spreading remnant
		// glow, rays from the centre and a flash that contracts as it fades.
		public static void DrawBlast(Vector2 center, float radius, float progress, Color hot, Color cool, Color core, int rays = 4)
		{
			float fade = 1f - progress;
			float eased = 1f - fade * fade;
			float front = radius * eased;

			ProceduralTextures.Draw(ProceduralTextures.Shell, center, Glow(hot) * (0.75f * fade), front * 2f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(core) * (0.85f * fade), front * 2f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(cool) * (0.45f * fade), front * 1.3f);

			for (int i = 0; i < rays; i++)
			{
				float angle = MathHelper.Pi / rays * i + 0.2f;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(i % 2 == 0 ? core : hot) * (0.8f * fade * fade), front * 1.6f, radius * 0.08f * fade + 4f, angle);
			}

			float flash = MathHelper.Lerp(radius * 1.2f, radius * 0.3f, progress);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(core) * (fade * fade), flash);
		}
	}
}
