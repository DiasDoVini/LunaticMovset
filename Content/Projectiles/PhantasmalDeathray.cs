using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// A sustained beam fired from the cultist's hands that tracks the cursor and stops at
	// the first solid tile.
	public class PhantasmalDeathray : ModProjectile
	{
		// Drawn entirely in PreDraw; no sprite is shipped, so this points at an empty vanilla texture.
		public override string Texture => "Terraria/Images/Projectile_0";

		public const int LifeTicks = 80;

		private const float MaxLength = 1400f;
		private const float StepSize = 8f;
		private const float BeamWidth = 22f;
		private const float MuzzleOffset = 34f;
		private const int FadeTicks = 5;

		// The drawn beam is a little wider than its hitbox, for the soft edge.
		private const float DrawWidthRatio = 1.2f;

		// In the cultist's own colours: a shifting nebula glow around a core of night sky that
		// burns white down its middle.
		private static Color GlowColor => CosmicPalette.Nebula();
		private static Color CoreColor => CosmicPalette.Star;

		private float length = MaxLength;

		// ai[0]: how long the beam lasts, scaled by the caster; LifeTicks if unset.
		private int Duration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : LifeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = Duration;
		}

		public override void SetDefaults()
		{
			Projectile.width = 1;
			Projectile.height = 1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			LunaticFormPlayer modPlayer = owner.GetModPlayer<LunaticFormPlayer>();

			if (!owner.active || owner.dead || !modPlayer.CastsCosmic)
			{
				Projectile.Kill();
				return;
			}

			Aim(owner);

			Projectile.Center = owner.Center + Projectile.velocity * MuzzleOffset;
			length = MeasureLength();

			modPlayer.HoldBeamPose();
			LightAlongBeam();

			// The air around the ray trembles and is drawn in toward it.
			float thickness = Thickness();
			SpellDistortionSystem.Add(Projectile.Center, BeamWidth * 2.4f * thickness, 3f, DistortionKind.Beam, 0f, GlowColor, 0.15f * thickness, Projectile.velocity.ToRotation(), length);
		}

		private void Aim(Player owner)
		{
			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Vector2 aim = (Main.MouseWorld - owner.Center).SafeNormalize(Vector2.UnitX);

			if (aim != Projectile.velocity)
			{
				Projectile.velocity = aim;
				Projectile.netUpdate = true;
			}
		}

		// Stops the beam at the first solid tile so it doesn't paint through terrain.
		private float MeasureLength()
		{
			for (float dist = 0f; dist < MaxLength; dist += StepSize)
			{
				Point tile = (Projectile.Center + Projectile.velocity * dist).ToTileCoordinates();

				if (!WorldGen.InWorld(tile.X, tile.Y, 1) || WorldGen.SolidTile(tile.X, tile.Y))
				{
					return dist;
				}
			}

			return MaxLength;
		}

		private void LightAlongBeam()
		{
			Color glow = GlowColor;

			for (float dist = 0f; dist < length; dist += 48f)
			{
				Lighting.AddLight(Projectile.Center + Projectile.velocity * dist, glow.R / 255f, glow.G / 255f, glow.B / 255f);
			}
		}

		private float Thickness()
		{
			int age = Duration - Projectile.timeLeft;
			float growth = MathHelper.Clamp(age / (float)FadeTicks, 0f, 1f);
			float decay = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);

			return MathHelper.Min(growth, decay);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float collisionPoint = 0f;
			Vector2 start = Projectile.Center;
			Vector2 end = start + Projectile.velocity * length;

			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, BeamWidth * Thickness(), ref collisionPoint);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float thickness = Thickness();
			int age = Duration - Projectile.timeLeft;
			Vector2 start = Projectile.Center - Main.screenPosition;

			ProceduralFx.DrawBeam(start, Projectile.velocity, length, BeamWidth * DrawWidthRatio * thickness, GlowColor, CoreColor, age, thickness);

			// The body of the beam is a band of the cultist's night sky.
			CosmicFill.Begin();
			CosmicFill.Beam(start, Projectile.velocity.ToRotation(), length, BeamWidth * DrawWidthRatio * thickness * 1.1f, Color.White * thickness);
			CosmicFill.End();

			return false;
		}
	}
}
