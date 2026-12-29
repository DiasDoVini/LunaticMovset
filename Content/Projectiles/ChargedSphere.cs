using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// Shared behaviour for the cultist's orbs: they hover above the caster while the
	// button is held, swelling as they charge, then launch toward the cursor on release.
	public abstract class ChargedSphere : ModProjectile
	{
		// Drawn entirely in PreDraw; no sprite is shipped, so this points at an empty vanilla texture.
		public override string Texture => "Terraria/Images/Projectile_0";

		public const int LifeTicks = 420;
		public const float MaxChargeTicks = 120f;

		protected const int SpriteSize = 96;

		private const int FrameCount = 4;
		private const int FrameTicks = 6;
		private const int LaunchPenetrate = 3;
		private const float MinScale = 0.35f;
		private const float MaxScale = 7f;
		private const float MinChargeRatio = 0.15f;

		// The orb is drawn as a small black hole; at full charge its horizon is this big,
		// four times the planet spell's hole at the moment it opens. Hitbox and hover
		// height follow the drawn horizon.
		private const float MaxHorizon = 104f;
		private const float CollisionPerHorizon = 4.4f;
		private const float HoverBase = 24f;
		private const float HoverPerHorizon = 2.4f;

		private const float LaunchSpeed = 9f;
		private const float HomingRange = 700f;
		private const float HomingStrength = 0.035f;

		protected virtual float MaxDamageMultiplier => 3.5f;

		// ai[0]: 1 while held above the caster, 0 once launched. ai[1]: charge ticks.
		protected bool Charging => Projectile.ai[0] == 1f;

		protected float ChargeRatio => MathHelper.Clamp(Projectile.ai[1] / MaxChargeTicks, MinChargeRatio, 1f);

		protected abstract Color GlowColor { get; }

		// Accretion palette for the black hole the orb is drawn as; null keeps the default.
		protected virtual Color? HoleHot => null;

		protected virtual Color? HoleCool => null;

		protected virtual Color? HolePhoton => null;

		protected float Horizon => MaxHorizon * Projectile.scale / MaxScale;

		protected virtual void WhileLaunched()
		{
		}

		public override void SetStaticDefaults()
		{
			Main.projFrames[Type] = FrameCount;
		}

		public override void SetDefaults()
		{
			Projectile.width = SpriteSize;
			Projectile.height = SpriteSize;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			// Endless while charging, so brushing against enemies doesn't burn the
			// launched orb's pierces before it is even thrown.
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.light = 0.9f;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
			Projectile.scale = MinScale;
		}

		public override void AI()
		{
			AnimateFrames();

			if (Charging)
			{
				Charge();
			}
			else
			{
				// Derived from the charge rather than kept from the charging phase, so orbs
				// spawned already launched and full (Genesis) are drawn at full size too.
				Projectile.scale = MathHelper.Lerp(MinScale, MaxScale, ChargeRatio);
				HomeTowardTarget();
				WhileLaunched();
			}

			Color glow = GlowColor;
			float brightness = MathHelper.Clamp(Horizon / 26f, 0.3f, 2.5f);
			Lighting.AddLight(Projectile.Center, glow.R / 255f * brightness, glow.G / 255f * brightness, glow.B / 255f * brightness);
		}

		private void AnimateFrames()
		{
			Projectile.frameCounter++;

			if (Projectile.frameCounter >= FrameTicks)
			{
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % FrameCount;
			}
		}

		private void Charge()
		{
			Player owner = Main.player[Projectile.owner];
			LunaticFormPlayer modPlayer = owner.GetModPlayer<LunaticFormPlayer>();

			Projectile.ai[1] = MathHelper.Min(Projectile.ai[1] + modPlayer.ChargeSpeed, MaxChargeTicks);
			Projectile.scale = MathHelper.Lerp(MinScale, MaxScale, ChargeRatio);
			Projectile.timeLeft = LifeTicks;
			Projectile.velocity = Vector2.Zero;
			Projectile.Center = owner.Center - new Vector2(0f, HoverHeight());


			bool ownerLost = !owner.active || owner.dead || !modPlayer.CastsCosmic;

			if (ownerLost || !modPlayer.ChargingSphere)
			{
				Launch(ownerLost);
			}
		}

		private float HoverHeight()
		{
			return HoverBase + Horizon * HoverPerHorizon;
		}

		private void Launch(bool ownerLost)
		{
			Projectile.ai[0] = 0f;

			if (ownerLost)
			{
				Projectile.Kill();
				return;
			}

			Projectile.penetrate = LaunchPenetrate;
			Projectile.damage = (int)(Projectile.damage * MathHelper.Lerp(1f, MaxDamageMultiplier, ChargeRatio));

			if (Projectile.owner == Main.myPlayer)
			{
				Vector2 direction = (Main.MouseWorld - Projectile.Center).SafeNormalize(Vector2.UnitX);
				Projectile.velocity = direction * LaunchSpeed;
				Projectile.netUpdate = true;
			}
		}

		private void HomeTowardTarget()
		{
			NPC target = FindTarget();

			if (target == null)
			{
				return;
			}

			Vector2 toTarget = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, toTarget * LaunchSpeed, HomingStrength);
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

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			// A stationary orb that knocks enemies away would only ever land one hit,
			// since nothing returns to it while it is parked above the caster.
			if (Charging)
			{
				modifiers.Knockback *= 0f;
			}
		}

		// Drawn as a small black hole centred on Projectile.Center. A shared clock keeps
		// the orbit smooth, since the orb's own timer resets while it charges.
		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float horizon = Horizon;
			float age = (float)(Main.timeForVisualEffects % 100000.0);

			BlackHoleRenderer.DrawBehind(center, horizon, age, HoleHot, HoleCool);
			BlackHoleRenderer.DrawCore(center, horizon, age, HoleHot, HolePhoton);
			BlackHoleRenderer.DrawFront(center, horizon, age, HoleHot, HoleCool);

			return false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float size = Horizon * CollisionPerHorizon;
			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(size)));
		}
	}
}
