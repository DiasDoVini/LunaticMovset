using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The nebula well turned ravenous: it stays open while held, swells until it reaches
	// every corner of the screen, and tears the terrain apart. Broken blocks drop as normal
	// items, and the well's item pull drags them into its core.
	public class BlackHole : GravityWell
	{
		// The mod's own gravitational lens screen filter, registered by BlackHoleLensSystem.
		public const string DistortionFilter = "LunaticMovset:GravitationalLens";

		private const float MinCarveTiles = 8f;
		private const float MaxCarveTiles = 18f;
		private const int CarveAttemptsPerTick = 14;
		private const float FallbackScreenReach = 1150f;
		private const int DistortionFadeTicks = 25;

		// Horizon radius as a fraction of the well's drawn diameter; the lens shader uses
		// the same radius for its shadow, so the drawn horizon and the traced one line up.
		private const float HorizonRatio = 0.34f;

		// Frame-dragging swirl in the lens, growing while held and winding up on collapse.
		private const float MinSpiral = 0.3f;
		private const float MaxSpiral = 0.8f;
		private const float CollapseSpiral = 2f;

		// The lens looks at the disk from slightly above its plane, like the sprites' tilt.
		private const float CameraElevation = 0.2f;

		// The shader can draw its own accretion disk; it stays off while the sprite disk is
		// used, or the two would overlap. Raise it (up to 1) to try the traced disk instead.
		private const float ShaderDiskBrightness = 0f;
		private static readonly Vector3 ShaderDiskHot = new Vector3(1f, 0.8f, 0.5f);
		private static readonly Vector3 ShaderDiskCool = new Vector3(0.65f, 0.3f, 1f);

		// While open, whatever gets dragged into the core is ground down on a short cycle;
		// the implosion then lands as one much heavier hit.
		private const int CoreHitInterval = 8;
		private const float CoreRadiusRatio = 1.3f;
		private const float CoreDamageRatio = 0.3f;
		private const float ImplosionDamageRatio = 2.5f;

		// Matches the drawn disk's tilt, so the sparks thrown off it follow the same ring.
		private const float DiskTilt = -0.35f;
		private const float DiskFlatten = 0.32f;

		// Set while this mod is the one driving the shared screen filter, so the cleanup
		// system never switches off vanilla's own use of it.
		public static bool DistortionOwned;

		// Never drawn (see DrawPlanet), but every projectile needs a texture to load.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Sun_Eclipse";

		protected override int RimDust => DustID.Shadowflame;

		protected override int AccentDust => DustID.Torch;

		protected override Color DebrisTint => new Color(110, 70, 150);

		protected override Color BlastTint => new Color(130, 70, 210);

		protected override Vector3 Glow => new Vector3(0.45f, 0.2f, 0.55f);

		protected override float PlanetDiameter => 110f;

		protected override bool SustainWhileHeld => true;

		protected override int GrowTicks => 240;

		protected override int DustPerTick => 18;

		protected override float Swirl => 0.6f;

		protected override float WellSize => MathHelper.Lerp(0.7f, 2.4f, GrowProgress);

		// Reaches the farthest corner of what the caster can see, so the pull covers the
		// whole screen wherever the hole was placed. Other machines fall back to a 1080p reach.
		protected override float MaxPullRadius
		{
			get
			{
				if (Main.dedServ || Projectile.owner != Main.myPlayer)
				{
					return FallbackScreenReach;
				}

				Vector2 half = new Vector2(Main.screenWidth, Main.screenHeight) / 2f;
				Vector2 viewCenter = Main.screenPosition + half;
				Vector2 visibleHalf = half / Main.GameViewMatrix.Zoom;

				float farX = Math.Abs(Projectile.Center.X - viewCenter.X) + visibleHalf.X;
				float farY = Math.Abs(Projectile.Center.Y - viewCenter.Y) + visibleHalf.Y;

				return new Vector2(farX, farY).Length();
			}
		}

		private float CoreRadius => PlanetDiameter * WellSize * CoreRadiusRatio;

		public override void SetDefaults()
		{
			base.SetDefaults();

			// Unlike the nebula, the hole hurts from the moment it opens.
			Projectile.friendly = true;
			Projectile.localNPCHitCooldown = CoreHitInterval;
		}

		public override void AI()
		{
			// Anchored to the caster, so the hole travels with him.
			Player owner = Main.player[Projectile.owner];

			if (owner.active && !owner.dead)
			{
				Projectile.Center = owner.Center;
			}

			if (Projectile.timeLeft == CollapseTicks)
			{
				// Enemies hit by the grinding core would otherwise still be on cooldown and
				// shrug off the implosion, so wipe their timers and make the blast a single hit.
				System.Array.Clear(Projectile.localNPCImmunity);
				Projectile.localNPCHitCooldown = CollapseTicks;
			}

			base.AI();
			UpdateDistortion();
		}

		// The gravitational lens filter already bends space here.
		protected override void Warp()
		{
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Collapsing)
			{
				return base.Colliding(projHitbox, targetHitbox);
			}

			float radius = CoreRadius;
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());

			return Vector2.DistanceSquared(closest, Projectile.Center) <= radius * radius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Collapsing)
			{
				modifiers.SourceDamage *= ImplosionDamageRatio;
				return;
			}

			modifiers.SourceDamage *= CoreDamageRatio;

			// Knockback would fling enemies back out of the core the well is pulling them into.
			modifiers.Knockback *= 0f;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			for (int i = 0; i < 6; i++)
			{
				Dust dust = Dust.NewDustDirect(target.position, target.width, target.height, Main.rand.NextBool() ? DustID.Shadowflame : DustID.Torch);
				dust.noGravity = true;
				dust.velocity = (Projectile.Center - dust.position).SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(3f, 7f);
			}
		}

		protected override void WhilePulling()
		{
			AccretionSparks();
			ConsumeTerrain();
		}

		private void AccretionSparks()
		{
			float radius = PlanetDiameter * WellSize * 0.8f;

			for (int i = 0; i < 4; i++)
			{
				float angle = Main.rand.NextFloat(MathHelper.TwoPi);
				Vector2 onRing = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle) * DiskFlatten).RotatedBy(DiskTilt) * radius;
				Vector2 tangent = new Vector2(-(float)Math.Sin(angle), (float)Math.Cos(angle) * DiskFlatten).RotatedBy(DiskTilt);

				int type = Main.rand.NextBool() ? DustID.Torch : DustID.Shadowflame;
				Dust dust = Dust.NewDustPerfect(Projectile.Center + onRing, type, tangent * Main.rand.NextFloat(4f, 8f), 0, Color.White, Main.rand.NextFloat(1.2f, 1.9f));
				dust.noGravity = true;
			}
		}

		private void ConsumeTerrain()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				return;
			}

			float radius = MathHelper.Lerp(MinCarveTiles, MaxCarveTiles, GrowProgress);
			Point center = Projectile.Center.ToTileCoordinates();

			// Sampling random spots each tick makes the ground crumble gradually instead of
			// vanishing in one frame, and keeps the per-tick cost flat.
			for (int i = 0; i < CarveAttemptsPerTick; i++)
			{
				Vector2 offset = Main.rand.NextVector2Circular(radius, radius);
				int x = center.X + (int)offset.X;
				int y = center.Y + (int)offset.Y;

				// Drops are kept: the hole pulls the loose blocks in as items.
				TileCarver.Carve(x, y, noItem: false);
			}
		}

		// Feeds the lens shader. Intensity is the shadow radius in world pixels, matching the
		// drawn horizon; progress is the shader's own accretion disk, left off because the
		// disk is drawn as sprites and the lens bends those instead; direction carries the
		// frame-dragging swirl and the camera's elevation above the disk plane. On the
		// collapse the swirl winds up as the horizon itself shrinks away.
		private void UpdateDistortion()
		{
			if (Main.dedServ)
			{
				return;
			}

			Filter filter = Filters.Scene[DistortionFilter];

			if (filter == null)
			{
				return;
			}

			if (!filter.IsActive())
			{
				Filters.Scene.Activate(DistortionFilter, Projectile.Center);
			}

			DistortionOwned = true;

			float spiral = MathHelper.Lerp(MinSpiral, MaxSpiral, GrowProgress);
			float swirl = Collapsing ? MathHelper.Lerp(spiral, CollapseSpiral, CollapseProgress) : spiral;
			float fadeIn = MathHelper.Clamp(Projectile.localAI[0] / DistortionFadeTicks, 0f, 1f);

			filter.GetShader()
				.UseIntensity(HorizonRadius(CurrentSize))
				.UseProgress(ShaderDiskBrightness)
				.UseDirection(new Vector2(swirl, CameraElevation))
				.UseColor(ShaderDiskHot)
				.UseSecondaryColor(ShaderDiskCool)
				.UseOpacity(fadeIn)
				.UseTargetPosition(Projectile.Center);
		}

		public override void OnKill(int timeLeft)
		{
			if (!Main.dedServ)
			{
				Filters.Scene.Deactivate(DistortionFilter);
			}

			DistortionOwned = false;
		}

		private float HorizonRadius(float size) => PlanetDiameter * size * HorizonRatio;

		protected override void DrawBehind(Vector2 screenCenter, float size)
		{
			BlackHoleRenderer.DrawBehind(screenCenter, HorizonRadius(size), Projectile.localAI[0]);
		}

		protected override bool DrawPlanet(Vector2 screenCenter, float size)
		{
			BlackHoleRenderer.DrawCore(screenCenter, HorizonRadius(size), Projectile.localAI[0]);
			return true;
		}

		protected override void DrawInFront(Vector2 screenCenter, float size)
		{
			BlackHoleRenderer.DrawFront(screenCenter, HorizonRadius(size), Projectile.localAI[0]);
		}
	}
}
