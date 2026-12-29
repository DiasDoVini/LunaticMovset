using LunaticMovset.Common;
using LunaticMovset.Content.Players;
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
	// The cultist's dragon. Rather than chaining a projectile per segment, the head keeps a
	// history of where it has been and the body is drawn along that path, which gives the
	// same trailing worm without any inter-projectile syncing.
	public class CultistDragon : ModProjectile
	{
		// The dragon head is the game's own sprite, loaded at runtime; nothing is shipped with the mod.
		public override string Texture => "Terraria/Images/NPC_454";

		public const int LifeTicks = 660;

		// Spacing is in ticks of travel, so at FlySpeed the gap is SpacingTicks * FlySpeed
		// pixels. Kept under the 38px body sprite so the segments overlap instead of gapping.
		private const int BodySegments = 12;
		private const int SpacingTicks = 2;
		private const int TrailLength = (BodySegments + 1) * SpacingTicks + 2;
		private const float FlySpeed = 12f;
		private const float TurnRate = 0.055f;
		private const float TargetRange = 1500f;
		private const float SegmentHitSize = 34f;
		private const int FadeTicks = 18;

		private Asset<Texture2D> bodyTexture;
		private Asset<Texture2D> tailTexture;

		private Vector2[] trail;

		// ai[0]: how long the dragon lasts, scaled by the caster; LifeTicks if unset.
		private int Duration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : LifeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = Duration;
		}

		public override void SetDefaults()
		{
			Projectile.width = 44;
			Projectile.height = 44;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 26;
		}

		public override void AI()
		{
			RecordTrail();
			Hunt();

			// The dragon art points up its own height, so align that with the heading.
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			Lighting.AddLight(Projectile.Center, 0.5f, 0.25f, 0.8f);

			// The dragon's breath leaves the air shimmering around its head.
			float fade = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);
			SpellDistortionSystem.Add(Projectile.Center, 120f, 3f * fade, DistortionKind.Heat, 0f, CosmicPalette.Magenta, 0.15f * fade);

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, CosmicPalette.Dust(Main.rand.Next(3)));
				dust.noGravity = true;
				dust.velocity *= 0.4f;
			}
		}

		private void RecordTrail()
		{
			if (trail == null)
			{
				trail = new Vector2[TrailLength];

				for (int i = 0; i < TrailLength; i++)
				{
					trail[i] = Projectile.Center;
				}
			}

			for (int i = TrailLength - 1; i > 0; i--)
			{
				trail[i] = trail[i - 1];
			}

			trail[0] = Projectile.Center;
		}

		private void Hunt()
		{
			NPC target = FindTarget();
			Vector2 desired;

			if (target != null)
			{
				desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
			}
			else
			{
				// With nothing to chase it circles its owner instead of flying off screen.
				Player owner = Main.player[Projectile.owner];
				Vector2 toOwner = owner.Center - Projectile.Center;
				desired = toOwner.Length() > 320f ? toOwner.SafeNormalize(Vector2.UnitX) : Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(0.04f);
			}

			Vector2 heading = Vector2.Lerp(Projectile.velocity.SafeNormalize(Vector2.UnitX), desired, TurnRate).SafeNormalize(Vector2.UnitX);
			Projectile.velocity = heading * FlySpeed;
		}

		private NPC FindTarget()
		{
			NPC target = null;
			float bestDist = TargetRange;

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

		private float Opacity()
		{
			int age = Duration - Projectile.timeLeft;
			float growth = MathHelper.Clamp(age / (float)FadeTicks, 0f, 1f);
			float decay = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);

			return MathHelper.Min(growth, decay);
		}

		// The whole body bites, not just the head.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (trail == null)
			{
				return false;
			}

			for (int i = 0; i <= BodySegments; i++)
			{
				Vector2 point = trail[i * SpacingTicks];

				if (targetHitbox.Intersects(Utils.CenteredRectangle(point, new Vector2(SegmentHitSize))))
				{
					return true;
				}
			}

			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			bodyTexture ??= ModContent.Request<Texture2D>("Terraria/Images/NPC_455", AssetRequestMode.ImmediateLoad);
			tailTexture ??= ModContent.Request<Texture2D>("Terraria/Images/NPC_459", AssetRequestMode.ImmediateLoad);

			float opacity = Opacity();

			if (trail == null || opacity <= 0f)
			{
				return false;
			}

			Color tint = Color.White * opacity;

			// A body of the cultist's night sky, its brightest scales burning white. Drawn from
			// the tail forward so the head ends up on top.
			CosmicFill.Begin();
			DrawSegment(tailTexture.Value, BodySegments, tint);

			for (int i = BodySegments - 1; i >= 1; i--)
			{
				DrawSegment(bodyTexture.Value, i, tint);
			}

			Texture2D head = TextureAssets.Projectile[Type].Value;
			CosmicFill.Draw(head, Projectile.Center - Main.screenPosition, null, tint, Projectile.rotation, head.Size() / 2f, 1f);
			CosmicFill.End();

			return false;
		}

		private void DrawSegment(Texture2D texture, int index, Color tint)
		{
			Vector2 position = trail[index * SpacingTicks];
			Vector2 ahead = trail[System.Math.Max(index * SpacingTicks - SpacingTicks, 0)];
			float rotation = (ahead - position).SafeNormalize(Vector2.UnitY).ToRotation() + MathHelper.PiOver2;

			CosmicFill.Draw(texture, position - Main.screenPosition, null, tint, rotation, texture.Size() / 2f, 1f);
		}
	}
}
