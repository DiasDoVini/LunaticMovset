using System;
using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The cultist's star seal: a magic circle swells at the target point, then opens and
	// releases a ring of stars that hunt down enemies, confusing and weakening them. The
	// seal itself deals no damage; Projectile.damage is what it hands to its stars.
	public class RitualCircle : ModProjectile
	{
		public const int ChargeTicks = 60;
		public const int ReleaseTicks = 28;

		private const float SealRadius = 190f;
		private const float MinSeal = 0.25f;
		private const float StarDamageRatio = 0.45f;
		private const int MinStars = 8;
		private const int MaxStars = 14;
		private const float StarLaunchSpeed = 9f;

		// Drawn procedurally; the sprite only satisfies the texture every projectile needs.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Ritual/Misc_RitualOuter";

		private bool Releasing => Projectile.timeLeft <= ReleaseTicks;

		private float ChargeProgress => MathHelper.Clamp((ChargeDuration + ReleaseTicks - Projectile.timeLeft) / (float)ChargeDuration, 0f, 1f);

		// ai[0]: the wind-up before opening, shortened by the caster; ChargeTicks if unset.
		private int ChargeDuration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : ChargeTicks;

		// Its light drifts through the nebula's colours.
		private static Color SealColor => CosmicPalette.Nebula();

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = ChargeDuration + ReleaseTicks;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = ChargeTicks + ReleaseTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			if (Projectile.timeLeft == ReleaseTicks)
			{
				ReleaseStars();
			}

			Color glow = SealColor;
			float intensity = Releasing ? 1.4f : ChargeProgress;
			Lighting.AddLight(Projectile.Center, glow.R / 255f * intensity, glow.G / 255f * intensity, glow.B / 255f * intensity);
		}

		private void ReleaseStars()
		{
			SoundEngine.PlaySound(SoundID.Item105, Projectile.Center);
			SpellDistortionSystem.AddPulse(Projectile.Center, SealRadius * 2f, 20f, 20, SealColor, 0.25f);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			float progress = Main.player[Projectile.owner].GetModPlayer<LunaticFormPlayer>().PoolProgress;
			int count = (int)MathHelper.Lerp(MinStars, MaxStars, progress);
			int damage = (int)(Projectile.damage * StarDamageRatio);

			for (int i = 0; i < count; i++)
			{
				// The stars leave from the seal's rim, spreading outward.
				Vector2 direction = (MathHelper.TwoPi * i / count).ToRotationVector2();
				Vector2 spawn = Projectile.Center + direction * SealRadius * 0.86f;
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawn, direction * StarLaunchSpeed, ModContent.ProjectileType<SealStar>(), damage, 1f, Projectile.owner, 0f);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 screenCenter = Projectile.Center - Main.screenPosition;
			float spin = Projectile.timeLeft * 0.02f;
			float scale;
			float alpha;

			if (Releasing)
			{
				// The seal flares open as it lets the stars go, then fades.
				float release = 1f - Projectile.timeLeft / (float)ReleaseTicks;
				scale = MathHelper.Lerp(1f, 1.3f, release);
				alpha = 1f - release;
			}
			else
			{
				scale = MathHelper.Lerp(MinSeal, 1f, ChargeProgress);
				alpha = MathHelper.Clamp(ChargeProgress * 2f, 0f, 1f);
			}

			// A nebula glow gathers under the seal as it charges.
			float glowStrength = Releasing ? alpha : ChargeProgress;
			Color glow = ProceduralTextures.Additive(SealColor) * (0.45f * glowStrength);
			ProceduralTextures.Draw(ProceduralTextures.Glow, screenCenter, glow, SealRadius * 2.2f * Math.Max(scale, ChargeProgress));

			// A pool of the cultist's night sky inside the seal.
			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, screenCenter, Color.White * (0.95f * alpha), SealRadius * 2.1f * scale);
			CosmicFill.End();

			// Teal rings, magenta star and gold runes, with a smaller seal turning against it.
			MagicCircle.Draw(screenCenter, SealRadius * scale, CosmicPalette.Teal, CosmicPalette.Magenta, CosmicPalette.Gold, spin, alpha, points: 6);
			MagicCircle.Draw(screenCenter, SealRadius * 0.45f * scale, CosmicPalette.Violet, CosmicPalette.Teal, CosmicPalette.Star, -spin * 1.8f, alpha * 0.8f, points: 5);

			return false;
		}
	}
}
