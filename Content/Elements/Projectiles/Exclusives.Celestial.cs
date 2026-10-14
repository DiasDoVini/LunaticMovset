using System;
using System.Collections.Generic;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Solar Eruption: a whip of living fire lashes out toward the cursor, curling as it
	// goes, bursts at the height of its reach and snaps back. ai[0] is how far it reaches.
	public class SolarEruption : ElementProjectile
	{
		private const int LashTicks = 30;
		private const int Links = 18;
		private const float Sway = 70f;
		private const float BurstRadius = 90f;

		protected override Element Element => Element.Solar;

		private float Reach => Projectile.ai[0] > 0f ? Projectile.ai[0] : 480f;

		private float Progress => Projectile.localAI[0] / LashTicks;

		// How far out the whip is: out and back again over the lash.
		private float Extension => (float)Math.Sin(Math.PI * MathHelper.Clamp(Progress, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LashTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = LashTicks;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Projectile.localAI[0]++ == 0f)
			{
				SoundEngine.PlaySound(SoundID.Item116, Owner.Center);
			}

			Form.PoseCast(4);

			if (Projectile.localAI[0] == LashTicks / 2 && Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Point(Links), Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 6f, Projectile.owner, (float)Element.Solar, BurstRadius);
			}

			Lighting.AddLight(Point(Links), 1f, 0.6f, 0.2f);
		}

		// Link i of the whip, from the hands (0) to the tip (Links): the whip curls to one
		// side as it goes out and to the other as it comes back.
		private Vector2 Point(int link)
		{
			float t = link / (float)Links;
			Vector2 along = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			Vector2 side = along.RotatedBy(MathHelper.PiOver2);
			float curl = (float)Math.Sin(t * Math.PI) * Sway * (Progress < 0.5f ? 1f : -1f) * Extension;
			return Form.Hands + along * Reach * Extension * t + side * curl;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			for (int i = 1; i <= Links; i++)
			{
				float collisionPoint = 0f;

				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Point(i - 1), Point(i), 24f, ref collisionPoint))
				{
					return true;
				}
			}

			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;

			for (int i = 0; i <= Links; i++)
			{
				Vector2 at = Point(i) - Main.screenPosition;
				float t = i / (float)Links;
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(Color.Lerp(palette.Cool, palette.Hot, t)) * 0.8f, 30f + t * 20f);
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(palette.Core) * 0.6f, 10f + t * 8f);
			}

			SpriteArt tip = Spellbook.HelFireArt;
			tip.Draw(Point(Links) - Main.screenPosition, 0, Projectile.localAI[0] * 0.4f, Color.White, 1.4f);
			return false;
		}
	}

	// Sniper Shot: while the button is held the vortex cultist takes aim, a laser sight
	// reaching to the cursor and growing brighter as the shot charges; let go to fire a
	// round that crosses the screen in an instant. ai[0] is the slot it was cast from.
	public class SniperScope : ElementProjectile
	{
		public const float FullCharge = 60f;
		private const float MaxRange = 2000f;
		private const float StepSize = 12f;
		private const float ChargedBonus = 3f;

		private float charge;

		// ai[1] picks another element for the shot (0 for vortex), as the hemomancer's
		// piercing blood uses it.
		protected override Element Element => Projectile.ai[1] > 0f ? ElementPalette.FromAi(Projectile.ai[1]) : Element.Vortex;

		private int Slot => (int)Projectile.ai[0];

		private float ChargeRatio => MathHelper.Clamp(charge / FullCharge, 0f, 1f);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.Center = Form.Hands;
			Form.PoseBeam(4);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Projectile.velocity = Form.Aim;
			float before = charge;
			charge = Math.Min(FullCharge, charge + Form.Power.ChargeSpeed);

			if (before < FullCharge && charge >= FullCharge)
			{
				SoundEngine.PlaySound(SoundID.MaxMana, Projectile.Center);
			}

			if (!Form.SlotHeld(Slot))
			{
				Fire();
			}
		}

		private Vector2 HitPoint()
		{
			for (float dist = 0f; dist < MaxRange; dist += StepSize)
			{
				Vector2 at = Projectile.Center + Projectile.velocity * dist;
				Point tile = at.ToTileCoordinates();

				if (!WorldGen.InWorld(tile.X, tile.Y, 1) || WorldGen.SolidTile(tile.X, tile.Y))
				{
					return at;
				}
			}

			return Projectile.Center + Projectile.velocity * MaxRange;
		}

		private void Fire()
		{
			int damage = (int)(Projectile.damage * (1f + ChargedBonus * ChargeRatio));
			Chain.Arc(Owner, Projectile.Center, HitPoint(), damage, Element);
			SoundEngine.PlaySound(SoundID.Item40 with { Volume = 1.2f, Pitch = -0.3f + ChargeRatio * 0.3f }, Projectile.Center);
			SpellDistortionSystem.AddPulse(Projectile.Center, 120f, 14f, 14, Palette.Hot, 0.2f);
			Owner.velocity -= Projectile.velocity * 4f * ChargeRatio;
			Projectile.Kill();
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (Projectile.owner != Main.myPlayer)
			{
				return false;
			}

			ElementPalette palette = Palette;
			Vector2 start = Projectile.Center - Main.screenPosition;
			Vector2 end = HitPoint() - Main.screenPosition;
			float ratio = ChargeRatio;

			// The laser sight, and a reticle closing in as the charge builds.
			Chain.DrawSegment(start, end, 1f + ratio * 2f, palette.Hot * (0.3f + ratio * 0.5f), palette.Core * (0.4f + ratio * 0.6f));
			Vector2 reticle = Main.MouseWorld - Main.screenPosition;
			float size = MathHelper.Lerp(90f, 30f, ratio);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, reticle, Glow(ratio >= 1f ? palette.Core : palette.Hot), size, Main.GlobalTimeWrappedHourly);
			return false;
		}
	}

	// Lock-on: while the button is held, enemies passing under the cursor are marked (up to
	// eight); let go to loose a seeking rocket at each. ai[0] is the slot it was cast from.
	public class LockOn : ElementProjectile
	{
		private const int MaxLocks = 8;
		private const float LockRadius = 140f;
		private const int LockInterval = 5;
		private const int MaxHoldTicks = 240;
		private const float RocketSpeed = 12f;
		private const int RocketsPerLock = 2;
		private const float CircusSpread = 2.2f;

		private readonly List<int> locked = new();

		protected override Element Element => Element.Vortex;

		private int Slot => (int)Projectile.ai[0];

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = MaxHoldTicks + 10;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;
			Form.PoseBeam(4);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			locked.RemoveAll(index => !Main.npc[index].active || Main.npc[index].life <= 0);

			if (Projectile.localAI[0] % LockInterval == 0 && locked.Count < MaxLocks)
			{
				NPC next = Chain.Nearest(Main.MouseWorld, LockRadius, new HashSet<int>(locked));

				if (next != null)
				{
					locked.Add(next.whoAmI);
					SoundEngine.PlaySound(SoundID.MenuTick with { Pitch = 0.4f + locked.Count * 0.05f }, next.Center);
				}
			}

			if (!Form.SlotHeld(Slot) || Projectile.localAI[0] >= MaxHoldTicks)
			{
				Launch();
			}
		}

		private void Launch()
		{
			SoundEngine.PlaySound(SoundID.Item92, Owner.Center);

			if (locked.Count == 0)
			{
				Cast.Fan(Form, Spellbook.VortexRocket, 3, 0.4f, RocketSpeed, Projectile.damage, 4f);
			}

			// The Itano Circus: the rockets burst out in a wild spray, two for every mark, and
			// curl round to find their targets.
			foreach (int index in locked)
			{
				for (int i = 0; i < RocketsPerLock; i++)
				{
					Vector2 velocity = (Main.npc[index].Center - Form.Hands).SafeNormalize(Form.Aim).RotatedByRandom(CircusSpread) * RocketSpeed * Main.rand.NextFloat(0.7f, 1.2f);
					Cast.Bolt(Form, Spellbook.CircusRocket, Form.Hands, velocity, Projectile.damage, 4f);
				}
			}

			Projectile.Kill();
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (Projectile.owner != Main.myPlayer)
			{
				return false;
			}

			ElementPalette palette = Palette;
			float spin = Main.GlobalTimeWrappedHourly * 3f;
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, Main.MouseWorld - Main.screenPosition, Glow(palette.Cool) * 0.6f, LockRadius * 2f, spin);

			foreach (int index in locked)
			{
				NPC npc = Main.npc[index];
				Vector2 at = npc.Center - Main.screenPosition;
				float size = Math.Max(npc.width, npc.height) + 30f;
				ProceduralTextures.Draw(ProceduralTextures.PhotonRing, at, Glow(palette.Hot), size, -spin);
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(palette.Core) * 0.4f, 24f);
			}

			return false;
		}
	}
}
