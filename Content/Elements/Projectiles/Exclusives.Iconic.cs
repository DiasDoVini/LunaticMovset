using System;
using System.Collections.Generic;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// A serpent dragon of an element that hunts enemies, its body following the path of its
	// head: the water dragon bullet, the lightning Kirin, and for air a wyvern drawn with the
	// sky dragon's own segments. ai[0] is the element, ai[1] how long it lasts and ai[2] its
	// segments plus its size in tenths times 100 (so 2522 is 22 segments at size 2.5).
	public class ElementSerpent : ElementProjectile
	{
		private const float SegmentSpacing = 20f;
		private const float SegmentRadius = 16f;
		private const float Speed = 17f;
		private const float Turn = 0.09f;
		private const float Range = 1000f;

		// The length of one of the wyvern's body segments on its sprite.
		private const float WyvernSegmentHeight = 46f;

		private readonly List<Vector2> path = new();

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		private int Segments => Math.Max(3, (int)Projectile.ai[2] % 100);

		private float Size => Math.Max(1f, (int)Projectile.ai[2] / 100 / 10f);

		private int Age => (int)Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 15;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 240;
				SoundEngine.PlaySound((Element == Element.Lightning ? SoundID.Item122 : SoundID.Item21) with { Pitch = -0.3f }, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			float speed = Speed * (0.8f + 0.2f * Size);
			NPC target = FindTarget(Range * Size);
			Vector2 goal = target?.Center ?? Main.player[Projectile.owner].Center + (Age * 0.04f).ToRotationVector2() * 200f;

			// A moment's straight rush out of the hands before it starts to hunt.
			if (Age > 10)
			{
				Vector2 wanted = (goal - Projectile.Center).SafeNormalize(Vector2.UnitY) * speed;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, Turn).SafeNormalize(Vector2.UnitY) * speed;
			}

			path.Insert(0, Projectile.Center);
			int keep = (int)(Segments * SegmentSpacing * Size / speed) + 4;

			if (path.Count > keep)
			{
				path.RemoveRange(keep, path.Count - keep);
			}

			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * Size);

			if (Main.rand.NextBool(2))
			{
				Dust dust = Dust.NewDustPerfect(PointAlong(Main.rand.Next(Segments)), ElementDust, Main.rand.NextVector2Circular(2f, 2f), 0, Color.White, 1.3f * Size);
				dust.noGravity = true;
			}
		}

		private Vector2 PointAlong(int segment)
		{
			if (segment == 0 || path.Count == 0)
			{
				return Projectile.Center;
			}

			float wanted = segment * SegmentSpacing * Size;
			float travelled = 0f;

			for (int i = 1; i < path.Count; i++)
			{
				float step = Vector2.Distance(path[i - 1], path[i]);

				if (travelled + step >= wanted)
				{
					return Vector2.Lerp(path[i - 1], path[i], (wanted - travelled) / Math.Max(step, 0.01f));
				}

				travelled += step;
			}

			return path[^1];
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			for (int i = 0; i <= Segments; i += 2)
			{
				Vector2 at = PointAlong(i);
				Vector2 closest = Vector2.Clamp(at, targetHitbox.TopLeft(), targetHitbox.BottomRight());

				if (Vector2.Distance(closest, at) <= SegmentRadius * Size * (i == 0 ? 1.6f : 1f))
				{
					return true;
				}
			}

			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			int debuff = DebuffFor(Element);

			if (debuff > 0)
			{
				target.AddBuff(debuff, 240);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			float size = Size;
			float fade = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);
			bool lightning = Element == Element.Lightning;

			if (Element == Element.Air)
			{
				DrawWyvern(fade);
				return false;
			}

			for (int i = Segments; i >= 1; i--)
			{
				Vector2 here = PointAlong(i) - Main.screenPosition;
				Vector2 ahead = PointAlong(i - 1) - Main.screenPosition;
				float taper = 1f - i / (float)(Segments + 1) * 0.6f;

				if (lightning)
				{
					Chain.DrawJagged(ahead, here, 6f * size * taper * fade, palette.Hot * fade, palette.Core * fade, Projectile.identity * 31 + i + Age / 3);
				}
				else
				{
					ProceduralTextures.Draw(ProceduralTextures.Glow, here, Glow(palette.Cool) * (0.6f * fade), 60f * size * taper);
					ProceduralFx.DrawOrb(here, 13f * size * taper, palette.Hot, palette.Cool, palette.Core, Age + i * 5, opacity: fade);
				}
			}

			// The head: a bright mask with eyes and two horns sweeping back.
			Vector2 head = Projectile.Center - Main.screenPosition;
			float rotation = Projectile.velocity.ToRotation();
			Vector2 forward = rotation.ToRotationVector2();
			Vector2 side = forward.RotatedBy(MathHelper.PiOver2);

			ProceduralTextures.Draw(ProceduralTextures.Glow, head, Glow(palette.Hot) * fade, 110f * size);
			ProceduralFx.DrawOrb(head, 22f * size, palette.Hot, palette.Cool, palette.Core, Age, flares: true, opacity: fade);

			for (int s = -1; s <= 1; s += 2)
			{
				Vector2 horn = head - forward * 18f * size + side * s * 14f * size;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, horn - forward * 16f * size, Glow(palette.Core) * fade, 50f * size, 8f * size, rotation - s * 0.4f);
				ProceduralTextures.Draw(ProceduralTextures.Glow, head + forward * 8f * size + side * s * 8f * size, Glow(Color.White) * fade, 12f * size);
			}

			return false;
		}

		// The wyvern's sprites point up, head first. Every fourth segment carries a pair of
		// legs, and the body alternates between its three kinds of scale.
		private void DrawWyvern(float fade)
		{
			float scale = SegmentSpacing * Size / WyvernSegmentHeight;

			for (int i = Segments; i >= 0; i--)
			{
				Vector2 here = PointAlong(i);
				Vector2 ahead = i == 0 ? here + Projectile.velocity : PointAlong(i - 1);
				float rotation = (ahead - here).ToRotation() + MathHelper.PiOver2;
				int npc = i == 0 ? NPCID.WyvernHead : i == Segments ? NPCID.WyvernTail : i % 4 == 1 ? NPCID.WyvernLegs : NPCID.WyvernBody + i % 3;
				Main.instance.LoadNPC(npc);
				Texture2D texture = TextureAssets.Npc[npc].Value;
				Color light = Color.Lerp(Lighting.GetColor(here.ToTileCoordinates()), Color.White, 0.6f);

				if (i % 3 == 0)
				{
					ProceduralTextures.Draw(ProceduralTextures.Glow, here - Main.screenPosition, Glow(Palette.Cool) * (0.3f * fade), 70f * Size);
				}

				Main.EntitySpriteDraw(texture, here - Main.screenPosition, null, Ink.Apply(light) * fade, rotation, texture.Size() / 2f, scale, SpriteEffects.None, 0);
			}
		}
	}

	// Fire Fist: a colossal fist of flame that ploughs straight through everything.
	public class FireFist : ElementProjectile
	{
		private const float Radius = 56f;
		private const int LifeTicks = 60;

		protected override Element Element => Element.Fire;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 10;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 90;
			Projectile.height = 90;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = LifeTicks;
		}

		public override void AI()
		{
			if (Projectile.localAI[0]++ == 0f)
			{
				SoundEngine.PlaySound(SoundID.Item74 with { Pitch = -0.4f, Volume = 1.3f }, Projectile.Center);
				SpellDistortionSystem.AddPulse(Projectile.Center, 200f, 24f, 18, Palette.Hot, 0.3f);
			}

			Projectile.rotation = Projectile.velocity.ToRotation();
			Lighting.AddLight(Projectile.Center, 1.5f, 0.8f, 0.2f);
			SpellDistortionSystem.Add(Projectile.Center, Radius * 2f, 6f, DistortionKind.Heat, 0f, Palette.Hot, 0.2f);

			for (int i = 0; i < 3; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius), DustID.Torch, -Projectile.velocity * 0.3f, 0, Color.White, 2f);
				dust.noGravity = true;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Scorched>(), 400);
		}

		public override void OnKill(int timeLeft)
		{
			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 8f, Projectile.owner, (float)Element.Fire, 170f);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			Vector2 forward = Projectile.rotation.ToRotationVector2();
			Vector2 side = forward.RotatedBy(MathHelper.PiOver2);

			// The arm of flame trailing behind.
			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				float t = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 at = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(Color.Lerp(palette.Cool, palette.Hot, t)) * (0.7f * t), Radius * 2.4f * (0.5f + t * 0.5f));
			}

			// The fist: a burning palm with four knuckles and a thumb.
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot), Radius * 3.2f);
			ProceduralFx.DrawOrb(center - forward * 10f, Radius * 0.8f, palette.Hot, palette.Cool, palette.Core, Projectile.localAI[0], flares: true);

			for (int k = 0; k < 4; k++)
			{
				float spread = MathHelper.Lerp(-1f, 1f, k / 3f);
				Vector2 knuckle = center + forward * Radius * 0.55f + side * spread * Radius * 0.55f;
				ProceduralTextures.Draw(ProceduralTextures.Glow, knuckle, Glow(palette.Core), Radius * 0.7f);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, center + side * Radius * 0.8f - forward * Radius * 0.1f, Glow(palette.Core) * 0.8f, Radius * 0.6f);
			return false;
		}
	}

	// Sand Coffin: sand wraps the enemy nearest the cursor, holds it fast, then crushes
	// it with a Sand Burial. ai[0] is the enemy's index.
	public class SandCoffin : ElementProjectile
	{
		private const int HoldTicks = 60;
		private const float BurialRatio = 4f;

		protected override Element Element => Element.Earth;

		private NPC Target => Main.npc[(int)Projectile.ai[0]];

		private float Wrap => MathHelper.Clamp(Projectile.localAI[0] / 20f, 0f, 1f);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = HoldTicks;
			Projectile.tileCollide = false;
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
				SoundEngine.PlaySound(SoundID.Item69 with { Pitch = -0.3f }, target.Center);
			}

			Projectile.Center = target.Center;
			target.AddBuff(ModContent.BuffType<Buffs.Petrified>(), 60);

			if (!target.boss && target.knockBackResist > 0f)
			{
				target.velocity = Vector2.Zero;
			}

			for (int i = 0; i < 3; i++)
			{
				Vector2 from = target.Center + Main.rand.NextVector2CircularEdge(target.width, target.height) * 1.4f;
				Dust dust = Dust.NewDustPerfect(from, DustID.Sand, (target.Center - from) * 0.08f, 0, default, 1.4f);
				dust.noGravity = true;
			}
		}

		// Sand Burial: the coffin closes and crushes what is inside.
		public override void OnKill(int timeLeft)
		{
			NPC target = Target;
			SoundEngine.PlaySound(SoundID.Item70 with { Volume = 1.3f }, Projectile.Center);
			Shake(6f, 15);

			for (int i = 0; i < 40; i++)
			{
				Dust.NewDustPerfect(Projectile.Center, DustID.Sand, Main.rand.NextVector2Circular(8f, 8f), 0, default, 1.8f);
			}

			if (Projectile.owner == Main.myPlayer && target.active)
			{
				float radius = Math.Max(target.width, target.height) + 40f;
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), (int)(Projectile.damage * BurialRatio), 4f, Projectile.owner, (float)Element.Earth, radius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			NPC target = Target;
			Vector2 center = target.Center - Main.screenPosition;
			float size = Math.Max(target.width, target.height) * 1.3f + 24f;
			Color sand = Stone.Lit(new Color(210, 180, 120), lightColor);
			float wrap = Wrap;

			// Bands of sand winding around the enemy, closing as the coffin forms.
			for (int i = 0; i < 6; i++)
			{
				float y = MathHelper.Lerp(-0.5f, 0.5f, i / 5f) * size;
				float twist = Projectile.localAI[0] * 0.2f + i;
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center + new Vector2(0f, y * wrap), sand * 0.9f, size * (1.2f - 0.3f * wrap), 0.3f, twist * 0.1f);
			}

			ProceduralTextures.Draw(ProceduralTextures.Disc, center, sand * (0.55f * wrap), size);
			return false;
		}
	}

	// The shadow an enemy leaves behind when the umbramancer kills it, waiting for the call
	// to rise. ai[0] is the enemy type.
	public class ShadowRemnant : ElementProjectile
	{
		public const int LifeTicks = 1800;

		protected override Element Element => Element.Dark;

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			if (Main.rand.NextBool(6))
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Wraith, 0f, -1.5f, 100, default, 1.2f);
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float pulse = 0.7f + 0.3f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3f + Projectile.identity);
			ProceduralTextures.DrawTilted(ProceduralTextures.Disc, center + new Vector2(0f, 10f), Color.Black * 0.6f, 50f, 0.3f, 0f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Palette.Hot) * (0.35f * pulse), 50f);
			return false;
		}
	}

	// A shadow soldier raised from a fallen enemy: its old shape, drawn in darkness with a
	// violet edge, fighting for the umbramancer until dismissed. ai[0] is the enemy type and
	// ai[2] its place among the army.
	public class ShadowSoldier : ElementProjectile
	{
		private const float Range = 700f;
		private const float DashSpeed = 16f;
		private const int DashInterval = 34;

		protected override Element Element => Element.Dark;

		private int NpcType => Math.Clamp((int)Projectile.ai[0], 1, NPCLoader.NPCCount - 1);

		private int Index => (int)Projectile.ai[2];

		private int Age => (int)Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
			Projectile.netImportant = true;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.timeLeft = 2;
			Projectile.localAI[0]++;
			NPC target = FindTarget(Range);

			if (target == null)
			{
				// Standing ranked behind the mage.
				float side = Index % 2 == 0 ? -1f : 1f;
				Vector2 post = Owner.Center + new Vector2(side * (50f + 30f * (Index / 2)), -20f - (Index / 2) * 6f);
				Projectile.velocity = (post - Projectile.Center) * 0.1f;
			}
			else if ((Age + Index * 5) % DashInterval == 0)
			{
				Projectile.velocity = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * DashSpeed;
			}
			else
			{
				Projectile.velocity *= 0.96f;
			}

			if (Vector2.Distance(Projectile.Center, Owner.Center) > 1600f)
			{
				Projectile.Center = Owner.Center;
			}

			if (Main.rand.NextBool(8))
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Wraith, 0f, -1f, 100, default, 1f);
				dust.noGravity = true;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Terrified>(), 180);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Main.instance.LoadNPC(NpcType);
			Texture2D texture = TextureAssets.Npc[NpcType].Value;
			int frames = Math.Max(1, Main.npcFrameCount[NpcType]);
			int frameHeight = texture.Height / frames;
			Rectangle source = new Rectangle(0, 0, texture.Width, frameHeight);
			Vector2 center = Projectile.Center - Main.screenPosition;
			float scale = MathHelper.Clamp(60f / Math.Max(texture.Width, frameHeight), 0.4f, 1.2f);
			SpriteEffects effects = Projectile.velocity.X > 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			float appear = MathHelper.Clamp(Age / 20f, 0f, 1f);

			// A violet edge around a body of pure shadow.
			Color edge = Glow(Palette.Hot) * (0.8f * appear);

			for (int i = 0; i < 4; i++)
			{
				Vector2 offset = (MathHelper.PiOver2 * i).ToRotationVector2() * 2f;
				Main.EntitySpriteDraw(texture, center + offset, source, Ink.Apply(edge), 0f, source.Size() / 2f, scale, effects, 0);
			}

			Main.EntitySpriteDraw(texture, center, source, Ink.Apply(new Color(12, 6, 20)) * appear, 0f, source.Size() / 2f, scale, effects, 0);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center + new Vector2(0f, -frameHeight * scale * 0.2f), Glow(new Color(170, 90, 255)) * appear, 18f);
			return false;
		}
	}

	// Supernova: orbs of blood circle the hemomancer until called; then they fly at the
	// cursor and burst. ai[0] is its place in the ring; ai[2] becomes 1 once launched.
	public class BloodOrb : ElementProjectile
	{
		public const int Count = 6;

		private const float OrbitRadius = 64f;
		private const float LaunchSpeed = 17f;
		private const int FlightTicks = 50;
		private const float BurstRadius = 95f;

		protected override Element Element => Element.Blood;

		private bool Launched => Projectile.ai[2] == 1f;

		public override void SetDefaults()
		{
			Projectile.width = 22;
			Projectile.height = 22;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		// Sends every waiting orb of this owner at the cursor; true if there were any.
		public static bool LaunchAll(Player owner)
		{
			bool any = false;

			foreach (Projectile orb in Main.ActiveProjectiles)
			{
				if (orb.owner == owner.whoAmI && orb.type == ModContent.ProjectileType<BloodOrb>() && orb.ai[2] == 0f)
				{
					Vector2 aim = (Main.MouseWorld - orb.Center).SafeNormalize(Vector2.UnitX);
					orb.velocity = aim.RotatedByRandom(0.2f) * LaunchSpeed;
					orb.ai[2] = 1f;
					orb.timeLeft = FlightTicks;
					orb.netUpdate = true;
					any = true;
				}
			}

			return any;
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;

			if (!Launched)
			{
				Projectile.timeLeft = 2;
				float angle = Projectile.localAI[0] * 0.06f + MathHelper.TwoPi * Projectile.ai[0] / Count;
				Projectile.Center = Owner.Center + angle.ToRotationVector2() * OrbitRadius;
				Projectile.velocity = Vector2.Zero;
			}
			else
			{
				Projectile.tileCollide = true;
			}

			Lighting.AddLight(Projectile.Center, 0.6f, 0.1f, 0.1f);
		}

		public override bool? CanDamage() => Launched ? null : false;

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Hemorrhage>(), 300);
		}

		public override void OnKill(int timeLeft)
		{
			if (!Launched)
			{
				return;
			}

			SoundEngine.PlaySound(SoundID.NPCDeath19 with { Volume = 0.7f }, Projectile.Center);

			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 5f, Projectile.owner, (float)Element.Blood, BurstRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot) * 0.6f, 50f);
			ProceduralFx.DrawOrb(center, 10f, palette.Hot, palette.Cool, palette.Core, Projectile.localAI[0]);
			return false;
		}
	}

	// Ice Clone: a frozen statue of the cryomancer left at a point. Enemies that come close
	// freeze solid; when it melts away it shatters in a burst of cold. ai[0] is how long it
	// stands.
	public class IceClone : ElementProjectile
	{
		private const float FreezeRadius = 90f;
		private const float ShatterRadius = 160f;

		private static Asset<Texture2D> body;

		protected override Element Element => Element.Ice;

		public override void SetDefaults()
		{
			Projectile.width = 20;
			Projectile.height = 42;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (Projectile.localAI[0]++ == 0f)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 600;
				Projectile.direction = Owner.direction;
				SoundEngine.PlaySound(SoundID.Item30, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.velocity = Vector2.Zero;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.friendly && npc.lifeMax > 5 && Vector2.Distance(npc.Center, Projectile.Center) < FreezeRadius)
				{
					npc.AddBuff(ModContent.BuffType<Buffs.DeepFreeze>(), 90);
				}
			}

			Lighting.AddLight(Projectile.Center, 0.4f, 0.7f, 1f);
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 1.3f }, Projectile.Center);
			DustBurst(40, 7f);

			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 6f, Projectile.owner, (float)Element.Ice, ShatterRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			body ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Elements/Players/IceBody", AssetRequestMode.ImmediateLoad);
			Texture2D texture = body.Value;
			int frameHeight = texture.Height / ElementalFormPlayer.BodyFrameCount;
			Rectangle source = new Rectangle(0, 0, texture.Width, frameHeight);
			Vector2 feet = Projectile.Bottom - Main.screenPosition;
			SpriteEffects effects = Projectile.direction == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			float melt = MathHelper.Clamp(Projectile.timeLeft / 60f, 0.3f, 1f);

			ProceduralTextures.Draw(ProceduralTextures.Glow, Projectile.Center - Main.screenPosition, Glow(Palette.Cool) * 0.5f, FreezeRadius * 2f);
			Main.EntitySpriteDraw(texture, feet, source, Ink.Apply(new Color(150, 210, 255)) * (0.85f * melt), 0f, new Vector2(source.Width / 2f, source.Height), 1f, effects, 0);
			Main.EntitySpriteDraw(texture, feet, source, Glow(new Color(200, 240, 255)) * (0.35f * melt), 0f, new Vector2(source.Width / 2f, source.Height), 1.05f, effects, 0);
			return false;
		}
	}

	// Cruel Sun: a small sun hurled at the cursor. It swells as it flies and bursts with
	// a blast that grows with it.
	public class CruelSun : ElementProjectile
	{
		private const int LifeTicks = 70;
		private const float StartRadius = 14f;
		private const float EndRadius = 60f;

		protected override Element Element => Element.Solar;

		private float Growth => Projectile.localAI[0] / LifeTicks;

		private float Radius => MathHelper.Lerp(StartRadius, EndRadius, Growth);

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 15;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.velocity *= 0.975f;
			Lighting.AddLight(Projectile.Center, 1.5f * (0.5f + Growth), 1f, 0.3f);
			SpellDistortionSystem.Add(Projectile.Center, Radius * 3f, 5f, DistortionKind.Heat, 0f, Palette.Hot, 0.2f);

			if (Main.rand.NextBool(2))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2CircularEdge(Radius, Radius), DustID.SolarFlare, Main.rand.NextVector2Circular(3f, 3f), 0, Color.White, 1.5f);
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(Radius * 2f)));
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 1.4f, Pitch = -0.4f }, Projectile.Center);
			Shake(10f, 25);

			if (Projectile.owner == Main.myPlayer)
			{
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage * 3, 10f, Projectile.owner, (float)Element.Solar, Radius * 5f);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float radius = Radius;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * 0.6f, radius * 7f);

			for (int i = 0; i < 8; i++)
			{
				float angle = Projectile.localAI[0] * 0.05f + MathHelper.TwoPi * i / 8f;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(palette.Hot) * 0.5f, radius * 5f, radius * 0.35f, angle);
			}

			ProceduralFx.DrawOrb(center, radius, palette.Hot, palette.Cool, palette.Core, Projectile.localAI[0], flares: true);
			return false;
		}
	}

	// Psychic Storm: rocks tear free and rise to circle the nebula cultist, then are hurled
	// one after another at the cursor. ai[0] is how many rocks.
	public class PsychicStorm : ElementProjectile
	{
		private const int RiseTicks = 30;
		private const int ThrowInterval = 5;
		private const float OrbitRadius = 90f;
		private const float ThrowSpeed = 20f;

		private static readonly Asset<Texture2D>[] rocks = new Asset<Texture2D>[3];

		protected override Element Element => Element.Nebula;

		private int Rocks => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 8;

		private int Age => (int)Projectile.localAI[0];

		private int Thrown => Math.Max(0, (Age - RiseTicks) / ThrowInterval);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 200;
			Projectile.tileCollide = false;
		}

		private Vector2 RockPosition(int i)
		{
			float rise = MathHelper.Clamp(Age / (float)RiseTicks, 0f, 1f);
			float angle = Age * 0.07f + MathHelper.TwoPi * i / Rocks;
			return Owner.Center + angle.ToRotationVector2() * OrbitRadius * rise + new Vector2(0f, 60f * (1f - rise));
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item117 with { Pitch = -0.6f }, Owner.Center);
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;
			Form.PoseSummon(4);

			if (Age >= RiseTicks && (Age - RiseTicks) % ThrowInterval == 0)
			{
				int rock = Thrown - 1;

				if (rock >= Rocks)
				{
					Projectile.Kill();
					return;
				}

				if (rock >= 0 && Projectile.owner == Main.myPlayer)
				{
					Vector2 from = RockPosition(rock);
					Vector2 velocity = (Main.MouseWorld - from).SafeNormalize(Vector2.UnitX).RotatedByRandom(0.1f) * ThrowSpeed;
					Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, velocity, ModContent.ProjectileType<SpellBolt>(), Projectile.damage, 5f, Projectile.owner, Spellbook.PsychicRock.Id);
					SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.4f }, from);
				}
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			for (int i = Math.Max(0, Thrown); i < Rocks; i++)
			{
				int variant = i % 3;
				rocks[variant] ??= ModContent.Request<Texture2D>($"LunaticMovset/Content/Assets/Utils/NebulaSky/Misc_FloatingRock_{variant}", AssetRequestMode.ImmediateLoad);
				Texture2D texture = rocks[variant].Value;
				Vector2 at = RockPosition(i) - Main.screenPosition;
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(Palette.Hot) * 0.5f, 50f);
				Main.EntitySpriteDraw(texture, at, null, Stone.Lit(Color.White, lightColor), Age * 0.05f + i, texture.Size() / 2f, 2f, SpriteEffects.None, 0);
			}

			return false;
		}
	}

	// Star Platinum: a spectral guardian of stardust stands before the cultist and rains
	// punches at the cursor while the button is held. ai[0] is the slot it was cast from.
	public class StandRush : ElementProjectile
	{
		private const int MaxTicks = 180;
		private const float Reach = 90f;
		private const float Width = 90f;

		private static Asset<Texture2D> body;

		protected override Element Element => Element.Stardust;

		private int Slot => (int)Projectile.ai[0];

		private int Age => (int)Projectile.localAI[0];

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
			Projectile.localNPCHitCooldown = 4;
		}

		public override void AI()
		{
			if (!OwnerInForm || (Projectile.owner == Main.myPlayer && !Form.SlotHeld(Slot)))
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Form.PoseCast(4);

			if (Projectile.owner == Main.myPlayer && Form.Aim != Projectile.velocity)
			{
				Projectile.velocity = Form.Aim;
				Projectile.netUpdate = true;
			}

			Projectile.Center = Owner.Center + Projectile.velocity * 50f;

			if (Age % 6 == 0)
			{
				SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.3f + Main.rand.NextFloat(0.3f), Volume = 0.6f, MaxInstances = 6 }, Projectile.Center);
			}

			if (Age % 30 == 1)
			{
				CombatText.NewText(Utils.CenteredRectangle(Projectile.Center + Projectile.velocity * 40f, new Vector2(40f)), Palette.Core, "ORA!", dramatic: true);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 middle = Projectile.Center + Projectile.velocity * Reach * 0.6f;
			return targetHitbox.Intersects(Utils.CenteredRectangle(middle, new Vector2(Reach + Width) * 0.8f));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (!target.boss && target.knockBackResist > 0f)
			{
				target.velocity = Projectile.velocity * 2f;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			body ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Elements/Players/StardustBody", AssetRequestMode.ImmediateLoad);
			Texture2D texture = body.Value;
			ElementPalette palette = Palette;
			int frameHeight = texture.Height / ElementalFormPlayer.BodyFrameCount;
			Rectangle source = new Rectangle(0, frameHeight * 8, texture.Width, frameHeight);
			Vector2 center = Projectile.Center - Main.screenPosition;
			SpriteEffects effects = Projectile.velocity.X > 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

			// The guardian itself: a larger, ghostly figure of stardust.
			Main.EntitySpriteDraw(texture, center, source, Glow(palette.Hot) * 0.55f, 0f, source.Size() / 2f, 1.6f, effects, 0);

			// A blur of fists hammering forward.
			Vector2 forward = Projectile.velocity;
			Vector2 side = forward.RotatedBy(MathHelper.PiOver2);

			for (int i = 0; i < 7; i++)
			{
				float phase = (Age * 0.9f + i * 1.7f) % 1f;
				Vector2 fist = center + forward * (20f + phase * Reach) + side * (float)Math.Sin(i * 2.3f + Age) * Width * 0.35f;
				ProceduralTextures.Draw(ProceduralTextures.Glow, fist, Glow(palette.Core) * (1f - phase * 0.5f), 34f);
				ProceduralTextures.Draw(ProceduralTextures.Glow, fist, Glow(palette.Hot) * 0.7f, 22f);
			}

			return false;
		}
	}
}
