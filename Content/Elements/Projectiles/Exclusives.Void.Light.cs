using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Telekinesis: the voidmancer seizes the enemy nearest the cursor in a grip of gravity
	// and drags it about with the cursor while the button is held, along with every loose
	// item nearby. Let go and it is flung the way the cursor was moving, crushing into
	// whatever it meets. ai[0] is the slot it was cast from and ai[1] the enemy + 1 (0 when
	// nothing was caught; the items still follow).
	public class Telekinesis : ElementProjectile
	{
		private const int MaxHoldTicks = 300;
		private const int ThrowTicks = 40;
		private const float GrabRange = 220f;
		private const float ItemRange = 320f;
		private const float Stiffness = 0.25f;
		private const float MaxDrag = 22f;
		private const float ThrowBoost = 1.4f;
		private const float MaxThrow = 30f;

		private bool thrown;
		private int throwTimer;
		private Vector2 lastCursor;

		protected override Element Element => Element.Void;

		private int Slot => (int)Projectile.ai[0];

		private NPC Target => Projectile.ai[1] > 0f ? Main.npc[(int)Projectile.ai[1] - 1] : null;

		// The enemy nearest a point that gravity can move: no bosses, nothing rooted.
		public static NPC Pick(Vector2 point)
		{
			NPC best = null;
			float bestDistance = GrabRange;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy() || npc.boss || npc.knockBackResist <= 0f)
				{
					continue;
				}

				float distance = Vector2.Distance(npc.Center, point);

				if (distance < bestDistance)
				{
					bestDistance = distance;
					best = npc;
				}
			}

			return best;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = MaxHoldTicks + ThrowTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		public override void AI()
		{
			NPC target = Target;

			if (!OwnerInForm || (target != null && (!target.active || target.life <= 0)))
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;

			if (thrown)
			{
				// Rides along with the thrown enemy, hurting whatever it is smashed into.
				if (target != null)
				{
					Projectile.Center = target.Center;
				}

				if (++throwTimer > ThrowTicks)
				{
					Projectile.Kill();
				}

				return;
			}

			Form.PoseBeam(4);
			Vector2 cursor = Projectile.owner == Main.myPlayer ? Main.MouseWorld : Projectile.Center;

			if (Projectile.owner == Main.myPlayer)
			{
				if (Projectile.localAI[0] == 1f)
				{
					lastCursor = cursor;
				}

				// The grip itself travels with the cursor so the others can see it.
				if (Vector2.Distance(Projectile.Center, cursor) > 4f)
				{
					Projectile.netUpdate = true;
				}

				Projectile.Center = cursor;
			}

			Hold(target, Projectile.Center);
			PullItems(Projectile.Center);

			bool held = Form.SlotHeld(Slot) && Projectile.localAI[0] < MaxHoldTicks;

			if (Projectile.owner == Main.myPlayer && !held)
			{
				Throw(target, cursor - lastCursor);
			}

			lastCursor = cursor;
			SpellDistortionSystem.Add(Projectile.Center, 110f, 1.2f, DistortionKind.Pinch, 0f, Palette.Hot, 0.1f);
		}

		private static void Hold(NPC target, Vector2 at)
		{
			if (target == null)
			{
				return;
			}

			Vector2 drag = (at - target.Center) * Stiffness;

			if (drag.Length() > MaxDrag)
			{
				drag = drag.SafeNormalize(Vector2.Zero) * MaxDrag;
			}

			target.velocity = drag;
			target.netUpdate = true;
		}

		private static void PullItems(Vector2 at)
		{
			foreach (Item item in Main.ActiveItems)
			{
				Vector2 toGrip = at - item.Center;

				if (toGrip.Length() < ItemRange)
				{
					item.velocity = Vector2.Lerp(item.velocity, toGrip * 0.2f, 0.3f);
				}
			}
		}

		private void Throw(NPC target, Vector2 cursorMotion)
		{
			thrown = true;
			Projectile.netUpdate = true;
			SoundEngine.PlaySound(SoundID.Item103 with { Pitch = -0.3f }, Projectile.Center);

			if (target == null)
			{
				Projectile.Kill();
				return;
			}

			Vector2 fling = cursorMotion * ThrowBoost;

			if (fling.Length() > MaxThrow)
			{
				fling = fling.SafeNormalize(Vector2.Zero) * MaxThrow;
			}

			target.velocity = fling;
			target.AddBuff(ModContent.BuffType<Buffs.Crushed>(), 180);
			target.netUpdate = true;
		}

		public override bool? CanDamage()
		{
			return thrown ? null : false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			NPC target = Target;
			float reach = target != null ? Math.Max(target.width, target.height) + 30f : 40f;
			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(reach)));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 grip = (Target?.Center ?? Projectile.Center) - Main.screenPosition;
			Vector2 hands = Form.Hands - Main.screenPosition;
			float pulse = 0.8f + 0.2f * (float)Math.Sin(Projectile.localAI[0] * 0.3f);

			if (!thrown)
			{
				Chain.DrawJagged(hands, grip, 3f * pulse, palette.Hot * 0.7f, palette.Core * 0.8f, (int)Projectile.localAI[0] / 3);
			}

			float size = Target != null ? Math.Max(Target.width, Target.height) + 30f : 50f;
			ProceduralTextures.Draw(ProceduralTextures.Glow, grip, Glow(palette.Cool) * 0.6f, size * 2f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, grip, Glow(palette.Hot) * pulse, size * 1.4f, Projectile.localAI[0] * 0.05f);
			return false;
		}
	}

	// Rainbow Rod: a ball of light that follows the cursor while the button is held,
	// leaving a rainbow in its wake; let go and it flies on straight before fading. ai[0]
	// is the slot it was cast from.
	public class RainbowRod : ElementProjectile
	{
		private const int TrailLength = 28;
		private const int MaxSteerTicks = 360;
		private const int CoastTicks = 60;
		private const float MaxSpeed = 16f;
		private const float Radius = 12f;

		protected override Element Element => Element.Light;

		private int Slot => (int)Projectile.ai[0];

		private int Age => (int)Projectile.localAI[0];

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = MaxSteerTicks + CoastTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			bool steering = Form.SlotHeld(Slot) && Age < MaxSteerTicks && Projectile.localAI[1] == 0f;

			if (steering && Projectile.owner == Main.myPlayer)
			{
				Vector2 toCursor = Main.MouseWorld - Projectile.Center;
				Vector2 wanted = toCursor.SafeNormalize(Vector2.Zero) * Math.Min(toCursor.Length() * 0.2f, MaxSpeed);
				Vector2 velocity = Vector2.Lerp(Projectile.velocity, wanted, 0.15f);

				if (Vector2.Distance(velocity, Projectile.velocity) > 0.5f)
				{
					Projectile.netUpdate = true;
				}

				Projectile.velocity = velocity;
				Form.PoseBeam(4);
			}
			else if (Projectile.localAI[1] == 0f)
			{
				// Let go: it flies on straight and fades.
				Projectile.localAI[1] = 1f;
				Projectile.timeLeft = CoastTicks;
				Projectile.velocity = Projectile.velocity.SafeNormalize(Form.Aim) * 14f;
			}

			Lighting.AddLight(Projectile.Center, Hue(0f).ToVector3());
		}

		private Color Hue(float offset) => Main.hslToRgb((Age * 0.01f + offset) % 1f, 1f, 0.7f);

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.RadiantMark>(), 240);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float fade = MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f);

			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					continue;
				}

				float t = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 at = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(Hue(i * 0.035f)) * (0.8f * t * fade), Radius * 4f * (0.4f + t * 0.6f));
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			ProceduralFx.DrawOrb(center, Radius, Hue(0f), Hue(0.3f), Color.White, Age, flares: true, opacity: fade);
			return false;
		}
	}

	// Last Prism: a crystal before the hands splits light into six rainbow beams that
	// start wide and slowly converge on the cursor, growing stronger as they meet. ai[0]
	// is the slot it was cast from and ai[1] the most ticks it may last.
	public class LastPrism : ElementProjectile
	{
		private const int Beams = 6;
		private const int ConvergeTicks = 90;
		private const float StartSpread = 0.6f;
		private const float MaxLength = 1000f;
		private const float BeamWidth = 14f;
		private const float FullWidth = 44f;
		private const float StepSize = 8f;

		private readonly float[] lengths = new float[Beams];

		protected override Element Element => Element.Light;

		private int Slot => (int)Projectile.ai[0];

		private int Age => (int)Projectile.localAI[0];

		private float Convergence => MathHelper.Clamp(Age / (float)ConvergeTicks, 0f, 1f);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 8;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Form.SlotHeld(Slot) && Age < Projectile.ai[1])
			{
				Projectile.timeLeft = 6;
			}

			Projectile.localAI[0]++;
			Form.PoseBeam(4);

			if (Projectile.owner == Main.myPlayer && Form.Aim != Projectile.velocity)
			{
				Projectile.velocity = Form.Aim;
				Projectile.netUpdate = true;
			}

			Projectile.Center = Owner.Center + Projectile.velocity * 30f;

			for (int i = 0; i < Beams; i++)
			{
				lengths[i] = Measure(Direction(i));
			}

			if (Age % 12 == 0)
			{
				SoundEngine.PlaySound(SoundID.Item15 with { Volume = 0.4f, Pitch = Convergence - 0.5f }, Projectile.Center);
			}

			Lighting.AddLight(Projectile.Center, 1f, 1f, 1f);
		}

		private Vector2 Direction(int beam)
		{
			float spread = StartSpread * (1f - Convergence);
			float offset = MathHelper.Lerp(-spread, spread, beam / (float)(Beams - 1));
			return Projectile.velocity.RotatedBy(offset);
		}

		private float Measure(Vector2 direction)
		{
			for (float dist = 0f; dist < MaxLength; dist += StepSize)
			{
				Point tile = (Projectile.Center + direction * dist).ToTileCoordinates();

				if (!WorldGen.InWorld(tile.X, tile.Y, 1) || WorldGen.SolidTile(tile.X, tile.Y))
				{
					return dist;
				}
			}

			return MaxLength;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float width = MathHelper.Lerp(BeamWidth, FullWidth, Convergence);

			for (int i = 0; i < Beams; i++)
			{
				float collisionPoint = 0f;
				Vector2 end = Projectile.Center + Direction(i) * lengths[i];

				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end, width, ref collisionPoint))
				{
					return true;
				}
			}

			return false;
		}

		// Weak while the beams are apart, fierce once they meet.
		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.FinalDamage *= 0.5f + Convergence * 1.5f;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.RadiantMark>(), 180);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 start = Projectile.Center - Main.screenPosition;
			float converge = Convergence;
			float width = MathHelper.Lerp(BeamWidth, FullWidth, converge) / (converge >= 1f ? 1f : 1.6f);
			float fade = MathHelper.Clamp(Projectile.timeLeft / 6f, 0f, 1f);

			for (int i = 0; i < Beams; i++)
			{
				Color hue = Main.hslToRgb((i / (float)Beams + Age * 0.01f) % 1f, 1f, 0.65f);
				ProceduralFx.DrawBeam(start, Direction(i), lengths[i], width * fade, hue, Color.White, Age + i * 7, fade);
			}

			// The prism itself: a bright crystal of light.
			ProceduralTextures.Draw(ProceduralTextures.Glow, start, Glow(Color.White) * fade, 60f);
			ProceduralTextures.DrawTilted(ProceduralTextures.Disc, start, Glow(Main.hslToRgb(Age * 0.01f % 1f, 1f, 0.8f)) * fade, 26f, 0.6f, Age * 0.05f);
			return false;
		}
	}
}
