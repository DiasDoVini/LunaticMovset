using System;
using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// A barrier around the caster. It unmakes hostile shots that reach it and soaks up
	// the damage the caster would take, spending its own health on both, and lasts until
	// that health runs out. The health lives on the player (LunaticFormPlayer), and an
	// arc around the barrier shows how much is left.
	public class RitualShield : ModProjectile
	{
		private const float ShieldRadius = 104f;
		private const int FadeInTicks = 15;
		private const int HitFlashTicks = 10;
		private const int KeepAliveTicks = 2;

		// The health arc: a ring of beads just outside the barrier.
		private const int ArcBeads = 48;
		private const float ArcRadius = ShieldRadius + 16f;
		private const float BeadSize = 9f;

		private static readonly Color ShieldColor = CosmicPalette.Teal;
		private static readonly Color HealthFull = CosmicPalette.Teal;
		private static readonly Color HealthLow = CosmicPalette.EclipseHot;

		public override string Texture => "Terraria/Images/Projectile_0";

		private int Age => (int)Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = KeepAliveTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			LunaticFormPlayer modPlayer = owner.GetModPlayer<LunaticFormPlayer>();

			if (!owner.active || owner.dead || !modPlayer.CastsCosmic)
			{
				modPlayer.ClearBarrier();
				Projectile.Kill();
				return;
			}

			if (modPlayer.BarrierHealth <= 0)
			{
				Projectile.Kill();
				return;
			}

			Projectile.timeLeft = KeepAliveTicks;
			Projectile.Center = owner.Center;
			Projectile.velocity = Vector2.Zero;
			Projectile.localAI[0]++;

			BlockHostileShots(modPlayer);
			Lighting.AddLight(Projectile.Center, 0.3f, 0.6f, 0.8f);

			// A glass dome: everything inside is magnified and the rim catches the light.
			float opacity = FadeIn;
			SpellDistortionSystem.Add(Projectile.Center, ShieldRadius, 0.22f * opacity, DistortionKind.Bulge, 0f, ShieldColor, 0.35f * opacity);
		}

		private float FadeIn => MathHelper.Clamp(Age / (float)FadeInTicks, 0f, 1f);

		private void BlockHostileShots(LunaticFormPlayer modPlayer)
		{
			foreach (Projectile other in Main.ActiveProjectiles)
			{
				if (!other.hostile || other.damage <= 0)
				{
					continue;
				}

				if (Vector2.Distance(other.Center, Projectile.Center) > ShieldRadius)
				{
					continue;
				}

				for (int i = 0; i < 8; i++)
				{
					Dust dust = Dust.NewDustDirect(other.position, other.width, other.height, CosmicPalette.Dust(Main.rand.Next(3)));
					dust.noGravity = true;
					dust.velocity *= 1.4f;
				}

				SoundEngine.PlaySound(SoundID.Item27, other.Center);

				// Only the owner's copy spends health, so it isn't counted once per client.
				if (Projectile.owner == Main.myPlayer)
				{
					modPlayer.AbsorbDamage(ShotDamage(other));
				}

				other.Kill();

				if (modPlayer.BarrierHealth <= 0)
				{
					return;
				}
			}
		}

		// Hostile projectiles hit harder on the higher difficulties than their stored damage.
		private static int ShotDamage(Projectile shot)
		{
			int multiplier = Main.masterMode ? 3 : Main.expertMode ? 2 : 1;
			return shot.damage * multiplier;
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 30; i++)
			{
				Vector2 velocity = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(3f, 9f);
				Dust dust = Dust.NewDustPerfect(Projectile.Center + velocity * 10f, CosmicPalette.Dust(i), velocity, 0, Color.White, 1.6f);
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			LunaticFormPlayer modPlayer = Main.player[Projectile.owner].GetModPlayer<LunaticFormPlayer>();
			float opacity = FadeIn;

			if (opacity <= 0f || modPlayer.BarrierMaxHealth <= 0)
			{
				return false;
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			float spin = Age * 0.03f;

			// The barrier flares when it takes a hit.
			uint sinceHit = Main.GameUpdateCount - modPlayer.BarrierHitTick;
			float flash = modPlayer.BarrierHitTick > 0 && sinceHit < HitFlashTicks ? 1f - sinceHit / (float)HitFlashTicks : 0f;
			float strength = opacity * (1f + flash);

			DrawBubble(center, strength, spin);
			MagicCircle.Draw(center, ShieldRadius, ShieldColor, spin, 0.8f * opacity, points: 4);
			DrawHealth(center, modPlayer, opacity);

			return false;
		}

		// An energy bubble: a faint fill brightening toward its rim, a crisp edge, and two
		// tilted bands turning over it so it reads as a sphere.
		private static void DrawBubble(Vector2 center, float strength, float spin)
		{
			Color glow = ProceduralTextures.Additive(ShieldColor);
			float diameter = ShieldRadius * 2f;

			ProceduralTextures.Draw(ProceduralTextures.Shell, center, glow * (0.35f * strength), diameter);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, glow * (0.9f * strength), diameter * 1.02f);
			ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, glow * (0.35f * strength), diameter, 0.3f, spin * 0.7f);
			ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, glow * (0.35f * strength), diameter, 0.3f, -spin * 0.5f + MathHelper.PiOver2);
		}

		// Beads around the barrier, lit clockwise from the top in proportion to its health,
		// shifting from cyan to red as it weakens, with the number beneath.
		private static void DrawHealth(Vector2 center, LunaticFormPlayer modPlayer, float opacity)
		{
			float fraction = MathHelper.Clamp(modPlayer.BarrierHealth / (float)modPlayer.BarrierMaxHealth, 0f, 1f);
			Color lit = Color.Lerp(HealthLow, HealthFull, fraction);
			int litBeads = (int)Math.Ceiling(fraction * ArcBeads);

			for (int i = 0; i < ArcBeads; i++)
			{
				float angle = -MathHelper.PiOver2 + MathHelper.TwoPi * i / ArcBeads;
				Vector2 position = center + angle.ToRotationVector2() * ArcRadius;
				bool on = i < litBeads;
				Color color = on ? ProceduralTextures.Additive(lit) * opacity : Color.Black * (0.45f * opacity);

				ProceduralTextures.Draw(ProceduralTextures.Disc, position, color, on ? BeadSize : BeadSize * 0.7f);
			}

			string text = $"{modPlayer.BarrierHealth}/{modPlayer.BarrierMaxHealth}";
			string stats = Language.GetTextValue("Mods.LunaticMovset.LunarForm.BarrierStats", (modPlayer.BarrierResistance * 100f).ToString("0"), modPlayer.BarrierDefense);
			Utils.DrawBorderString(Main.spriteBatch, text, center + new Vector2(0f, ArcRadius + 14f), lit * opacity, 0.75f, 0.5f, 0.5f);
			Utils.DrawBorderString(Main.spriteBatch, stats, center + new Vector2(0f, ArcRadius + 30f), Color.LightGray * opacity, 0.6f, 0.5f, 0.5f);
		}
	}
}
