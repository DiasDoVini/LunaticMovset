using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace LunaticMovset.Content.Elements.Projectiles
{
	public enum BoltLook
	{
		Orb,
		Needle,
		Rock,
		Blade,
		Spark,
		Hole,
		Lance,
		Drop,
	}

	// A thrown or fired spell: see SpellBolt.
	public sealed class BoltSpec : SpellSpec
	{
		public BoltLook Look = BoltLook.Orb;
		public float Radius = 8f;
		public int Pierce = 1;
		public int Life = 120;
		public float Gravity;
		public float MaxFallSpeed = 16f;
		public float Drag = 1f;
		public float Homing;
		public float HomingRange = 500f;
		public bool TileCollide = true;
		public int Bounces;
		public int HitCooldown = 10;

		// On death: a burst of the element, as a share of the bolt's damage.
		public float BlastRadius;
		public float BlastRatio = 1f;
		public bool BlastLightning;

		// On hit.
		public int Debuff;
		public int DebuffTime = 180;
		public float Slow = 1f;
		public float LifeSteal;
		public int ArmorPenetration;
		public int Chain;
		public float ChainRange = 280f;
		public float ChainRatio = 0.6f;

		// While flying.
		public float Pull;
		public float PullRange;
		public int ZapInterval;
		public float ZapRange = 220f;
		public float ZapRatio = 0.5f;

		// Terrain: MineRadius (world pixels) carves along the path, or once where the bolt
		// dies when MineOnImpact is set. Erase removes tiles without dropping them.
		public float MineRadius;
		public int MineBudget = 60;
		public bool MineOnImpact;
		public bool Erase;

		public SoundStyle? DeathSound;

		// Drawn with this sprite instead of the look, when set.
		public SpriteArt Art;
	}

	// One class for every thrown or fired spell, shaped by its BoltSpec. ai[0] is the spec
	// id, ai[1] an optional hue (0 to 1) for prism colours.
	public class SpellBolt : ElementProjectile
	{
		private const int TrailLength = 8;

		private BoltSpec Spec => SpecRegistry<BoltSpec>.Get(Projectile.ai[0]);

		protected override Element Element => Spec.Element;

		private int Age => (int)Projectile.localAI[0];

		private int bounces;
		private int mined;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
			ProjectileID.Sets.TrailingMode[Type] = 2;
		}

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 120;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}

		public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
		{
			BoltSpec spec = Spec;
			Projectile.penetrate = spec.Pierce;
			Projectile.timeLeft = spec.Life;
			Projectile.tileCollide = spec.TileCollide;
			Projectile.localNPCHitCooldown = spec.HitCooldown;

			int size = Math.Max(8, (int)(spec.Radius * 1.6f));
			Projectile.Resize(size, size);
		}

		public override void AI()
		{
			BoltSpec spec = Spec;
			Projectile.localAI[0]++;

			// Kept in sync each tick too, since OnSpawn only runs where the bolt was made.
			Projectile.tileCollide = spec.TileCollide && (spec.MineRadius <= 0f || spec.MineOnImpact);

			if (spec.Gravity > 0f && Projectile.velocity.Y < spec.MaxFallSpeed)
			{
				Projectile.velocity.Y += spec.Gravity;
			}

			if (spec.Drag != 1f)
			{
				Projectile.velocity *= spec.Drag;
			}

			if (spec.Homing > 0f && Age > 6)
			{
				Home(spec);
			}

			if (spec.Pull > 0f)
			{
				PullEnemies(spec);
			}

			if (spec.ZapInterval > 0 && Age % spec.ZapInterval == 0 && Projectile.owner == Main.myPlayer)
			{
				Zap(spec);
			}

			if (spec.MineRadius > 0f && !spec.MineOnImpact && Age % 2 == 0)
			{
				Mine(spec);
			}

			if (spec.Art != null)
			{
				Projectile.rotation = spec.Art.RotationFor(Projectile.velocity, Projectile.rotation);
			}
			else
			{
				Projectile.rotation = spec.Look == BoltLook.Rock ? Projectile.rotation + Projectile.velocity.X * 0.03f : Projectile.velocity.ToRotation();
			}

			Lighting.AddLight(Projectile.Center, Tint.ToVector3() * 0.6f);

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(spec.Radius, spec.Radius), ElementDust, -Projectile.velocity * 0.1f, 0, Color.White, 1f);
				dust.noGravity = true;
			}
		}

		private Color Tint => Projectile.ai[1] > 0f ? Main.hslToRgb(Projectile.ai[1] % 1f, 1f, 0.7f) : Palette.Hot;

		private void Home(BoltSpec spec)
		{
			NPC target = FindTarget(spec.HomingRange);

			if (target == null)
			{
				return;
			}

			float speed = Math.Max(Projectile.velocity.Length(), 4f);
			Vector2 wanted = (target.Center - Projectile.Center).SafeNormalize(Vector2.Zero) * speed;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, spec.Homing);
		}

		private void PullEnemies(BoltSpec spec)
		{
			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f || npc.dontTakeDamage)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - npc.Center;
				float distance = toCenter.Length();

				if (distance > spec.PullRange || distance < 8f)
				{
					continue;
				}

				npc.velocity += toCenter / distance * spec.Pull * (1f - distance / spec.PullRange) * npc.knockBackResist;
			}
		}

		private void Zap(BoltSpec spec)
		{
			NPC target = FindTarget(spec.ZapRange);

			if (target != null)
			{
				Chain.Arc(Owner, Projectile.Center, target.Center, (int)(Projectile.damage * spec.ZapRatio), Element);
			}
		}

		private void Mine(BoltSpec spec)
		{
			if (mined >= spec.MineBudget)
			{
				Projectile.Kill();
				return;
			}

			mined += TileCarver.CarveCircle(Projectile.Center, spec.MineRadius, spec.Erase, spec.MineBudget - mined);
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			BoltSpec spec = Spec;

			if (bounces >= spec.Bounces)
			{
				return true;
			}

			bounces++;

			if (Projectile.velocity.X != oldVelocity.X)
			{
				Projectile.velocity.X = -oldVelocity.X * 0.8f;
			}

			if (Projectile.velocity.Y != oldVelocity.Y)
			{
				Projectile.velocity.Y = -oldVelocity.Y * 0.8f;
			}

			SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.4f }, Projectile.Center);
			return false;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.ArmorPenetration += Spec.ArmorPenetration;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			BoltSpec spec = Spec;

			if (spec.Debuff > 0)
			{
				target.AddBuff(spec.Debuff, spec.DebuffTime);
			}

			if (spec.Slow < 1f && !target.boss)
			{
				target.velocity *= spec.Slow;
			}

			if (spec.LifeSteal > 0f)
			{
				Form.StealLife(damageDone * spec.LifeSteal);
			}

			if (spec.Chain > 0)
			{
				Chain.Strike(Owner, target.Center, target.whoAmI, spec.Chain, spec.ChainRange, (int)(Projectile.damage * spec.ChainRatio), Element);
			}
		}

		public override void OnKill(int timeLeft)
		{
			BoltSpec spec = Spec;
			SoundEngine.PlaySound(spec.DeathSound ?? (SoundID.Item10 with { Volume = 0.5f }), Projectile.Center);
			DustBurst((int)(8 + spec.Radius), 3f + spec.Radius * 0.15f, 1.3f);

			if (spec.Look == BoltLook.Rock)
			{
				for (int i = 0; i < 6; i++)
				{
					Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Stone);
				}
			}

			if (spec.MineRadius > 0f && spec.MineOnImpact)
			{
				TileCarver.CarveCircle(Projectile.Center, spec.MineRadius, spec.Erase, spec.MineBudget);
			}

			if (spec.BlastRadius > 0f && Projectile.owner == Main.myPlayer)
			{
				int damage = (int)(Projectile.damage * spec.BlastRatio);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), damage, Projectile.knockBack, Projectile.owner, (float)Element, spec.BlastRadius, spec.BlastLightning ? 1f : 0f);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			BoltSpec spec = Spec;
			ElementPalette palette = Palette;
			Color tint = Tint;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float radius = spec.Radius;

			if (spec.Art != null)
			{
				DrawArt(spec, center, tint, lightColor);
				return false;
			}

			switch (spec.Look)
			{
				case BoltLook.Rock:
					DrawTrail(palette.Cool, radius * 1.6f, 0.25f);
					Stone.DrawRock(center, radius, Projectile.rotation, lightColor);
					break;

				case BoltLook.Blade:
					DrawTrail(palette.Cool, radius * 3f, 0.3f);
					Wind.DrawArc(center, radius * 6f, Projectile.rotation, Glow(tint), 1.5f);
					Wind.DrawArc(center, radius * 4.8f, Projectile.rotation, Glow(palette.Core), 1.1f);
					break;

				case BoltLook.Needle:
				case BoltLook.Lance:
				case BoltLook.Drop:
					DrawStreak(spec, center, tint, palette.Core);
					break;

				case BoltLook.Spark:
					DrawSpark(center, radius, tint, palette.Core);
					break;

				case BoltLook.Hole:
					ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * 0.6f, radius * 5f);
					BlackHoleRenderer.DrawBehind(center, radius, Age, palette.Hot, palette.Cool);
					BlackHoleRenderer.DrawCore(center, radius, Age, palette.Hot, palette.Core);
					BlackHoleRenderer.DrawFront(center, radius, Age, palette.Hot, palette.Cool);
					break;

				default:
					DrawTrail(tint, radius * 3f, 0.4f);
					ProceduralFx.DrawOrb(center, radius, tint, palette.Cool, palette.Core, Age);
					break;
			}

			return false;
		}

		// Sprite spells: a soft glow of the element behind the art and fading copies of it
		// along the path.
		private void DrawArt(BoltSpec spec, Vector2 center, Color tint, Color lightColor)
		{
			SpriteArt art = spec.Art;
			int frame = art.FrameFor(Projectile.identity, Age);
			// Prism bolts carry their own hue, which tints the art.
			bool prism = Projectile.ai[1] > 0f;
			Color artColor = prism ? tint : art.Tint;
			Color color = prism ? (art.Glow ? Glow(tint) : tint) : art.ColorFor(lightColor, 1f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(tint) * 0.45f, spec.Radius * 5f);

			for (int i = Projectile.oldPos.Length - 1; i > 0 && art.Trail > 0f; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					continue;
				}

				float fade = (1f - i / (float)Projectile.oldPos.Length) * art.Trail;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				art.Draw(position, frame, Projectile.oldRot[i], Glow(artColor) * fade, 1f);
			}

			art.Draw(center, frame, Projectile.rotation, color, 1f);
		}

		private void DrawTrail(Color color, float size, float strength)
		{
			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					continue;
				}

				float fade = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				ProceduralTextures.Draw(ProceduralTextures.Glow, position, Glow(color) * (strength * fade), size * fade);
			}
		}

		// Needles, lances and raindrops: a glow drawn out along the flight.
		private void DrawStreak(BoltSpec spec, Vector2 center, Color tint, Color core)
		{
			float stretch = spec.Look switch
			{
				BoltLook.Lance => 9f,
				BoltLook.Drop => 3.5f,
				_ => 5f,
			};

			float length = spec.Radius * stretch * 2f;
			float rotation = Projectile.velocity.ToRotation();
			Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitX) * length * 0.3f;

			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center + back, Glow(tint) * 0.8f, length * 1.4f, spec.Radius * 2.6f, rotation);
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(core), length, spec.Radius * 1.1f, rotation);
		}

		// A crackling spark: a jagged line back along the path, redrawn every few ticks.
		private void DrawSpark(Vector2 center, float radius, Color tint, Color core)
		{
			UnifiedRandom random = new UnifiedRandom(Projectile.identity * 31 + Age / 3);
			Vector2 previous = center;

			for (int i = 1; i < Projectile.oldPos.Length; i++)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					break;
				}

				Vector2 next = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition + new Vector2(random.NextFloat(-6f, 6f), random.NextFloat(-6f, 6f));
				float fade = 1f - i / (float)Projectile.oldPos.Length;
				Chain.DrawSegment(previous, next, 5f * fade + 2f, tint * fade, core * fade);
				previous = next;
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(tint), radius * 4f);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(core), radius * 1.8f);
		}
	}
}
