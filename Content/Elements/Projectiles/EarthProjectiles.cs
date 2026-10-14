using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Shared look for the earth spells: stone drawn from generated shapes, lit half by the
	// world so it sits in the scene without vanishing in the dark.
	public static class Stone
	{
		public static readonly Color Dark = new Color(95, 70, 45);
		public static readonly Color Light = new Color(165, 130, 85);
		public static readonly Color Crack = new Color(60, 45, 30);

		public static Color Lit(Color color, Color light)
		{
			return Ink.Apply(color).MultiplyRGB(Color.Lerp(light, Color.White, 0.5f));
		}

		// The Staff of Earth boulder, sized to a radius; used for thrown and held stones.
		public static void DrawBoulder(Vector2 center, float radius, float rotation, Color light)
		{
			SpriteArt art = Spellbook.PebbleArt;
			float scale = radius * 2.2f / (art.Texture.Width * art.Scale);
			art.Draw(center, 0, rotation, Lit(Color.White, light), scale);
		}

		public static void DrawRock(Vector2 center, float radius, float rotation, Color light)
		{
			ProceduralTextures.Draw(ProceduralTextures.Disc, center, Lit(Dark, light), radius * 2f);

			Vector2 highlight = new Vector2(-0.25f, -0.25f) * radius;
			ProceduralTextures.Draw(ProceduralTextures.Disc, center + highlight, Lit(Light, light), radius * 1.4f);

			// Pits that turn with the rock.
			for (int i = 0; i < 3; i++)
			{
				Vector2 pit = (rotation + MathHelper.TwoPi * i / 3f).ToRotationVector2() * radius * 0.45f;
				ProceduralTextures.Draw(ProceduralTextures.Disc, center + pit, Lit(Crack, light), radius * 0.45f);
			}
		}
	}

	// A chunk of rock thrown in an arc. With ai[1] set to 1 it is a bigger stone falling from
	// the sky, which bursts where it lands.
	public class RockShard : ElementProjectile
	{
		private const float Gravity = 0.3f;
		private const float MaxFallSpeed = 18f;
		private const float Radius = 9f;
		private const float BoulderRadius = 18f;
		private const float BurstRadius = 70f;

		protected override Element Element => Element.Earth;

		private bool Falling => Projectile.ai[1] == 1f;

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 2;
			Projectile.timeLeft = 240;
		}

		public override void AI()
		{
			if (Falling && Projectile.localAI[0] == 0f)
			{
				Projectile.Resize(30, 30);
				Projectile.penetrate = 1;
			}

			Projectile.localAI[0]++;

			if (Projectile.velocity.Y < MaxFallSpeed)
			{
				Projectile.velocity.Y += Gravity;
			}

			Projectile.rotation += Projectile.velocity.X * 0.03f;

			// Falling stones start above the screen, where they may be inside terrain.
			Projectile.tileCollide = !Falling || Projectile.localAI[0] > 30f;

			if (Main.rand.NextBool(4))
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Dirt);
				dust.noGravity = true;
				dust.velocity *= 0.3f;
			}
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);

			for (int i = 0; i < 8; i++)
			{
				Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Stone);
			}

			if (Falling && Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage / 2, 3f, Projectile.owner, (float)Element.Earth, BurstRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Stone.DrawBoulder(Projectile.Center - Main.screenPosition, Falling ? BoulderRadius : Radius, Projectile.rotation, lightColor);
			return false;
		}
	}

	// A stone spike bursting out of the ground: ai[0] is a delay before it rises, ai[1] a
	// size multiplier (1 if unset). Projectile.Center sits on the ground at its base.
	public class StoneSpike : ElementProjectile
	{
		private const int RiseTicks = 8;
		private const int HoldTicks = 24;
		private const int SinkTicks = 10;
		private const float BaseHeight = 110f;
		private const float BaseWidth = 38f;

		protected override Element Element => Element.Earth;

		private int Delay => (int)Projectile.ai[0];

		private float SizeScale => Projectile.ai[1] > 0f ? Projectile.ai[1] : 1f;

		private int Age => (int)Projectile.localAI[0] - Delay;

		private float Extension
		{
			get
			{
				if (Age < 0)
				{
					return 0f;
				}

				if (Age < RiseTicks)
				{
					float rise = Age / (float)RiseTicks;
					return 1f - (1f - rise) * (1f - rise);
				}

				if (Age < RiseTicks + HoldTicks)
				{
					return 1f;
				}

				return MathHelper.Clamp(1f - (Age - RiseTicks - HoldTicks) / (float)SinkTicks, 0f, 1f);
			}
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 60;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item69 with { Volume = 0.6f }, Projectile.Center);

				for (int i = 0; i < 10; i++)
				{
					Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Dirt, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-6f, -2f)), 0, default, 1.4f);
					dust.noGravity = false;
				}
			}

			if (Age >= RiseTicks + HoldTicks + SinkTicks)
			{
				Projectile.Kill();
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float height = BaseHeight * SizeScale * Extension;

			if (height < 8f)
			{
				return false;
			}

			float width = BaseWidth * SizeScale;
			Rectangle spike = new Rectangle((int)(Projectile.Center.X - width / 2f), (int)(Projectile.Center.Y - height), (int)width, (int)height);
			return targetHitbox.Intersects(spike);
		}

		// Launches what it impales upward.
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Petrified>(), 180);

			if (!target.boss && target.knockBackResist > 0f)
			{
				target.velocity.Y = -9f * target.knockBackResist;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float extension = Extension;

			if (extension <= 0f)
			{
				return false;
			}

			Vector2 basePoint = Projectile.Center - Main.screenPosition;
			float height = BaseHeight * SizeScale * extension;
			float width = BaseWidth * SizeScale;
			Vector2 scale = new Vector2(ProceduralTextures.ScaleFor(width), ProceduralTextures.ScaleFor(height));

			// A dark outer spike with a lighter face down its middle.
			Main.EntitySpriteDraw(ProceduralTextures.Spike, basePoint, null, Stone.Lit(Stone.Dark, lightColor), 0f, ProceduralTextures.SpikeBase, scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0);
			Main.EntitySpriteDraw(ProceduralTextures.Spike, basePoint, null, Stone.Lit(Stone.Light, lightColor), 0f, ProceduralTextures.SpikeBase, scale * new Vector2(0.45f, 0.85f), Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0);

			return false;
		}
	}

	// A boulder the earth mage raises over their head while the button is held, growing
	// with the charge, then hurls; it shatters in a blast on impact. ai[0] is 1 while held,
	// ai[1] the charge from 0 to 1 once thrown and ai[2] the slot it was cast from.
	public class Boulder : ElementProjectile
	{
		public const float MaxCharge = 60f;

		private const float MinRadius = 16f;
		private const float MaxRadius = 56f;
		private const float HoverGap = 30f;
		private const float ThrowSpeed = 14f;
		private const float Gravity = 0.35f;
		private const float BlastPerRadius = 3.2f;

		protected override Element Element => Element.Earth;

		private bool Held => Projectile.ai[0] == 1f;

		private float ChargeRatio => Held ? MathHelper.Clamp(Form.Charge / MaxCharge, 0f, 1f) : Projectile.ai[1];

		private float Radius => MathHelper.Lerp(MinRadius, MaxRadius, ChargeRatio);

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 30;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.rotation += Held ? 0.03f : Projectile.velocity.X * 0.02f;

			if (Held)
			{
				Hold();
				return;
			}

			Projectile.velocity.Y += Gravity;

			// The hitbox grows with the stone, so tiles are checked against its real size.
			float size = Radius * 1.6f;
			Vector2 corner = Projectile.Center - new Vector2(size / 2f);

			if (Projectile.localAI[0]++ > 6f && Collision.SolidCollision(corner, (int)size, (int)size))
			{
				Projectile.Kill();
			}
		}

		private void Hold()
		{
			Projectile.timeLeft = 300;
			Projectile.velocity = Vector2.Zero;
			Projectile.Center = Owner.Center - new Vector2(0f, Radius + HoverGap);

			if (Main.rand.NextBool(3))
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(Radius * 2f, Radius * 2f);
				Dust dust = Dust.NewDustPerfect(spawn, DustID.Dirt, (Projectile.Center - spawn) * 0.08f, 0, default, 1.2f);
				dust.noGravity = true;
			}

			if (Projectile.owner == Main.myPlayer && !Form.SlotHeld((int)Projectile.ai[2]))
			{
				Throw();
			}
		}

		private void Throw()
		{
			Projectile.ai[1] = ChargeRatio;
			Projectile.ai[0] = 0f;
			Projectile.velocity = Form.Aim * ThrowSpeed;
			Projectile.damage = (int)(Projectile.damage * MathHelper.Lerp(1f, 3.2f, Projectile.ai[1]));
			Projectile.netUpdate = true;

			Form.Charge = 0f;
			Form.PoseCast(14);
			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.6f }, Projectile.Center);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return !Held && targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(Radius * 1.8f)));
		}

		public override void OnKill(int timeLeft)
		{
			if (Held)
			{
				return;
			}

			SoundEngine.PlaySound(SoundID.Item70, Projectile.Center);

			for (int i = 0; i < (int)Radius; i++)
			{
				Dust.NewDustDirect(Projectile.Center - new Vector2(Radius), (int)Radius * 2, (int)Radius * 2, DustID.Stone, Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-8f, -2f));
			}

			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 8f, Projectile.owner, (float)Element.Earth, Radius * BlastPerRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;

			if (Held)
			{
				// A tan glow gathers around the stone while it grows.
				ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Hot) * 0.4f, Radius * 3.4f);
			}

			Stone.DrawBoulder(center, Radius, Projectile.rotation, lightColor);
			return false;
		}
	}

	// The earthquake: an unseen rite around the earth mage that keeps the ground shaking,
	// spikes erupting and stones falling for as long as it lasts. ai[0] is that duration.
	public class EarthquakeRite : ElementProjectile
	{
		private const int SpikeInterval = 6;
		private const int RockInterval = 4;
		private const float Reach = 900f;
		private const float SpikeDamageRatio = 1f;
		private const float RockDamageRatio = 0.8f;
		private const float RockFallSpeed = 10f;

		protected override Element Element => Element.Earth;

		private int Age => (int)Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 240;
				SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.8f }, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;

			if (Age % 10 == 0)
			{
				Shake(5f, 12);
				SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.4f, Pitch = -0.8f }, Projectile.Center);
			}

			SpellDistortionSystem.Add(Projectile.Center, Reach, 3f, DistortionKind.Heat, 0f, Palette.Hot, 0f);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			if (Age % SpikeInterval == 0)
			{
				Vector2 above = Projectile.Center + new Vector2(Main.rand.NextFloat(-Reach, Reach), -200f);
				Vector2 ground = FindGround(above, 60);
				float size = Main.rand.NextFloat(0.8f, 1.8f);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<StoneSpike>(), (int)(Projectile.damage * SpikeDamageRatio), 4f, Projectile.owner, 0f, size);
			}

			if (Age % RockInterval == 0)
			{
				Vector2 sky = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-Reach, Reach), Main.screenPosition.Y - 60f);
				Vector2 velocity = new Vector2(Main.rand.NextFloat(-2f, 2f), RockFallSpeed);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), sky, velocity, ModContent.ProjectileType<RockShard>(), (int)(Projectile.damage * RockDamageRatio), 3f, Projectile.owner, 0f, 1f);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			return false;
		}
	}
}
