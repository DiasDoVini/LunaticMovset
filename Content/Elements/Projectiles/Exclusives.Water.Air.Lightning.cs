using System;
using System.Collections.Generic;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Bubble Prison: a great bubble closes around one enemy and floats away with it,
	// drowning it, until it pops. ai[0] is the enemy's index. Bosses are too heavy to lift:
	// the bubble only clings to them.
	public class BubblePrison : ElementProjectile
	{
		private const int LifeTicks = 180;
		private const float Rise = 1.2f;
		private const float PopRadius = 130f;

		protected override Element Element => Element.Water;

		private NPC Target => Main.npc[(int)Projectile.ai[0]];

		private float Radius => Projectile.localAI[1];

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		public override void AI()
		{
			NPC target = Target;

			if (!target.active || target.life <= 0 || !OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Projectile.localAI[0]++ == 0f)
			{
				Projectile.Center = target.Center;
				Projectile.localAI[1] = Math.Max(target.width, target.height) * 0.8f + 24f;
				SoundEngine.PlaySound(SoundID.Item85, Projectile.Center);
			}

			target.AddBuff(ModContent.BuffType<Buffs.Soaked>(), 60);

			if (target.boss || target.knockBackResist <= 0f)
			{
				Projectile.Center = target.Center;
				target.velocity *= 0.9f;
			}
			else
			{
				// Held in the middle of the bubble as it drifts upward.
				Projectile.velocity = new Vector2((float)Math.Sin(Projectile.localAI[0] * 0.05f) * 0.6f, -Rise);
				target.Center = Projectile.Center;
				target.velocity = Vector2.Zero;
			}

			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.6f);

			if (Main.rand.NextBool(4))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2CircularEdge(Radius, Radius), DustID.Water, Vector2.Zero, 0, Color.White, 1.2f);
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(Radius * 1.6f)));
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item54, Projectile.Center);
			DustBurst(30, 7f);

			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage * 3, 6f, Projectile.owner, (float)Element.Water, PopRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float wobble = 1f + 0.05f * (float)Math.Sin(Projectile.localAI[0] * 0.2f);
			SpriteArt bubble = Spellbook.BubbleArt;
			float scale = Radius * 2f * wobble / (bubble.Texture.Width * bubble.Scale);

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Cool) * 0.4f, Radius * 3f);
			bubble.Draw(center, 0, 0f, Color.White * 0.75f, scale);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(Palette.Core) * 0.6f, Radius * 2.05f * wobble);
			return false;
		}
	}

	// Drawn Slash: while the button is held the aeromancer draws a stroke with the cursor,
	// as long as they like (up to half a minute and a stroke of 14000 pixels); on release a
	// blade of wind races along the drawing and cuts everything on it. ai[0] is the slot it
	// was cast from.
	public class DrawnSlash : ElementProjectile
	{
		private const int MaxDrawTicks = 1800;
		private const float MaxLength = 14000f;
		private const float PointSpacing = 10f;
		private const int MinCutTicks = 14;
		private const int MaxCutTicks = 70;
		private const float CutSpeed = 110f;
		private const int FadeTicks = 16;
		private const float CutWidth = 26f;
		private const float TrailLength = 260f;

		private readonly List<Vector2> path = new();
		private float pathLength;
		private bool cutting;
		private int cutTimer;

		// How long the blade takes to run the drawing: quick for a short stroke, a little
		// longer for a long one so it can still be seen travelling.
		private int cutTicks = MinCutTicks;

		protected override Element Element => Element.Air;

		private int Slot => (int)Projectile.ai[0];

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = MaxDrawTicks + MaxCutTicks + FadeTicks + 10;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 60;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;

			if (!cutting)
			{
				DrawStroke();
				return;
			}

			cutTimer++;

			if (cutTimer > cutTicks + FadeTicks)
			{
				Projectile.Kill();
			}
		}

		private void DrawStroke()
		{
			Projectile.Center = Owner.Center;
			Projectile.timeLeft = MaxCutTicks + FadeTicks + 10;
			Form.PoseBeam(4);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Vector2 point = Main.MouseWorld;

			if (path.Count == 0 || (Vector2.Distance(path[^1], point) >= PointSpacing && pathLength < MaxLength))
			{
				if (path.Count > 0)
				{
					pathLength += Vector2.Distance(path[^1], point);
				}

				path.Add(point);
			}

			bool held = Form.SlotHeld(Slot) && Projectile.localAI[0] < MaxDrawTicks;

			if (held)
			{
				return;
			}

			if (path.Count < 2)
			{
				Projectile.Kill();
				return;
			}

			cutTicks = (int)MathHelper.Clamp(pathLength / CutSpeed, MinCutTicks, MaxCutTicks);
			cutting = true;
			SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.3f }, path[0]);
			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.2f, Volume = 1.2f }, path[^1]);
		}

		// How far along the drawing the blade has travelled, in pixels.
		private float Head => pathLength * MathHelper.Clamp(cutTimer / (float)cutTicks, 0f, 1f);

		public override bool? CanDamage()
		{
			return cutting && cutTimer <= cutTicks + 2 ? null : false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float travelled = 0f;
			float head = Head;

			for (int i = 1; i < path.Count && travelled <= head; i++)
			{
				float collisionPoint = 0f;

				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), path[i - 1], path[i], CutWidth, ref collisionPoint))
				{
					return true;
				}

				travelled += Vector2.Distance(path[i - 1], path[i]);
			}

			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Windswept>(), 180);

			for (int i = 0; i < 8; i++)
			{
				Dust dust = Dust.NewDustPerfect(target.Center, DustID.Cloud, Main.rand.NextVector2Circular(6f, 6f), 100, Color.White, 1.4f);
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (path.Count < 2)
			{
				return false;
			}

			ElementPalette palette = Palette;

			if (!cutting)
			{
				// The stroke as it is being drawn: a faint dashed line of wind.
				for (int i = 1; i < path.Count; i += 2)
				{
					Chain.DrawSegment(path[i - 1] - Main.screenPosition, path[i] - Main.screenPosition, 2f, palette.Cool * 0.5f, palette.Core * 0.6f);
				}

				return false;
			}

			float head = Head;
			float fade = cutTimer <= cutTicks ? 1f : 1f - (cutTimer - cutTicks) / (float)FadeTicks;
			float travelled = 0f;

			for (int i = 1; i < path.Count && travelled <= head; i++)
			{
				float step = Vector2.Distance(path[i - 1], path[i]);

				// Brightest right behind the blade, fading back along the cut.
				float behind = head - travelled;
				float bright = MathHelper.Clamp(1f - behind / TrailLength, 0.25f, 1f) * fade;
				Chain.DrawSegment(path[i - 1] - Main.screenPosition, path[i] - Main.screenPosition, 9f * bright + 2f, palette.Hot * bright, palette.Core * bright);
				travelled += step;
			}

			return false;
		}
	}

	// A Thousand Cuts: a storm of slashes crossing the cursor for a moment. ai[0] is the
	// number of cuts.
	public class ThousandCuts : ElementProjectile
	{
		private const int CutInterval = 3;
		private const float Spread = 90f;
		private const float CutLength = 180f;

		protected override Element Element => Element.Air;

		private int Cuts => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 12;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 120;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			int age = (int)Projectile.localAI[0]++;

			if (age == 0)
			{
				Projectile.timeLeft = Cuts * CutInterval + 10;
			}

			if (!OwnerInForm || age % CutInterval != 0 || age / CutInterval >= Cuts)
			{
				return;
			}

			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.5f, Volume = 0.6f, MaxInstances = 6 }, Projectile.Center);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Vector2 middle = Projectile.Center + Main.rand.NextVector2Circular(Spread, Spread);
			Vector2 along = Main.rand.NextVector2Unit() * CutLength / 2f;
			Chain.Arc(Owner, middle - along, middle + along, Projectile.damage, Element.Air);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float fade = MathHelper.Clamp(Projectile.timeLeft / 10f, 0f, 1f);
			Vector2 center = Projectile.Center - Main.screenPosition;
			Wind.DrawArc(center, Spread * 2.4f, Projectile.localAI[0] * 0.3f, Glow(Palette.Cool) * (0.4f * fade), 0.8f);
			Wind.DrawArc(center, Spread * 2f, -Projectile.localAI[0] * 0.4f + MathHelper.Pi, Glow(Palette.Hot) * (0.4f * fade), 0.8f);
			return false;
		}
	}

	// Lightning Rod: a trident planted in the ground calls the sky's lightning down onto
	// itself again and again, and every strike leaps on to the enemies around it. ai[0] is
	// how long it stands.
	public class LightningRod : ElementProjectile
	{
		private const int StrikeInterval = 24;
		private const float StrikeRadius = 90f;
		private const int Jumps = 4;
		private const float JumpRange = 420f;
		private const float Height = 90f;

		private static Asset<Texture2D> trident;

		protected override Element Element => Element.Lightning;

		private int Age => (int)Projectile.localAI[0];

		private Vector2 Tip => Projectile.Center - new Vector2(0f, Height);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 420;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 420;
				SoundEngine.PlaySound(SoundID.Item70, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			Lighting.AddLight(Tip, 0.8f, 0.8f, 0.4f);

			if (Age % StrikeInterval != 0 || Projectile.owner != Main.myPlayer)
			{
				return;
			}

			var source = Projectile.GetSource_FromThis();
			Projectile.NewProjectile(source, Tip, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 4f, Projectile.owner, (float)Element.Lightning, StrikeRadius, 1f);
			Chain.Strike(Owner, Tip, -1, Jumps, JumpRange, Projectile.damage, Element.Lightning);
			SpellDistortionSystem.SetBrightness(0.2f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			trident ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/LightningMage/Proj_Trident_47", AssetRequestMode.ImmediateLoad);
			Texture2D texture = trident.Value;
			Vector2 basePoint = Projectile.Center - Main.screenPosition;
			float fade = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);
			float charge = (Age % StrikeInterval) / (float)StrikeInterval;

			// The trident's art points up and to the right; a quarter turn back stands it
			// upright with its butt on the ground.
			float scale = Height * 1.4f / texture.Height;
			Main.EntitySpriteDraw(texture, basePoint, null, Stone.Lit(Color.White, lightColor) * fade, -MathHelper.PiOver4, new Vector2(0f, texture.Height), scale, SpriteEffects.None, 0);

			ElementPalette palette = Palette;
			ProceduralTextures.Draw(ProceduralTextures.Glow, Tip - Main.screenPosition, Glow(palette.Hot) * ((0.3f + charge * 0.7f) * fade), 40f + charge * 60f);

			if ((Age / 3) % 2 == 0)
			{
				Vector2 spark = Tip + Main.rand.NextVector2CircularEdge(40f, 40f);
				Chain.DrawJagged(Tip - Main.screenPosition, spark - Main.screenPosition, 2f, palette.Hot * fade, palette.Core * fade, Age);
			}

			return false;
		}
	}
}
