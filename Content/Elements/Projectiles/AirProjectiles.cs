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
	// Shared look for the air spells: arcs cut from the ring texture.
	public static class Wind
	{
		// Half of a ring, bowed toward the rotation: a crescent of moving air.
		public static void DrawArc(Vector2 center, float diameter, float rotation, Color color, float thickness = 1f)
		{
			float scale = ProceduralTextures.ScaleFor(diameter);
			Main.EntitySpriteDraw(ProceduralTextures.PhotonRing, center, ProceduralTextures.UpperHalf, color, rotation + MathHelper.PiOver2, ProceduralTextures.UpperHalfOrigin, new Vector2(scale, scale * thickness), SpriteEffects.None, 0);
		}
	}

	// A crescent blade of wind that slices through several enemies.
	public class WindBlade : ElementProjectile
	{
		private const float Size = 56f;

		protected override Element Element => Element.Air;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 6;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 3;
			Projectile.timeLeft = 90;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.rotation = Projectile.velocity.ToRotation();
			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.4f);

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Cloud, -Projectile.velocity * 0.1f, 100, Color.White, 0.9f);
				dust.noGravity = true;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Windswept>(), 150);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			float fade = MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);

			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				float trail = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				Wind.DrawArc(position, Size * trail, Projectile.rotation, Glow(palette.Cool) * (0.4f * trail * fade), 1.4f);
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			SpriteArt art = Spellbook.WindSlashArt;
			art.Draw(center, art.FrameFor(Projectile.identity, Projectile.localAI[0]), Projectile.rotation, art.ColorFor(lightColor, fade), 1f);
			Wind.DrawArc(center, Size * 0.7f, Projectile.rotation, Glow(palette.Core) * (0.6f * fade), 1.2f);

			return false;
		}
	}

	// A tornado that drifts along the ground, lifting and battering what it catches. ai[0]
	// is how long it lasts.
	public class Tornado : ElementProjectile
	{
		private const int SliceFrames = 6;

		// The Duke Fishron's sharknado: its funnel is drawn as a stack of spinning slices.
		private static Asset<Texture2D> sharknado;

		private const float Height = 240f;
		private const float BaseWidth = 50f;
		private const float TopWidth = 190f;
		private const float Lift = 1.1f;
		private const float Drag = 0.25f;
		private const int Rings = 9;
		private const int FadeTicks = 20;

		protected override Element Element => Element.Air;

		private int Age => (int)Projectile.localAI[0];

		private float Opacity => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		// Projectile.Center is the base of the funnel.
		private Rectangle Funnel => new Rectangle((int)(Projectile.Center.X - TopWidth / 2f), (int)(Projectile.Center.Y - Height), (int)TopWidth, (int)Height);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 240;
				SoundEngine.PlaySound(SoundID.Item66, Projectile.Center);
			}

			Projectile.localAI[0]++;

			// Hug the ground as it travels.
			Vector2 ground = FindGround(Projectile.Center - new Vector2(0f, 60f), 20);
			Projectile.Center = new Vector2(Projectile.Center.X, MathHelper.Lerp(Projectile.Center.Y, ground.Y, 0.2f));

			Rectangle funnel = Funnel;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f || !npc.Hitbox.Intersects(funnel))
				{
					continue;
				}

				// Carried up and pulled toward the funnel's axis.
				npc.velocity.Y -= Lift * npc.knockBackResist;
				npc.velocity.X += (Projectile.Center.X - npc.Center.X) * 0.01f + Projectile.velocity.X * Drag;
				npc.velocity.Y = Math.Max(npc.velocity.Y, -10f);
			}

			if (Main.rand.NextBool(2))
			{
				float height = Main.rand.NextFloat(Height);
				float width = MathHelper.Lerp(BaseWidth, TopWidth, height / Height);
				Vector2 spawn = Projectile.Center + new Vector2(Main.rand.NextFloat(-width, width) * 0.5f, -height);
				Dust dust = Dust.NewDustPerfect(spawn, DustID.Cloud, new Vector2(Main.rand.NextFloatDirection() * 4f, -2f), 100, Color.White, 1.3f);
				dust.noGravity = true;
			}

			SpellDistortionSystem.Add(Projectile.Center - new Vector2(0f, Height / 2f), TopWidth, 1.2f * Opacity, DistortionKind.Swirl, 0f, Palette.Hot, 0.08f * Opacity);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Funnel);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Windswept>(), 150);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 basePoint = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float time = Age * 0.25f;

			sharknado ??= ModContent.Request<Texture2D>("Terraria/Images/Projectile_" + ProjectileID.Sharknado, AssetRequestMode.ImmediateLoad);
			Texture2D slices = sharknado.Value;
			int sliceHeight = slices.Height / SliceFrames;
			float sliceScale = Height / (Rings - 1) * 1.6f / sliceHeight;

			// Spinning slices of the sharknado stacked into a funnel, swaying as it climbs, each
			// ringed with a band of wind.
			for (int i = 0; i < Rings; i++)
			{
				float t = i / (float)(Rings - 1);
				float width = MathHelper.Lerp(BaseWidth, TopWidth, t);
				float sway = (float)Math.Sin(time * 0.4f + t * 3f) * 18f * t;
				Vector2 at = basePoint + new Vector2(sway, -Height * t);
				Color color = Color.Lerp(palette.Cool, palette.Core, t);
				int frame = (i + Age / 4) % SliceFrames;
				Rectangle source = new(0, frame * sliceHeight, slices.Width, sliceHeight);

				Main.EntitySpriteDraw(slices, at, source, Ink.Apply(Color.White) * (0.9f * opacity), (float)Math.Sin(time + i) * 0.08f, source.Size() / 2f, new Vector2(width / slices.Width * 1.2f, sliceScale), SpriteEffects.None, 0);
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, at, Glow(color) * (0.35f * opacity), width, 0.28f, (float)Math.Sin(time + i) * 0.08f);
			}

			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, basePoint - new Vector2(0f, Height / 2f), Glow(palette.Hot) * (0.35f * opacity), TopWidth * 1.2f, Height * 1.3f, MathHelper.PiOver2);
			return false;
		}
	}

	// A cone of wind that throws enemies back and blows away hostile shots.
	public class GustWave : ElementProjectile
	{
		private const int LifeTicks = 18;
		private const float Range = 420f;
		private const float HalfAngle = 0.62f;
		private const float Push = 16f;

		protected override Element Element => Element.Air;

		private float Progress => 1f - Projectile.timeLeft / (float)LifeTicks;

		private float Front => Range * (1f - (1f - Progress) * (1f - Progress));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = LifeTicks + 1;
		}

		private bool InCone(Vector2 point)
		{
			Vector2 offset = point - Projectile.Center;
			float distance = offset.Length();

			if (distance > Front || distance < 1f)
			{
				return false;
			}

			float angle = Math.Abs(MathHelper.WrapAngle(offset.ToRotation() - Projectile.velocity.ToRotation()));
			return angle <= HalfAngle;
		}

		public override void AI()
		{
			if (Projectile.localAI[0]++ == 0f)
			{
				SoundEngine.PlaySound(SoundID.Item60, Projectile.Center);
			}

			Projectile.Center = Owner.Center;
			Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.friendly && !npc.boss && npc.knockBackResist > 0f && InCone(npc.Center))
				{
					npc.velocity = direction * Push * npc.knockBackResist;
				}
			}

			foreach (Projectile shot in Main.ActiveProjectiles)
			{
				if (shot.hostile && InCone(shot.Center))
				{
					Dust.NewDustPerfect(shot.Center, DustID.Cloud, direction * 4f, 100, Color.White, 1.4f).noGravity = true;
					shot.Kill();
				}
			}

			for (int i = 0; i < 6; i++)
			{
				Vector2 velocity = direction.RotatedByRandom(HalfAngle) * Main.rand.NextFloat(10f, 18f);
				Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Cloud, velocity, 100, Color.White, 1.3f);
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return InCone(targetHitbox.Center.ToVector2());
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Windswept>(), 150);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float rotation = Projectile.velocity.ToRotation();
			float fade = 1f - Progress;

			// Nested arcs racing outward along the cone.
			for (int i = 0; i < 4; i++)
			{
				float distance = Front * (1f - i * 0.2f);

				if (distance <= 0f)
				{
					continue;
				}

				Vector2 at = center + rotation.ToRotationVector2() * distance * 0.5f;
				Wind.DrawArc(at, distance * 1.2f, rotation, Glow(i == 0 ? palette.Core : palette.Hot) * (fade * (1f - i * 0.2f)), 0.8f);
			}

			return false;
		}
	}

	// The hurricane: a vast storm wheeling around the air mage, dragging enemies round and
	// in and calling lightning down on them. ai[0] is how long it lasts.
	public class Hurricane : ElementProjectile
	{
		private const float Radius = 720f;
		private const float Pull = 0.5f;
		private const float Spin = 1.2f;
		private const int StrikeInterval = 18;
		private const float StrikeDamageRatio = 2.2f;
		private const float StrikeRadius = 90f;
		private const int FadeTicks = 30;

		protected override Element Element => Element.Air;

		private int Age => (int)Projectile.localAI[0];

		private float Opacity => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 420;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 420;
				SoundEngine.PlaySound(SoundID.Item66 with { Pitch = -0.7f, Volume = 1.2f }, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f || npc.dontTakeDamage)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - npc.Center;
				float distance = toCenter.Length();

				if (distance > Radius || distance < 40f)
				{
					continue;
				}

				Vector2 inward = toCenter / distance;
				Vector2 around = inward.RotatedBy(MathHelper.PiOver2);
				npc.velocity += (inward * Pull + around * Spin) * npc.knockBackResist * (1f - distance / Radius * 0.5f);
				npc.velocity = npc.velocity.SafeNormalize(Vector2.Zero) * Math.Min(npc.velocity.Length(), 14f);
			}

			if (Age % StrikeInterval == 0 && Projectile.owner == Main.myPlayer)
			{
				Strike();
			}

			for (int i = 0; i < 6; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(Radius, Radius) * Main.rand.NextFloat(0.2f, 1f);
				Vector2 velocity = (Projectile.Center - spawn).SafeNormalize(Vector2.Zero).RotatedBy(1.3f) * 12f;
				Dust dust = Dust.NewDustPerfect(spawn, DustID.Cloud, velocity, 120, Color.White, 1.6f);
				dust.noGravity = true;
			}

			SpellDistortionSystem.Add(Projectile.Center, Radius, 1.6f * Opacity, DistortionKind.Swirl, 0f, Palette.Cool, 0.1f * Opacity);
			SpellDistortionSystem.SetBrightness(-0.2f * Opacity);
		}

		private void Strike()
		{
			NPC target = FindTarget(Radius);
			Vector2 spot = target?.Center ?? Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius);
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), spot, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), (int)(Projectile.damage * StrikeDamageRatio), 2f, Projectile.owner, (float)Element.Air, StrikeRadius, 1f);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.Distance(closest, Projectile.Center) <= Radius * 0.6f;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float spin = Age * 0.05f;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * (0.3f * opacity), Radius * 2.2f);

			// Bands of cloud wheeling around the eye, faster further in.
			for (int band = 0; band < 4; band++)
			{
				float distance = Radius * (0.3f + band * 0.2f);
				float speed = 1.6f - band * 0.3f;
				int arcs = 5 + band * 2;

				for (int i = 0; i < arcs; i++)
				{
					float angle = spin * speed + MathHelper.TwoPi * i / arcs;
					Vector2 at = center + angle.ToRotationVector2() * distance;
					Wind.DrawArc(at, distance * 0.9f, angle + MathHelper.PiOver2 * 1.5f, Glow(band % 2 == 0 ? palette.Hot : palette.Core) * (0.45f * opacity), 0.6f);
				}
			}

			// A calm, bright eye.
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(palette.Core) * opacity, Radius * 0.35f);
			return false;
		}
	}
}
