using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// A column of the cultist's night sky that shoots up from the ground, holds, then narrows
	// away, teal light burning white down its middle.
	// Projectile.Center is the base of the column; ai[0] is the charge from 0 to 1.
	public class LightPillar : ModProjectile
	{
		// Drawn entirely in PreDraw; no sprite is shipped, so this points at an empty vanilla texture.
		public override string Texture => "Terraria/Images/Projectile_0";

		public const int LifeTicks = 72;
		private const int RiseTicks = 12;
		private const int FadeTicks = 16;
		private const float MinHeight = 360f;
		private const float MaxHeight = 1150f;
		private const float MinWidth = 56f;
		private const float MaxWidth = 160f;

		private static readonly Color PillarColor = CosmicPalette.Teal;
		private static readonly Color CoreColor = CosmicPalette.Star;

		private float Age => Duration - Projectile.timeLeft;

		private float Charge => MathHelper.Clamp(Projectile.ai[0], 0f, 1f);

		private float PillarWidth => MathHelper.Lerp(MinWidth, MaxWidth, Charge);

		private float Height
		{
			get
			{
				float rise = MathHelper.Clamp(Age / RiseTicks, 0f, 1f);
				return MathHelper.Lerp(MinHeight, MaxHeight, Charge) * (1f - (1f - rise) * (1f - rise));
			}
		}

		private float Thickness => MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);

		// ai[1]: how long the pillar lasts, scaled by the caster; LifeTicks if unset.
		private int Duration => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : LifeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = Duration;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item122, Projectile.Center);

				int burst = (int)MathHelper.Lerp(30f, 90f, Charge);
				float spread = MathHelper.Lerp(7f, 16f, Charge);

				for (int i = 0; i < burst; i++)
				{
					Vector2 velocity = new Vector2(Main.rand.NextFloat(-spread, spread), Main.rand.NextFloat(-3f, -0.5f));
					Dust dust = Dust.NewDustPerfect(Projectile.Center, CosmicPalette.Dust(i), velocity, 0, Color.White, 1.7f);
					dust.noGravity = true;
				}
			}

			float height = Height;
			int risers = (int)MathHelper.Lerp(3f, 8f, Charge);

			for (int i = 0; i < risers; i++)
			{
				Vector2 spawn = Projectile.Center + new Vector2(Main.rand.NextFloat(-PillarWidth, PillarWidth) * 0.4f * Thickness, -Main.rand.NextFloat(height));
				int type = CosmicPalette.Dust(Main.rand.Next(3));
				Dust dust = Dust.NewDustPerfect(spawn, type, new Vector2(0f, -Main.rand.NextFloat(2f, 6f)), 0, Color.White, 1.3f);
				dust.noGravity = true;
			}

			for (float y = 0f; y < height; y += 60f)
			{
				Lighting.AddLight(Projectile.Center - new Vector2(0f, y), 0.35f * Thickness, 0.6f * Thickness, 0.9f * Thickness);
			}

			Warp(height);
		}

		// The column shimmers like rising heat, and its birth knocks a ring out along the ground.
		private void Warp(float height)
		{
			if (Age == 0)
			{
				SpellDistortionSystem.AddPulse(Projectile.Center, MathHelper.Lerp(220f, 460f, Charge), MathHelper.Lerp(22f, 40f, Charge), 24, PillarColor, 0.3f);
			}

			SpellDistortionSystem.Add(Projectile.Center, PillarWidth * 0.9f * Thickness, 4f, DistortionKind.Beam, 0f, PillarColor, 0.2f * Thickness, -MathHelper.PiOver2, height);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float width = PillarWidth * Thickness;
			Rectangle column = new Rectangle((int)(Projectile.Center.X - width / 2f), (int)(Projectile.Center.Y - Height), (int)width, (int)Height);

			return targetHitbox.Intersects(column);
		}

		// Drawn like the deathray, but aimed straight up from the base, with a wide glow
		// where it erupts from the ground.
		public override bool PreDraw(ref Color lightColor)
		{
			float thickness = Thickness;
			float height = Height;

			if (thickness <= 0f || height <= 0f)
			{
				return false;
			}

			Vector2 start = Projectile.Center - Main.screenPosition;
			float width = PillarWidth * thickness;

			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, start, ProceduralTextures.Additive(PillarColor) * (0.6f * thickness), width * 4f, width * 1.2f, 0f);
			ProceduralFx.DrawBeam(start, -Vector2.UnitY, height, width, PillarColor, CoreColor, Age, thickness);

			CosmicFill.Begin();
			CosmicFill.Beam(start, -MathHelper.PiOver2, height, width * 1.1f, Color.White * thickness);
			CosmicFill.End();

			return false;
		}
	}
}
