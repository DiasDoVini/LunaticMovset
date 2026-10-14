using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// Draws a black hole from generated shapes, sized by its horizon radius, so the planet
	// spell, the energy sphere and the supernova's collapse share one look. Draw in three
	// passes: Behind (glows and the far half of the accretion disk), Core (the horizon and
	// its rings), then Front (the near half of the disk crossing over the hole), with the
	// caller's own drawing in between if it has any. The palette defaults to the planet's
	// ember and violet, and callers may pass their own.
	public static class BlackHoleRenderer
	{
		public static readonly Color DiskHot = new Color(255, 170, 90);
		public static readonly Color DiskCool = new Color(170, 90, 255);
		public static readonly Color PhotonColor = new Color(255, 235, 200);

		private const float DiskTilt = -0.35f;
		private const float DiskFlatten = 0.32f;

		// Accretion disk span, as multiples of the horizon's diameter.
		private const float DiskOuterExtent = 3.4f;
		private const float DiskInnerExtent = 2.5f;

		// Orbiting sparks, their ring radius and size relative to the horizon.
		private const int SparkCount = 30;
		private const float SparkOrbit = 2.5f;
		private const float SparkScalePerHorizon = 1f / 37.4f;

		private static Asset<Texture2D> spark;

		// The pulse and orbit are driven by the caller's age in ticks; opacity fades the
		// whole hole in or out.
		public static void DrawBehind(Vector2 center, float horizon, float age, Color? hot = null, Color? cool = null, float opacity = 1f)
		{
			Color hotColor = hot ?? DiskHot;
			Color coolColor = cool ?? DiskCool;
			float pulse = Pulse(age) * opacity;

			// A wide cool glow, then a tighter hot one hugging the event horizon.
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(coolColor) * (0.4f * pulse), horizon * 9f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(hotColor) * (0.5f * pulse), horizon * 4.5f);

			DrawAccretionDisk(center, horizon, pulse, hotColor, coolColor, front: false);
			DrawSparks(center, horizon, age, hotColor, coolColor, opacity, front: false);
		}

		public static void DrawCore(Vector2 center, float horizon, float age, Color? hot = null, Color? photon = null, float opacity = 1f)
		{
			float pulse = Pulse(age) * opacity;

			// Light from behind the hole, bent around it into a ring just outside the horizon.
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(hot ?? DiskHot) * (0.55f * pulse), horizon * 2.5f);

			ProceduralTextures.Draw(ProceduralTextures.Disc, center, Color.Black * opacity, horizon * 2.04f);

			// The photon sphere: a thin, white-hot edge right on the horizon.
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(photon ?? PhotonColor) * (0.9f * pulse), horizon * 2.12f);
		}

		public static void DrawFront(Vector2 center, float horizon, float age, Color? hot = null, Color? cool = null, float opacity = 1f)
		{
			Color hotColor = hot ?? DiskHot;
			Color coolColor = cool ?? DiskCool;

			DrawAccretionDisk(center, horizon, Pulse(age) * opacity, hotColor, coolColor, front: true);
			DrawSparks(center, horizon, age, hotColor, coolColor, opacity, front: true);
		}

		private static float Pulse(float age) => 0.85f + 0.15f * (float)Math.Sin(age * 0.1f);

		// A flattened, tilted ring: the far half (the texture's upper half) sits behind the
		// horizon and the near half crosses in front of it. A cool outer band under a hot,
		// tighter inner band gives the disk its temperature gradient.
		private static void DrawAccretionDisk(Vector2 center, float horizon, float pulse, Color hot, Color cool, bool front)
		{
			Texture2D ring = ProceduralTextures.DiskRing;
			Rectangle half = front ? ProceduralTextures.LowerHalf : ProceduralTextures.UpperHalf;
			Vector2 origin = front ? ProceduralTextures.LowerHalfOrigin : ProceduralTextures.UpperHalfOrigin;
			float brightness = (front ? 1f : 0.75f) * pulse;

			float outer = ProceduralTextures.ScaleFor(horizon * 2f * DiskOuterExtent);
			float inner = ProceduralTextures.ScaleFor(horizon * 2f * DiskInnerExtent);

			Main.EntitySpriteDraw(ring, center, half, ProceduralTextures.Additive(cool) * (0.8f * brightness), DiskTilt, origin, new Vector2(outer, outer * DiskFlatten), SpriteEffects.None, 0);
			Main.EntitySpriteDraw(ring, center, half, ProceduralTextures.Additive(hot) * (0.9f * brightness), DiskTilt, origin, new Vector2(inner, inner * DiskFlatten), SpriteEffects.None, 0);
		}

		// Sparks orbit on the same tilted ring. The half dipping toward the viewer is drawn
		// after the hole and the far half before it, which sells the disk as 3D.
		private static void DrawSparks(Vector2 center, float horizon, float age, Color hot, Color cool, float opacity, bool front)
		{
			spark ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/Particle_White_Shine_4_Point_Star", AssetRequestMode.ImmediateLoad);

			Texture2D texture = spark.Value;
			float radius = horizon * SparkOrbit;
			float size = horizon * SparkScalePerHorizon;
			float time = age * 0.06f;

			for (int i = 0; i < SparkCount; i++)
			{
				float angle = time + MathHelper.TwoPi * i / SparkCount;
				float depth = (float)Math.Sin(angle);

				if (depth > 0f != front)
				{
					continue;
				}

				Vector2 offset = new Vector2((float)Math.Cos(angle), depth * DiskFlatten).RotatedBy(DiskTilt) * radius;
				Color color = Color.Lerp(hot, cool, (i % 3) / 2f) * ((0.55f + 0.45f * Math.Abs(depth)) * opacity);
				float scale = size * (0.28f + 0.12f * (float)Math.Sin(angle * 3f + time));

				Main.EntitySpriteDraw(texture, center + offset, null, color, angle, texture.Size() / 2f, scale, SpriteEffects.None, 0);
			}
		}
	}
}
