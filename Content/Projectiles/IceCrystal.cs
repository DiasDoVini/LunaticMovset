using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// A mote of starlight in the cultist's colours that falls from above the target area and leans toward
	// whatever is closest on the way down, bursting open on whatever it hits.
	public class IceCrystal : ModProjectile
	{
		// Drawn entirely in PreDraw; no sprite is shipped, so this points at an empty vanilla texture.
		public override string Texture => "Terraria/Images/Projectile_0";

		private const float FallAcceleration = 0.28f;
		private const float MaxFallSpeed = 15f;
		private const float HomingRange = 320f;
		private const float HomingStrength = 0.04f;

		// Drawn procedurally: a small orb of night sky while falling, then a quick burst.
		private const int BurstTicks = 12;
		private const float MoteRadius = 8f;
		private const float BurstRadius = 40f;

		private static readonly Color Amber = CosmicPalette.Teal;
		private static readonly Color Ember = CosmicPalette.Violet;
		private static readonly Color Flare = CosmicPalette.Star;

		// ai[0]: 0 falling, 1 bursting.
		private bool Bursting => Projectile.ai[0] == 1f;

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			// Endless so a hit starts the burst instead of killing the projectile outright.
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			if (Bursting)
			{
				Projectile.velocity = Vector2.Zero;

				// frameCounter counts the burst's ticks.
				if (++Projectile.frameCounter >= BurstTicks)
				{
					Projectile.Kill();
				}

				return;
			}

			Projectile.localAI[0]++;

			if (Projectile.velocity.Y < MaxFallSpeed)
			{
				Projectile.velocity.Y += FallAcceleration;
			}

			NPC target = FindTarget();

			if (target != null)
			{
				Vector2 toTarget = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, toTarget * Projectile.velocity.Length(), HomingStrength);
			}

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, CosmicPalette.Dust(Projectile.identity), -Projectile.velocity * 0.15f, 0, Color.White, 0.9f);
				dust.noGravity = true;
			}

			Lighting.AddLight(Projectile.Center, 0.75f, 0.5f, 0.15f);
		}

		private NPC FindTarget()
		{
			NPC target = null;
			float bestDist = HomingRange;

			foreach (NPC npc in Main.npc)
			{
				if (!npc.active || npc.friendly || !npc.CanBeChasedBy(Projectile))
				{
					continue;
				}

				float dist = Vector2.Distance(npc.Center, Projectile.Center);

				if (dist < bestDist)
				{
					bestDist = dist;
					target = npc;
				}
			}

			return target;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			Burst();
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Burst();
			return false;
		}

		private void Burst()
		{
			if (Bursting)
			{
				return;
			}

			Projectile.ai[0] = 1f;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.velocity = Vector2.Zero;
			Projectile.frameCounter = 0;
			Projectile.netUpdate = true;

			// The rain fires a steady stream, so only some bursts make noise.
			if (Main.rand.NextBool(4))
			{
				SoundEngine.PlaySound(SoundID.Item10, Projectile.Center);
			}

			for (int i = 0; i < 6; i++)
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, CosmicPalette.Dust(i));
				dust.noGravity = true;
				dust.velocity *= 1.6f;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;

			if (Bursting)
			{
				ProceduralFx.DrawBlast(center, BurstRadius, Projectile.frameCounter / (float)BurstTicks, Amber, Ember, Flare);
			}
			else
			{
				ProceduralFx.DrawOrb(center, MoteRadius, Amber, Ember, Flare, Projectile.localAI[0]);
				CosmicFill.Begin();
				CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White, MoteRadius * 2.6f);
				CosmicFill.End();
			}

			return false;
		}
	}
}
