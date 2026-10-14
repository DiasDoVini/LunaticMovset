using System;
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
	// Reaper's Sweep: a great scythe swings around the umbramancer one and a half times,
	// terrifying what it cuts; every enemy it kills gives up a soul that flies back to heal.
	public class ReaperSweep : ElementProjectile
	{
		private const int SweepTicks = 36;
		private const float Turns = 1.5f;
		private const float SweepRadius = 110f;
		private const float BladeReach = 60f;
		private const float Scale = 2.4f;

		private static Asset<Texture2D> scythe;

		protected override Element Element => Element.Dark;

		private float Progress => Projectile.localAI[0] / SweepTicks;

		private float Spin => Projectile.ai[0] >= 0f ? 1f : -1f;

		private float AngleAt(float progress) => Projectile.ai[1] + Spin * MathHelper.TwoPi * Turns * progress;

		private Vector2 BladeAt(float progress) => Owner.Center + AngleAt(progress).ToRotationVector2() * SweepRadius;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = SweepTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = SweepTicks;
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
				SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.5f, Volume = 1.2f }, Owner.Center);
			}

			Projectile.Center = BladeAt(Progress);
			Form.PoseCast(4);
			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.6f);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			// The blade and the shaft back to the reaper both cut.
			float collisionPoint = 0f;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Owner.Center, Projectile.Center + (Projectile.Center - Owner.Center).SafeNormalize(Vector2.Zero) * BladeReach, 40f, ref collisionPoint);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Terrified>(), 300);

			if (target.life <= 0 && Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Main.rand.NextVector2Circular(6f, 6f), ModContent.ProjectileType<HarvestedSoul>(), 0, 0f, Projectile.owner);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			scythe ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/DarkMage/Proj_DeathSickle_274", AssetRequestMode.ImmediateLoad);
			Texture2D texture = scythe.Value;
			ElementPalette palette = Palette;

			// A fading smear of earlier blade positions, then the blade itself.
			for (int i = 6; i >= 0; i--)
			{
				float back = Math.Max(0f, Progress - i * 0.025f);
				Vector2 at = BladeAt(back) - Main.screenPosition;
				float rotation = AngleAt(back) + MathHelper.PiOver2 * Spin;
				float fade = 1f - i / 7f;
				Color color = i == 0 ? Color.White : Glow(palette.Hot) * (0.35f * fade);
				SpriteEffects effects = Spin < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
				Main.EntitySpriteDraw(texture, at, null, Ink.Apply(color), rotation, texture.Size() / 2f, Scale, effects, 0);
			}

			return false;
		}
	}

	// A soul freed by the reaper: it hovers a moment, then streaks back to heal its taker.
	public class HarvestedSoul : ElementProjectile
	{
		private const float HealShare = 0.03f;

		protected override Element Element => Element.Dark;

		public override void SetDefaults()
		{
			Projectile.width = 12;
			Projectile.height = 12;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			if (!Owner.active || Owner.dead)
			{
				Projectile.Kill();
				return;
			}

			if (Projectile.localAI[0]++ < 20f)
			{
				Projectile.velocity *= 0.9f;
			}
			else
			{
				Vector2 wanted = (Owner.Center - Projectile.Center).SafeNormalize(Vector2.Zero) * 18f;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, 0.12f);
			}

			if (Vector2.Distance(Projectile.Center, Owner.Center) < 30f && Projectile.localAI[0] > 20f)
			{
				if (Projectile.owner == Main.myPlayer)
				{
					Owner.Heal(Math.Max(1, (int)(Owner.statLifeMax2 * HealShare)));
				}

				Projectile.Kill();
			}

			Lighting.AddLight(Projectile.Center, 0.5f, 0.2f, 0.3f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Hot) * 0.8f, 40f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Core), 14f);
			return false;
		}
	}

	// Vampiric Tether: a cord of blood from the hemomancer to one enemy, draining it
	// while the button is held and feeding the mage. ai[0] is the slot it was cast from
	// and ai[1] the enemy + 1.
	public class VampiricTether : ElementProjectile
	{
		private const int MaxTicks = 360;
		private const float BreakRange = 750f;
		private const float Drain = 0.3f;

		protected override Element Element => Element.Blood;

		private int Slot => (int)Projectile.ai[0];

		private NPC Target => Main.npc[Math.Max(0, (int)Projectile.ai[1] - 1)];

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = MaxTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
		}

		public override void AI()
		{
			NPC target = Target;
			bool valid = OwnerInForm && Projectile.ai[1] > 0f && target.active && target.life > 0 && Vector2.Distance(target.Center, Owner.Center) < BreakRange;

			if (!valid || (Projectile.owner == Main.myPlayer && !Form.SlotHeld(Slot)))
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Form.Hands;
			Form.PoseBeam(4);

			if (Projectile.localAI[0] % 20 == 0)
			{
				SoundEngine.PlaySound(SoundID.Item3 with { Volume = 0.4f, Pitch = -0.3f }, target.Center);
			}

			Lighting.AddLight(target.Center, 0.6f, 0.1f, 0.1f);
		}

		public override bool? CanHitNPC(NPC target)
		{
			return target.whoAmI == (int)Projectile.ai[1] - 1 ? null : false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return true;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Hemorrhage>(), 300);
			Form.StealLife(damageDone * Drain);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 from = Projectile.Center - Main.screenPosition;
			Vector2 to = Target.Center - Main.screenPosition;
			float pulse = 0.7f + 0.3f * (float)Math.Sin(Projectile.localAI[0] * 0.3f);

			Chain.DrawSegment(from, to, 5f * pulse, palette.Cool, palette.Hot);

			// Drops of blood running along the cord, back to the mage.
			for (int i = 0; i < 6; i++)
			{
				float t = 1f - ((Projectile.localAI[0] * 0.03f + i / 6f) % 1f);
				Vector2 at = Vector2.Lerp(from, to, t);
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(palette.Core) * 0.9f, 14f);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, to, Glow(palette.Hot) * pulse, 70f);
			return false;
		}
	}

	// Frozen Orb: a slow orb of ice that sprays shards in a turning spiral as it goes,
	// then bursts into a ring of them.
	public class FrozenOrb : ElementProjectile
	{
		private const int LifeTicks = 150;
		private const int ShardInterval = 4;
		private const float ShardSpeed = 10f;
		private const float SpiralTurn = 0.55f;
		private const int NovaShards = 16;
		private const float Radius = 22f;

		protected override Element Element => Element.Ice;

		private int Age => (int)Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.width = 40;
			Projectile.height = 40;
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
			Projectile.localAI[0]++;
			Projectile.rotation += 0.08f;
			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.8f);

			if (Age % ShardInterval == 0 && Projectile.owner == Main.myPlayer)
			{
				Vector2 velocity = (Age * SpiralTurn).ToRotationVector2() * ShardSpeed;
				Shard(velocity);
			}

			if (Age % 20 == 0)
			{
				SoundEngine.PlaySound(SoundID.Item28 with { Volume = 0.4f }, Projectile.Center);
			}
		}

		private void Shard(Vector2 velocity)
		{
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, velocity, ModContent.ProjectileType<SpellBolt>(), Projectile.damage / 2, 2f, Projectile.owner, Spellbook.IceShardBolt.Id);
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 1.2f }, Projectile.Center);
			DustBurst(40, 8f);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			for (int i = 0; i < NovaShards; i++)
			{
				Shard((MathHelper.TwoPi * i / NovaShards).ToRotationVector2() * ShardSpeed * 1.3f);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			SpriteArt star = Spellbook.IceStarArt;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Cool) * 0.6f, Radius * 5f);
			star.Draw(center, 0, Projectile.rotation, Color.White, Radius * 2.6f / (star.Texture.Width * star.Scale));
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Core), Radius * 1.5f);
			return false;
		}
	}
}
