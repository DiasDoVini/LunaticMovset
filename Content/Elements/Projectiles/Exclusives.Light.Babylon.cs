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
	// The treasury the Gate of Babylon draws from: famous blades and spears of this world,
	// drawn with their own item sprites, and above all the Empress of Light's ethereal
	// lances, white blades of light that shift through every colour.
	public static class BabylonArsenal
	{
		public static readonly int[] Swords =
		{
			ItemID.Excalibur, ItemID.TrueExcalibur, ItemID.TerraBlade, ItemID.Starfury, ItemID.EnchantedSword,
			ItemID.BeamSword, ItemID.Muramasa, ItemID.InfluxWaver, ItemID.StarWrath, ItemID.Meowmere,
			ItemID.BreakerBlade, ItemID.Keybrand, ItemID.FieryGreatsword, ItemID.Frostbrand, ItemID.NightsEdge,
			ItemID.TrueNightsEdge, ItemID.TheHorsemansBlade, ItemID.Seedler, ItemID.Zenith,
		};

		public static readonly int[] Spears =
		{
			ItemID.Gungnir, ItemID.NorthPole, ItemID.DarkLance, ItemID.ChlorophytePartisan, ItemID.Trident,
			ItemID.MushroomSpear, ItemID.DayBreak,
		};

		private static Asset<Texture2D>[] textures;

		// Weapon indices: swords first, then spears, then one past the end for a lance of light.
		public static int Count => Swords.Length + Spears.Length + 1;

		public static bool IsLight(int index) => index >= Swords.Length + Spears.Length;

		// How often the gate sends an ethereal lance rather than a weapon of the treasury.
		private const float LanceChance = 0.65f;

		public static int Lance => Swords.Length + Spears.Length;

		public static int RandomAny() => Main.rand.NextFloat() < LanceChance ? Lance : Main.rand.Next(Lance);

		// The sword rain: mostly lances, with the odd sword of the treasury among them.
		public static int RandomRain() => Main.rand.NextBool(4) ? RandomSword() : Lance;

		public static int RandomSword() => Main.rand.Next(Swords.Length);

		public static Texture2D Texture(int index)
		{
			textures ??= new Asset<Texture2D>[Swords.Length + Spears.Length];
			int item = index < Swords.Length ? Swords[index] : Spears[index - Swords.Length];
			textures[index] ??= ModContent.Request<Texture2D>($"Terraria/Images/Item_{item}", AssetRequestMode.ImmediateLoad);
			return textures[index].Value;
		}

		// Item sprites hold their weapons pointing up and to the right, so a quarter turn
		// more than the direction of flight lines the point up with it.
		public const float SpriteAngle = MathHelper.PiOver4;

		// The colour an ethereal lance shines with: each has its own place on the rainbow and
		// drifts along it, as the Empress's do.
		public static Color LanceHue(int identity, float time)
		{
			return Main.hslToRgb((identity * 0.137f + time * 0.008f) % 1f, 1f, 0.62f);
		}

		// An ethereal lance, pointing along rotation: the coloured blade and a white core.
		public static void DrawLance(Vector2 center, float rotation, Color hue, float opacity, float scale)
		{
			Texture2D texture = Spellbook.PrismLanceArt.Texture;
			Vector2 origin = texture.Size() / 2f;
			Main.EntitySpriteDraw(texture, center, null, ProceduralTextures.Additive(Ink.Apply(hue)) * opacity, rotation, origin, scale, SpriteEffects.None, 0);
			Main.EntitySpriteDraw(texture, center, null, ProceduralTextures.Additive(Color.White) * opacity, rotation, origin, scale * new Vector2(0.9f, 0.45f), SpriteEffects.None, 0);
		}

		// A golden rift in the air, the mouth of the treasury.
		public static void DrawGate(Vector2 center, float size, float facing, float time, float opacity)
		{
			Color gold = new Color(255, 205, 90);
			Color core = new Color(255, 245, 200);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(gold) * (0.55f * opacity), size * 2.2f);
			ProceduralTextures.DrawTilted(ProceduralTextures.Disc, center, new Color(40, 25, 0) * (0.65f * opacity), size * 1.2f, 0.45f, facing + MathHelper.PiOver2);

			for (int i = 0; i < 3; i++)
			{
				float ripple = (time * 0.03f + i / 3f) % 1f;
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(gold) * ((1f - ripple) * 0.8f * opacity), size * (0.6f + ripple * 0.9f), 0.45f, facing + MathHelper.PiOver2);
			}

			ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(core) * opacity, size * 1.3f, 0.45f, facing + MathHelper.PiOver2);
		}
	}

	// One weapon from the treasury: it slides out of a golden gate, launches at its mark
	// and, if it misses, stays stuck in the ground a moment. ai[0] is the weapon (see
	// BabylonArsenal), ai[1] how long it takes to emerge, ai[2] the enemy + 1 it hunts (0
	// to fly straight along its first velocity).
	public class BabylonWeapon : ElementProjectile
	{
		private const int DefaultEmerge = 12;
		private const float Homing = 0.06f;
		private const int StickTicks = 45;
		private const float Scale = 1.35f;
		private const float LanceScale = 1.1f;
		private const float TelegraphLength = 900f;

		private Vector2 direction;
		private float speed;
		private bool stuck;

		protected override Element Element => Element.Light;

		private int Weapon => Math.Clamp((int)Projectile.ai[0], 0, BabylonArsenal.Count - 1);

		private int Emerge => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : DefaultEmerge;

		private int Age => (int)Projectile.localAI[0];

		private NPC Target => Projectile.ai[2] > 0f ? Main.npc[(int)Projectile.ai[2] - 1] : null;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 7;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 20;
			Projectile.height = 20;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 3;
			Projectile.timeLeft = 240;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 30;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				direction = Projectile.velocity.SafeNormalize(Vector2.UnitY);
				speed = Math.Max(8f, Projectile.velocity.Length());
			}

			Projectile.localAI[0]++;

			if (stuck)
			{
				Projectile.velocity = Vector2.Zero;
				return;
			}

			NPC target = Target;
			bool hunting = target != null && target.active && target.life > 0;

			if (Age <= Emerge)
			{
				// Still coming out of the gate: it turns to face its mark and waits.
				Projectile.velocity = Vector2.Zero;

				if (hunting)
				{
					direction = (target.Center - Projectile.Center).SafeNormalize(direction);
				}

				if (Age == Emerge)
				{
					Projectile.velocity = direction * speed;
					Projectile.tileCollide = true;
					SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.5f, Volume = 0.5f, MaxInstances = 8 }, Projectile.Center);
				}

				Projectile.rotation = direction.ToRotation() + BabylonArsenal.SpriteAngle;
				return;
			}

			if (hunting)
			{
				Vector2 wanted = (target.Center - Projectile.Center).SafeNormalize(direction) * speed;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, Homing);
			}

			direction = Projectile.velocity.SafeNormalize(direction);
			Projectile.rotation = direction.ToRotation() + BabylonArsenal.SpriteAngle;
			Lighting.AddLight(Projectile.Center, 0.9f, 0.8f, 0.4f);
		}

		// A miss buries the weapon in the ground, where it lingers before fading.
		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			stuck = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.position += oldVelocity * 0.5f;
			Projectile.velocity = Vector2.Zero;
			Projectile.timeLeft = StickTicks;
			SoundEngine.PlaySound(SoundID.Dig with { Volume = 0.6f }, Projectile.Center);
			return false;
		}

		public override bool? CanDamage()
		{
			return stuck || Age <= Emerge ? false : null;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.RadiantMark>(), 240);

			for (int i = 0; i < 6; i++)
			{
				Dust dust = Dust.NewDustPerfect(target.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(5f, 5f), 0, Color.White, 1.4f);
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float facing = direction.ToRotation();
			float fade = stuck ? MathHelper.Clamp(Projectile.timeLeft / (float)StickTicks, 0f, 1f) : 1f;
			bool emerging = Age <= Emerge;
			float emerge = emerging ? MathHelper.Clamp(Age / (float)Emerge, 0f, 1f) : 1f;

			bool lance = BabylonArsenal.IsLight(Weapon);
			Color hue = lance ? BabylonArsenal.LanceHue(Projectile.identity, Age) : new Color(255, 205, 90);

			if (emerging)
			{
				BabylonArsenal.DrawGate(center - direction * 20f, 70f, facing, Age, MathHelper.Clamp(emerge * 2f, 0f, 1f));

				// The Empress's warning: a thin line of light along the path the lance will take.
				if (lance)
				{
					ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center + direction * (TelegraphLength / 2f), Glow(hue) * (0.45f * emerge), TelegraphLength, 4f, facing);
				}
			}
			else if (!stuck)
			{
				for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
				{
					if (Projectile.oldPos[i] == Vector2.Zero)
					{
						continue;
					}

					float trail = 1f - i / (float)Projectile.oldPos.Length;
					Vector2 at = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;

					if (lance)
					{
						BabylonArsenal.DrawLance(at, facing, hue, 0.35f * trail, LanceScale * trail);
					}
					else
					{
						ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(hue) * (0.4f * trail), 46f * trail);
					}
				}
			}

			if (lance)
			{
				ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(hue) * (0.3f * fade * emerge), 60f);
				BabylonArsenal.DrawLance(center, facing, hue, emerge * fade, LanceScale * (0.6f + 0.4f * emerge));
				return false;
			}

			Texture2D texture = BabylonArsenal.Texture(Weapon);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(new Color(255, 215, 110)) * (0.35f * fade * emerge), 70f);
			Main.EntitySpriteDraw(texture, center, null, Ink.Apply(Color.White) * (emerge * fade), Projectile.rotation, texture.Size() / 2f, Scale * (0.6f + 0.4f * emerge), SpriteEffects.None, 0);
			return false;
		}
	}

	// The Gate of Babylon: golden gates open in a great arc behind the photomancer, and
	// in the sky above every enemy, and from them the treasury rains its weapons. ai[0]
	// is how long it stays open.
	public class GateOfBabylon : ElementProjectile
	{
		private const int OpenTicks = 20;
		private const int FireInterval = 20;
		private const int SkyInterval = 5;
		private const float Reach = 1300f;
		private const float Speed = 26f;
		private const int FinalVolley = 25;
		private const int MinGates = 8;
		private const int ExtraGates = 8;
		private const int WingFrames = 11;
		private const int WingFrameTicks = 5;
		private const float WingScale = 1.2f;

		private static Asset<Texture2D> wings;

		protected override Element Element => Element.Light;

		private int Age => (int)Projectile.localAI[0];

		private int Gates => MinGates + (int)(Projectile.localAI[1] * ExtraGates);

		private float Openness => MathHelper.Min(MathHelper.Clamp(Age / (float)OpenTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)OpenTicks, 0f, 1f));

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

		// Gates fan out in an arc above and behind the mage, each at its own distance.
		private Vector2 GatePosition(int i)
		{
			float t = (i + 0.5f) / Gates;
			float angle = MathHelper.Lerp(-MathHelper.Pi + 0.2f, -0.2f, t);
			float radius = 170f + (i % 3) * 50f;
			return Owner.Center + angle.ToRotationVector2() * radius;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 420;
				Projectile.localAI[1] = Form.Power.PoolProgress;
				SoundEngine.PlaySound(SoundID.Item119 with { Pitch = 0.3f }, Owner.Center);
				SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.4f, Volume = 1.2f }, Owner.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;
			SpellDistortionSystem.SetBrightness(0.12f * Openness);
			Lighting.AddLight(Owner.Center - new Vector2(0f, 180f), 1.2f, 1f, 0.5f);

			if (Projectile.owner != Main.myPlayer || Age < OpenTicks)
			{
				return;
			}

			// Every gate behind the mage fires in turn.
			for (int i = 0; i < Gates; i++)
			{
				bool volley = Projectile.timeLeft == FinalVolley;

				if (volley || (Age + i * 7) % FireInterval == 0)
				{
					Launch(GatePosition(i), RandomTarget(), BabylonArsenal.RandomAny(), 10);
				}
			}

			// And gates open in the sky over the enemies themselves.
			if (Age % SkyInterval == 0 && RandomTarget() is NPC mark)
			{
				Vector2 sky = mark.Center + new Vector2(Main.rand.NextFloat(-200f, 200f), -Main.rand.NextFloat(380f, 520f));
				Launch(sky, mark, BabylonArsenal.RandomAny(), 12);
			}
		}

		private void Launch(Vector2 from, NPC target, int weapon, int emerge)
		{
			Vector2 aim = target?.Center ?? Main.MouseWorld;
			Vector2 velocity = (aim - from).SafeNormalize(Vector2.UnitY) * Speed;
			int mark = target != null ? target.whoAmI + 1 : 0;
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, velocity, ModContent.ProjectileType<BabylonWeapon>(), Projectile.damage, 4f, Projectile.owner, weapon, emerge, mark);
		}

		private NPC RandomTarget()
		{
			NPC chosen = null;
			int seen = 0;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.CanBeChasedBy() && Vector2.Distance(npc.Center, Owner.Center) < Reach && Main.rand.NextBool(++seen))
				{
					chosen = npc;
				}
			}

			return chosen;
		}

		// While the gate is open the photomancer wears the Empress of Light's wings, beating
		// slowly and shimmering through the rainbow. Projectiles draw before players, so they
		// sit behind the body.
		private void DrawWings(float open)
		{
			wings ??= ModContent.Request<Texture2D>("Terraria/Images/Extra_159", AssetRequestMode.ImmediateLoad);
			Texture2D texture = wings.Value;
			int frameHeight = texture.Height / WingFrames;
			int frame = Age / WingFrameTicks % WingFrames;
			Rectangle source = new(0, frame * frameHeight, texture.Width, frameHeight);
			Vector2 at = Owner.Center + new Vector2(0f, -6f + Owner.gfxOffY) - Main.screenPosition;
			Vector2 origin = source.Size() / 2f;
			Color hue = Main.hslToRgb(Age * 0.004f % 1f, 1f, 0.7f);

			Main.EntitySpriteDraw(texture, at, source, Ink.Apply(Color.White) * (0.85f * open), 0f, origin, WingScale, SpriteEffects.None, 0);
			Main.EntitySpriteDraw(texture, at, source, Glow(hue) * (0.6f * open), 0f, origin, WingScale * 1.06f, SpriteEffects.None, 0);
			ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(hue) * (0.3f * open), 260f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float open = Openness;
			DrawWings(open);

			for (int i = 0; i < Gates; i++)
			{
				Vector2 at = GatePosition(i) - Main.screenPosition;
				float facing = (GatePosition(i) - Owner.Center).ToRotation();
				float size = 90f * open * (0.85f + 0.15f * (float)Math.Sin(Age * 0.1f + i));
				BabylonArsenal.DrawGate(at, size, facing, Age + i * 11, open);
			}

			return false;
		}
	}

	// A great sword of light swung in a wide arc before the photomancer; at the end of the
	// swing its edge flies on as a crescent of light. ai[0] is the side it swings toward
	// (the facing) and ai[1] the angle it is aimed at.
	public class LightSwordSwing : ElementProjectile
	{
		private const int SwingTicks = 16;
		private const float Arc = 2.6f;
		private const float BladeLength = 170f;
		private const int TrailCopies = 8;

		private static Asset<Texture2D> excalibur;

		protected override Element Element => Element.Light;

		private float Side => Projectile.ai[0] >= 0f ? 1f : -1f;

		private float AngleAt(float progress)
		{
			float eased = 1f - (1f - progress) * (1f - progress);
			return Projectile.ai[1] - Side * Arc / 2f + Side * Arc * eased;
		}

		private float Progress => MathHelper.Clamp(Projectile.localAI[0] / SwingTicks, 0f, 1f);

		private Vector2 Tip => Owner.Center + AngleAt(Progress).ToRotationVector2() * BladeLength;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = SwingTicks + 2;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = SwingTicks + 2;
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
				SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.2f, Volume = 1.2f }, Owner.Center);
			}

			Projectile.Center = Tip;
			Form.PoseCast(4);
			Lighting.AddLight(Tip, 1f, 0.9f, 0.5f);

			if (Projectile.localAI[0] == SwingTicks && Projectile.owner == Main.myPlayer)
			{
				Vector2 aim = Projectile.ai[1].ToRotationVector2();
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Owner.Center + aim * 40f, aim * 16f, ModContent.ProjectileType<SpellBolt>(), Projectile.damage, 6f, Projectile.owner, Spellbook.LightCrescent.Id);
				SoundEngine.PlaySound(SoundID.Item60, Owner.Center);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float collisionPoint = 0f;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Owner.Center, Tip, 36f, ref collisionPoint);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.RadiantMark>(), 300);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			excalibur ??= ModContent.Request<Texture2D>($"Terraria/Images/Item_{ItemID.Excalibur}", AssetRequestMode.ImmediateLoad);
			Texture2D texture = excalibur.Value;
			Vector2 hilt = Owner.Center - Main.screenPosition;
			Color gold = new Color(255, 215, 110);
			float progress = Progress;

			// A fan of light where the blade has been.
			for (int i = TrailCopies; i >= 1; i--)
			{
				float back = Math.Max(0f, progress - i * 0.06f);
				float angle = AngleAt(back);
				Vector2 middle = hilt + angle.ToRotationVector2() * BladeLength * 0.55f;
				float fade = 1f - i / (float)(TrailCopies + 1);
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, middle, Glow(gold) * (0.35f * fade), BladeLength * 1.1f, 26f, angle);
			}

			float rotation = AngleAt(progress) + BabylonArsenal.SpriteAngle;
			float diagonal = (float)Math.Sqrt(texture.Width * texture.Width + texture.Height * texture.Height);
			float scale = BladeLength / diagonal;
			Main.EntitySpriteDraw(texture, hilt, null, Ink.Apply(Color.White), rotation, new Vector2(0f, texture.Height), scale, SpriteEffects.None, 0);
			ProceduralTextures.Draw(ProceduralTextures.Glow, Tip - Main.screenPosition, Glow(gold), 60f);
			return false;
		}
	}

	// Sun Dance, after the Empress of Light: great blades of sunlight open around the
	// photomancer like the petals of a flower and wheel about them, cutting everything they
	// sweep across. ai[0] is how long it lasts.
	public class SunDance : ElementProjectile
	{
		private const int Rays = 8;
		private const float RayLength = 460f;
		private const float RayWidth = 34f;
		private const float Turn = 0.035f;
		private const int GrowTicks = 20;
		private const int Frames = 2;

		private static Asset<Texture2D> ray;

		protected override Element Element => Element.Light;

		private int Age => (int)Projectile.localAI[0];

		private int Life => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 90;

		// How far the rays reach: they open out, hold, and draw back in at the end.
		private float Reach => RayLength * MathHelper.Clamp(Math.Min(Age / (float)GrowTicks, Projectile.timeLeft / (float)GrowTicks), 0f, 1f);

		private float AngleOf(int i) => Age * Turn + MathHelper.TwoPi * i / Rays;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 90;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 15;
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
				Projectile.timeLeft = Life;
				SoundEngine.PlaySound(SoundID.Item163 with { Volume = 1.1f }, Owner.Center);
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;
			Lighting.AddLight(Owner.Center, 1.2f, 1.1f, 0.8f);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			for (int i = 0; i < Rays; i++)
			{
				float collisionPoint = 0f;
				Vector2 tip = Owner.Center + AngleOf(i).ToRotationVector2() * Reach;

				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Owner.Center, tip, RayWidth, ref collisionPoint))
				{
					return true;
				}
			}

			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.RadiantMark>(), 300);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ray ??= ModContent.Request<Texture2D>("Terraria/Images/Projectile_" + ProjectileID.FairyQueenSunDance, AssetRequestMode.ImmediateLoad);
			Texture2D texture = ray.Value;
			int frameHeight = texture.Height / Frames;
			Rectangle outline = new(0, 0, texture.Width, frameHeight);
			Rectangle fill = new(0, frameHeight, texture.Width, frameHeight);

			// The ray texture is widest near its left end and tapers to a point on the right.
			Vector2 origin = new(0f, frameHeight / 2f);
			Vector2 center = Owner.Center - Main.screenPosition;
			float reach = Reach;

			if (reach <= 1f)
			{
				return false;
			}

			Vector2 scale = new(reach / texture.Width, RayWidth * 2f / frameHeight);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(new Color(255, 240, 200)) * 0.5f, reach * 0.8f);

			for (int i = 0; i < Rays; i++)
			{
				float angle = AngleOf(i);
				Color hue = Main.hslToRgb((i / (float)Rays + Age * 0.005f) % 1f, 1f, 0.65f);
				Main.EntitySpriteDraw(texture, center, fill, Glow(hue) * 0.8f, angle, origin, scale, SpriteEffects.None, 0);
				Main.EntitySpriteDraw(texture, center, fill, Glow(Color.White) * 0.6f, angle, origin, scale * new Vector2(0.95f, 0.4f), SpriteEffects.None, 0);
				Main.EntitySpriteDraw(texture, center, outline, Glow(hue) * 0.5f, angle, origin, scale, SpriteEffects.None, 0);
			}

			return false;
		}
	}
}
