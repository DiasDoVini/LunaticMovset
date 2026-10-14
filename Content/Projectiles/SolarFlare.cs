using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The solar world swells and then erupts, hurling everything around it outward
	// and setting it alight.
	public class SolarFlare : ModProjectile
	{
		public const int ChargeTicks = 80;
		public const int BurstTicks = 38;

		private const float BlastRadius = 660f;
		private const float RepelStrength = 22f;
		private const float PlanetDiameter = 134f;
		private const int BurnSeconds = 6;

		private static readonly Color FlareOrange = new Color(255, 150, 50);
		private static readonly Color FlareRed = new Color(230, 60, 30);
		private static readonly Color FlareCore = new Color(255, 240, 190);

		private bool Bursting => Projectile.timeLeft <= BurstTicks;

		private float BurstProgress => 1f - Projectile.timeLeft / (float)BurstTicks;

		// ai[0]: the wind-up before erupting, shortened by the caster; ChargeTicks if unset.
		private int ChargeDuration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : ChargeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = ChargeDuration + BurstTicks;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = ChargeTicks + BurstTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = BurstTicks;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			if (Projectile.timeLeft == BurstTicks)
			{
				Erupt();
			}

			if (!Bursting)
			{
				RadiateDust();
			}

			float glow = Bursting ? 1.6f : 0.8f;
			Lighting.AddLight(Projectile.Center, 1f * glow, 0.5f * glow, 0.15f * glow);

			Warp();
		}

		// The air shimmers with heat and the star's glare bends the view as it swells;
		// the eruption then sends a heavy shockwave across the whole blast.
		private void Warp()
		{
			Color flame = new Color(255, 140, 50);

			if (Bursting)
			{
				SpellDistortionSystem.Add(Projectile.Center, BlastRadius * 1.25f, 35f, DistortionKind.Shockwave, BurstProgress, flame, 0.18f);
				SpellDistortionSystem.Add(Projectile.Center, BlastRadius * 0.6f, 2.5f * (1f - BurstProgress), DistortionKind.Heat, 0f, flame, 0.15f);
				return;
			}

			float charge = 1f - (Projectile.timeLeft - BurstTicks) / (float)ChargeDuration;
			float size = MathHelper.Lerp(0.4f, 1.3f, 1f - Projectile.timeLeft / (float)(ChargeDuration + BurstTicks));

			SpellDistortionSystem.Add(Projectile.Center, BlastRadius * 0.55f, 1f + 2f * charge, DistortionKind.Heat, 0f, flame, 0.1f * charge);
			SpellDistortionSystem.Add(Projectile.Center, PlanetDiameter * size * 1.3f, 0.18f * charge, DistortionKind.Bulge, 0f, flame, 0.12f * charge);
		}

		// Solar throws things away, so its build-up sprays outward instead of being
		// sucked in like the nebula's.
		private void RadiateDust()
		{
			for (int i = 0; i < 8; i++)
			{
				float distance = BlastRadius * Main.rand.NextFloat(0.35f, 0.85f);
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(distance, distance);

				Dust dust = Dust.NewDustPerfect(spawn, DustID.SolarFlare, Vector2.Zero, 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
				dust.velocity = (spawn - Projectile.Center).SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(6f, 13f);
			}
		}

		private void Erupt()
		{
			Projectile.friendly = true;
			SoundEngine.PlaySound(SoundID.Item74, Projectile.Center);

			for (int i = 0; i < 120; i++)
			{
				Vector2 outward = Main.rand.NextVector2CircularEdge(1f, 1f);
				Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.SolarFlare, outward * Main.rand.NextFloat(12f, 34f), 0, Color.White, 1.8f);
				dust.noGravity = true;
			}

			ShoveEnemiesOut();
		}

		private void ShoveEnemiesOut()
		{
			foreach (NPC npc in Main.npc)
			{
				if (!npc.active || npc.friendly || npc.boss || npc.knockBackResist <= 0f || npc.dontTakeDamage)
				{
					continue;
				}

				float distance = Vector2.Distance(npc.Center, Projectile.Center);

				if (distance > BlastRadius)
				{
					continue;
				}

				Vector2 outward = (npc.Center - Projectile.Center).SafeNormalize(-Vector2.UnitY);
				float falloff = 1f - distance / BlastRadius;

				npc.velocity = outward * RepelStrength * falloff * npc.knockBackResist;
				npc.AddBuff(BuffID.OnFire, BurnSeconds * 60);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (!Bursting)
			{
				return false;
			}

			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(BlastRadius * 2f)));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 screenCenter = Projectile.Center - Main.screenPosition;
			Texture2D planet = TextureAssets.Projectile[Type].Value;
			int age = ChargeDuration + BurstTicks - Projectile.timeLeft;
			float spin = age * 0.01f;

			float size = Bursting ? MathHelper.Lerp(1.3f, 0f, BurstProgress) : MathHelper.Lerp(0.4f, 1.3f, 1f - Projectile.timeLeft / (float)(ChargeDuration + BurstTicks));
			float diameter = size * PlanetDiameter;

			// A flickering corona and slow-turning flares around the swelling star.
			float flicker = 0.9f + 0.1f * (float)System.Math.Sin(age * 0.4f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, screenCenter, ProceduralTextures.Additive(FlareRed) * 0.45f, diameter * 3.6f * flicker);
			ProceduralTextures.Draw(ProceduralTextures.Glow, screenCenter, ProceduralTextures.Additive(FlareOrange) * 0.7f, diameter * 2f * flicker);

			for (int i = 0; i < 3; i++)
			{
				float angle = spin * 2f + MathHelper.Pi / 3f * i;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, screenCenter, ProceduralTextures.Additive(FlareCore) * 0.5f, diameter * 3.2f, diameter * 0.12f, angle);
			}

			Main.EntitySpriteDraw(planet, screenCenter, null, Color.White, spin, planet.Size() / 2f, diameter / planet.Width, SpriteEffects.None, 0);

			if (Bursting)
			{
				ProceduralFx.DrawBlast(screenCenter, BlastRadius, BurstProgress, FlareOrange, FlareRed, FlareCore, rays: 8);
			}

			return false;
		}
	}
}
