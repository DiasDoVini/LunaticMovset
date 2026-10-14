using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The stardust world thickens space around it: anything caught inside crawls.
	public class StardustField : ModProjectile
	{
		public const int LifeTicks = 480;

		private const float FieldRadius = 660f;
		private const float SlowFactor = 0.42f;
		private const float PlanetDiameter = 106f;
		private const int OrbitingStars = 9;
		private const float StarOrbit = 560f;
		private const int FadeTicks = 20;

		private Asset<Texture2D>[] stars;

		// ai[0]: how long the field lasts, scaled by the caster; LifeTicks if unset.
		private int Duration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : LifeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = Duration;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			SlowEnemies();
			SlowHostileShots();
			DriftDust();
			Lighting.AddLight(Projectile.Center, 0.3f, 0.5f, 0.9f);

			// Time runs thick here: slow waves spread through the field like still water.
			SpellDistortionSystem.Add(Projectile.Center, FieldRadius, 6f * Opacity(), DistortionKind.Ripple, 0f, new Color(120, 170, 255), 0.12f * Opacity());
		}

		private void SlowEnemies()
		{
			foreach (NPC npc in Main.npc)
			{
				if (!npc.active || npc.friendly || npc.boss || npc.dontTakeDamage)
				{
					continue;
				}

				if (Vector2.Distance(npc.Center, Projectile.Center) > FieldRadius)
				{
					continue;
				}

				npc.velocity *= SlowFactor;

				if (Main.rand.NextBool(6))
				{
					Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.YellowStarfish);
					dust.noGravity = true;
					dust.velocity *= 0.2f;
				}
			}
		}

		// Shots are held back by position rather than by scaling their velocity: many
		// projectiles reset their velocity every tick, and the ones that don't would
		// otherwise decay to a standstill. Pulling each one back along its path keeps its
		// speed intact, so it only crawls while inside and resumes once it leaves.
		private void SlowHostileShots()
		{
			foreach (Projectile shot in Main.ActiveProjectiles)
			{
				if (!shot.hostile || shot.friendly || shot.velocity == Vector2.Zero)
				{
					continue;
				}

				if (Vector2.Distance(shot.Center, Projectile.Center) > FieldRadius)
				{
					continue;
				}

				// A shot with extra updates moves its velocity several times per tick.
				shot.position -= shot.velocity * (1f - SlowFactor) * (1 + shot.extraUpdates);

				if (Main.rand.NextBool(8))
				{
					Dust dust = Dust.NewDustDirect(shot.position, shot.width, shot.height, DustID.YellowStarfish);
					dust.noGravity = true;
					dust.velocity *= 0.2f;
				}
			}
		}

		private void DriftDust()
		{
			for (int i = 0; i < 6; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2Circular(FieldRadius, FieldRadius);
				Dust dust = Dust.NewDustPerfect(spawn, DustID.BlueTorch, Vector2.Zero, 0, Color.White, Main.rand.NextFloat(0.9f, 1.5f));
				dust.noGravity = true;
				dust.velocity = Main.rand.NextVector2Circular(0.6f, 0.6f);
			}
		}

		private float Opacity()
		{
			int age = Duration - Projectile.timeLeft;
			float growth = MathHelper.Clamp(age / (float)FadeTicks, 0f, 1f);
			float decay = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);

			return MathHelper.Min(growth, decay);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			stars ??= new[]
			{
				ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/StarDustSky/Misc_TwinkleStar_0", AssetRequestMode.ImmediateLoad),
				ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/StarDustSky/Misc_TwinkleStar_1", AssetRequestMode.ImmediateLoad)
			};

			float opacity = Opacity();

			if (opacity <= 0f)
			{
				return false;
			}

			Vector2 screenCenter = Projectile.Center - Main.screenPosition;
			float spin = (Duration - Projectile.timeLeft) * 0.01f;

			for (int i = 0; i < OrbitingStars; i++)
			{
				float angle = spin * 1.8f + MathHelper.TwoPi * i / OrbitingStars;
				Texture2D star = stars[i % stars.Length].Value;
				Vector2 offset = angle.ToRotationVector2() * StarOrbit;
				float twinkle = 0.5f + 0.5f * (float)System.Math.Sin(spin * 6f + i);

				Main.EntitySpriteDraw(star, screenCenter + offset, null, Color.White * (opacity * twinkle), angle, star.Size() / 2f, 0.55f, SpriteEffects.None, 0);
			}

			Texture2D planet = TextureAssets.Projectile[Type].Value;
			Main.EntitySpriteDraw(planet, screenCenter, null, Color.White * opacity, spin, planet.Size() / 2f, PlanetDiameter / planet.Width, SpriteEffects.None, 0);

			return false;
		}
	}
}
