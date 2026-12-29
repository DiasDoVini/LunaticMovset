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
	// A fireball, drawn as Betsy's, that bursts into flame on whatever it strikes.
	public class Fireball : ElementProjectile
	{
		private const float Radius = 10f;
		private const float BlastRadius = 70f;
		private const float BlastDamageRatio = 0.6f;
		private const int BurnTicks = 180;

		protected override Element Element => Element.Fire;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 8;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 150;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Lighting.AddLight(Projectile.Center, 1f, 0.5f, 0.15f);

			Dust dust = Dust.NewDustPerfect(Projectile.Center, Main.rand.NextBool() ? DustID.Torch : DustID.SolarFlare, -Projectile.velocity * 0.2f + Main.rand.NextVector2Circular(1f, 1f), 0, Color.White, 1.3f);
			dust.noGravity = true;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Scorched>(), BurnTicks);
		}

		public override void OnKill(int timeLeft)
		{
			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), (int)(Projectile.damage * BlastDamageRatio), 3f, Projectile.owner, (float)Element.Fire, BlastRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;

			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					continue;
				}

				float fade = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				Color color = Color.Lerp(palette.Cool, palette.Hot, fade);
				ProceduralTextures.Draw(ProceduralTextures.Glow, position, Glow(color) * (0.6f * fade), Radius * 3.5f * fade);
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			SpriteArt art = Spellbook.BetsyFireballArt;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot) * 0.6f, Radius * 5f);
			art.Draw(center, 0, art.RotationFor(Projectile.velocity, 0f), Color.White, 1f);
			return false;
		}
	}

	// One puff of the flamethrower: it swells, cools from white to red and fades. With
	// ai[1] set to 1 it lingers in place instead, as a patch of burning ground.
	public class FlameJet : ElementProjectile
	{
		private const int BreathFrames = 7;

		private static Asset<Texture2D> breath;

		private const int FlightTicks = 26;
		private const int LingerTicks = 60;
		private const int BurnTicks = 180;

		protected override Element Element => Element.Fire;

		private bool Lingering => Projectile.ai[1] == 1f;

		private int Life => Lingering ? LingerTicks : FlightTicks;

		private float Progress => MathHelper.Clamp(Projectile.localAI[0] / Life, 0f, 1f);

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LingerTicks;
			Projectile.tileCollide = true;

			// Many puffs overlap, so they share one hit cooldown per enemy.
			Projectile.usesIDStaticNPCImmunity = true;
			Projectile.idStaticNPCHitCooldown = 8;
		}

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.timeLeft = Life;
			}

			Projectile.localAI[0]++;
			Projectile.velocity *= Lingering ? 0.8f : 0.96f;
			Projectile.rotation += 0.1f;

			float size = Size;
			Projectile.Resize((int)(size * 0.7f), (int)(size * 0.7f));

			Lighting.AddLight(Projectile.Center, 0.9f * (1f - Progress), 0.45f * (1f - Progress), 0.1f);

			if (Main.rand.NextBool(6))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Torch, new Vector2(0f, -2f), 0, Color.White, 1.2f);
				dust.noGravity = true;
			}
		}

		private float Size => Lingering ? 38f * (0.85f + 0.15f * (float)Math.Sin(Projectile.localAI[0] * 0.4f)) : MathHelper.Lerp(12f, 56f, Progress);

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.velocity *= 0.2f;
			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Scorched>(), BurnTicks);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float progress = Progress;
			float fade = Lingering ? MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f) : 1f - progress;

			// White at the nozzle, orange in the middle, deep red as it dies.
			Color color = progress < 0.5f ? Color.Lerp(palette.Core, palette.Hot, progress * 2f) : Color.Lerp(palette.Hot, palette.Cool, (progress - 0.5f) * 2f);

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(color) * fade, Size * 1.6f, Projectile.rotation);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Core) * (0.5f * fade), Size * 0.6f);

			// Betsy's breath: each puff blooms and scatters through the frames of her flame.
			breath ??= ModContent.Request<Texture2D>("Terraria/Images/Projectile_" + ProjectileID.DD2BetsyFlameBreath, AssetRequestMode.ImmediateLoad);
			Texture2D texture = breath.Value;
			int frameHeight = texture.Height / BreathFrames;
			int frame = Math.Min(BreathFrames - 1, (int)(progress * BreathFrames));
			Rectangle source = new(0, frame * frameHeight, texture.Width, frameHeight);
			Main.EntitySpriteDraw(texture, center, source, Glow(color) * fade, Projectile.rotation, source.Size() / 2f, Size * 2f / texture.Width, SpriteEffects.None, 0);

			return false;
		}
	}

	// A meteor called down onto a point. ai[1] is the height it detonates at, the cursor's.
	public class Meteor : ElementProjectile
	{
		private static readonly SpriteArt[] MeteorArt =
		{
			new("Terraria/Images/Projectile_424"),
			new("Terraria/Images/Projectile_425"),
			new("Terraria/Images/Projectile_426"),
		};

		private const float Radius = 22f;
		private const float BlastRadius = 180f;

		protected override Element Element => Element.Fire;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 12;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 180;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.rotation += 0.15f;
			Lighting.AddLight(Projectile.Center, 1.2f, 0.6f, 0.2f);

			for (int i = 0; i < 2; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius), DustID.Torch, -Projectile.velocity * 0.3f, 0, Color.White, 2f);
				dust.noGravity = true;
			}

			// It falls through terrain until it is near the target, then stops on whatever it meets.
			bool reached = Projectile.Center.Y >= Projectile.ai[1];
			bool struck = Projectile.Center.Y >= Projectile.ai[1] - 200f && Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height);

			if (reached || struck)
			{
				Projectile.Kill();
			}
		}

		public override void OnKill(int timeLeft)
		{
			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 8f, Projectile.owner, (float)Element.Fire, BlastRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;

			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				float fade = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				Color color = Color.Lerp(palette.Cool, palette.Hot, fade);
				ProceduralTextures.Draw(ProceduralTextures.Glow, position, Glow(color) * (0.7f * fade), Radius * 4f * fade);
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot), Radius * 4.5f);

			// One of three molten rocks, picked per meteor.
			SpriteArt rock = MeteorArt[Projectile.identity % MeteorArt.Length];
			rock.Draw(center, 0, Projectile.rotation, Color.White, Radius * 2.4f / rock.Texture.Width);

			return false;
		}
	}

	// A small sun above the fire mage: it scorches everything around it on a steady beat,
	// rains fireballs on nearby enemies, then goes out in one great blast. ai[0] is how
	// long it burns.
	public class SunCore : ElementProjectile
	{
		private const float Radius = 60f;
		private const float HeatRadius = 520f;
		private const float HoverHeight = 180f;
		private const int PulseTicks = 30;
		private const int RainInterval = 7;
		private const float RainRange = 1000f;
		private const float RainSpeed = 16f;
		private const float RainDamageRatio = 0.45f;
		private const float FinalBlastRadius = 650f;
		private const float FinalBlastRatio = 3f;
		private const int FadeTicks = 20;

		protected override Element Element => Element.Fire;

		private int Age => (int)Projectile.localAI[0];

		private float Opacity => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 480;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = PulseTicks;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 480;
				SoundEngine.PlaySound(SoundID.Item74 with { Pitch = -0.5f }, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Vector2.Lerp(Projectile.Center, Owner.Center - new Vector2(0f, HoverHeight), 0.2f);

			if (Age % PulseTicks == 0)
			{
				SpellDistortionSystem.AddPulse(Projectile.Center, HeatRadius, 18f, 20, Palette.Hot, 0.15f);
			}

			if (Age % RainInterval == 0 && Projectile.owner == Main.myPlayer)
			{
				RainFireball();
			}

			SpellDistortionSystem.Add(Projectile.Center, HeatRadius * 0.7f, 5f * Opacity, DistortionKind.Heat, 0f, Palette.Hot, 0.12f * Opacity);
			SpellDistortionSystem.SetBrightness(0.08f * Opacity);
			Lighting.AddLight(Projectile.Center, new Vector3(2f, 1.2f, 0.5f) * Opacity);

			for (int i = 0; i < 3; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(Radius, Radius);
				Dust dust = Dust.NewDustPerfect(spawn, DustID.SolarFlare, (spawn - Projectile.Center) * 0.08f, 0, Color.White, 1.6f);
				dust.noGravity = true;
			}
		}

		private void RainFireball()
		{
			NPC target = FindTarget(RainRange);
			Vector2 aim = target != null
				? (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY)
				: new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), 1f).SafeNormalize(Vector2.UnitY);

			Vector2 velocity = aim.RotatedByRandom(0.15f) * RainSpeed;
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, velocity, ModContent.ProjectileType<Fireball>(), (int)(Projectile.damage * RainDamageRatio), 2f, Projectile.owner);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.Distance(closest, Projectile.Center) <= HeatRadius;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Scorched>(), 300);
		}

		public override void OnKill(int timeLeft)
		{
			if (Projectile.owner == Main.myPlayer && timeLeft <= 1)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), (int)(Projectile.damage * FinalBlastRatio), 10f, Projectile.owner, (float)Element.Fire, FinalBlastRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float spin = Age * 0.03f;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * (0.35f * opacity), HeatRadius * 1.2f);

			// Slow-turning flares behind the disc.
			for (int i = 0; i < 6; i++)
			{
				float angle = spin + MathHelper.Pi / 6f * i;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(palette.Hot) * (0.5f * opacity), Radius * 6f, Radius * 0.3f, angle);
			}

			ProceduralFx.DrawOrb(center, Radius, palette.Hot, palette.Cool, palette.Core, Age, flares: true, opacity);

			return false;
		}
	}
}
