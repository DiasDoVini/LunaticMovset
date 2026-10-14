using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// An orb of night sky lobbed in an arc; wherever it breaks, a pillar of it rises from the
	// ground beneath.
	// ai[0] is how charged the throw was, from 0 to 1, and sizes both orb and pillar.
	public class VerdantOrb : ModProjectile
	{
		private const float MinPillarRatio = 1.2f;
		private const float MaxPillarRatio = 2.6f;
		private const float MaxOrbScale = 1.9f;
		private const float OrbRadius = 10f;

		private static readonly Color OrbHot = CosmicPalette.Magenta;
		private static readonly Color OrbCool = CosmicPalette.Violet;
		private static readonly Color OrbCore = CosmicPalette.Star;

		private const float Gravity = 0.28f;
		private const float MaxFallSpeed = 16f;
		private const float GroundSearchStep = 8f;
		private const int GroundSearchSteps = 50;

		private float Charge => MathHelper.Clamp(Projectile.ai[0], 0f, 1f);

		// Drawn procedurally; the sprite only satisfies the texture every projectile needs.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Projectile_Green_Energy_Sphere";

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			if (Projectile.velocity.Y < MaxFallSpeed)
			{
				Projectile.velocity.Y += Gravity;
			}

			// localAI[0] is the orb's age, which drives its flicker and flares.
			Projectile.localAI[0]++;

			Dust dust = Dust.NewDustPerfect(Projectile.Center, CosmicPalette.Dust((int)Projectile.localAI[0]), -Projectile.velocity * 0.2f, 0, Color.White, 1.2f);
			dust.noGravity = true;

			Lighting.AddLight(Projectile.Center, 0.55f, 0.25f, 0.7f);
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item10, Projectile.Center);

			for (int i = 0; i < 16; i++)
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, CosmicPalette.Dust(i));
				dust.noGravity = true;
				dust.velocity *= 2f;
			}

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			int pillarDuration = Main.player[Projectile.owner].GetModPlayer<LunaticFormPlayer>().ScaledDuration(LightPillar.LifeTicks);
			int pillarDamage = (int)(Projectile.damage * MathHelper.Lerp(MinPillarRatio, MaxPillarRatio, Charge));
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), FindGround(), Vector2.Zero, ModContent.ProjectileType<LightPillar>(), pillarDamage, 2f, Projectile.owner, Charge, pillarDuration);
		}

		// If the orb bursts on an enemy or a wall, the pillar still rises from the floor.
		private Vector2 FindGround()
		{
			Vector2 point = Projectile.Center;

			for (int i = 0; i < GroundSearchSteps; i++)
			{
				Point below = (point + new Vector2(0f, GroundSearchStep)).ToTileCoordinates();

				if (!WorldGen.InWorld(below.X, below.Y, 1) || WorldGen.SolidTile(below.X, below.Y))
				{
					break;
				}

				point.Y += GroundSearchStep;
			}

			return point;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float radius = OrbRadius * MathHelper.Lerp(1f, MaxOrbScale, Charge);
			float time = Projectile.localAI[0];

			ProceduralFx.DrawOrb(Projectile.Center - Main.screenPosition, radius, OrbHot, OrbCool, OrbCore, time, flares: true);

			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, Projectile.Center - Main.screenPosition, Color.White, radius * 2.6f);
			CosmicFill.End();

			return false;
		}
	}
}
