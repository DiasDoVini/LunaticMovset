using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	public enum MinionMode
	{
		// Circles the mage and fires at enemies.
		Orbit,

		// Waits by the mage and rams into enemies.
		Dasher,

		// Stays where it was placed for a while and fires.
		Sentry,
	}

	public enum MinionLook
	{
		Wisp,
		Golem,
		Eye,
		Fairy,
		Flame,
		Coil,
		Totem,
	}

	// A summoned spirit or placed sentry: see SpellMinion.
	public sealed class MinionSpec : SpellSpec
	{
		public MinionMode Mode = MinionMode.Orbit;
		public MinionLook Look = MinionLook.Wisp;
		public float Size = 18f;
		public float Range = 650f;

		// Shooting: a bolt, or an instant arc when Zap is set.
		public BoltSpec Shot;
		public bool Zap;
		public float ShotSpeed = 14f;
		public int FireInterval = 40;
		public int ShotCount = 1;
		public float Spread;

		// Ramming.
		public float DashSpeed = 18f;
		public int DashInterval = 36;

		// Extras.
		public float Pull;
		public float PullRange = 300f;
		public float HealShare;
		public int HealInterval = 120;
		public float LifeSteal;
		public int Debuff;
		public int DebuffTime = 180;

		// Drawn with this sprite instead of the look, when set.
		public SpriteArt Art;

		// Each summon glows its own colour of the rainbow, shifting over time.
		public bool RainbowArt;
	}

	// One class for every summon. ai[0] is the spec id, ai[1] how long it lasts (0 keeps it
	// until dismissed or the form ends) and ai[2] its place among its siblings.
	public class SpellMinion : ElementProjectile
	{
		public const int MaxSentries = 2;

		private const float OrbitRadius = 72f;
		private const float OrbitLift = 36f;
		private const float IdleSpacing = 40f;

		private MinionSpec Spec => SpecRegistry<MinionSpec>.Get(Projectile.ai[0]);

		protected override Element Element => Spec.Element;

		private int Age => (int)Projectile.localAI[0];

		private int Index => (int)Projectile.ai[2];

		private NPC target;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 8;
			ProjectileID.Sets.TrailingMode[Type] = 0;
			ProjectileID.Sets.MinionTargettingFeature[Type] = true;
		}

		public override void SetDefaults()
		{
			Projectile.width = 28;
			Projectile.height = 28;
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

		// Casts the given spec's spirits, or sends them away if they are already out.
		public static void Toggle(ElementalFormPlayer form, MinionSpec spec, int count, int damage)
		{
			Player player = form.Player;
			bool dismissed = false;

			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (IsSummonOf(projectile, player, spec) && projectile.ai[1] <= 0f)
				{
					projectile.Kill();
					dismissed = true;
				}
			}

			if (dismissed)
			{
				form.Sound(SoundID.Item8);
				CombatText.NewText(player.getRect(), form.Kit.Palette.Cool, Language.GetTextValue("Mods.LunaticMovset.Mages.Dismissed"));
				return;
			}

			form.PoseSummon(30);
			form.Sound(SoundID.Item44);

			for (int i = 0; i < count; i++)
			{
				Vector2 at = player.Center + Main.rand.NextVector2Circular(40f, 40f);
				form.Spawn<SpellMinion>(at, Vector2.Zero, damage, 3f, spec.Id, 0f, i);
			}

			form.Burst(30, 6f);
		}

		// Places a sentry at a point; the oldest goes when there are too many.
		public static void PlaceSentry(ElementalFormPlayer form, MinionSpec spec, Vector2 position, int damage, int baseDuration)
		{
			Player player = form.Player;
			Projectile oldest = null;
			int count = 0;

			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (IsSummonOf(projectile, player, spec))
				{
					count++;

					if (oldest == null || projectile.timeLeft < oldest.timeLeft)
					{
						oldest = projectile;
					}
				}
			}

			if (count >= MaxSentries)
			{
				oldest?.Kill();
			}

			form.PoseSummon(24);
			form.Sound(SoundID.Item78);
			form.Spawn<SpellMinion>(position, Vector2.Zero, damage, 3f, spec.Id, form.Duration(baseDuration), count);
		}

		private static bool IsSummonOf(Projectile projectile, Player player, MinionSpec spec)
		{
			return projectile.owner == player.whoAmI && projectile.type == ModContent.ProjectileType<SpellMinion>() && (int)projectile.ai[0] == spec.Id;
		}

		public override void AI()
		{
			MinionSpec spec = Spec;

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Age == 0)
			{
				// Summons last until dismissed; sentries for the time they were given.
				Projectile.timeLeft = Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 2;
			}

			if (Projectile.ai[1] <= 0f)
			{
				Projectile.timeLeft = 2;
			}

			Projectile.localAI[0]++;
			target = FindTarget(spec.Range);

			switch (spec.Mode)
			{
				case MinionMode.Dasher:
					Dash(spec);
					break;

				case MinionMode.Sentry:
					Hover();
					Shoot(spec);
					break;

				default:
					Orbit();
					Shoot(spec);
					break;
			}

			if (spec.Pull > 0f)
			{
				Pull(spec);
			}

			if (spec.HealShare > 0f && Age % spec.HealInterval == 0 && Projectile.owner == Main.myPlayer && Vector2.Distance(Owner.Center, Projectile.Center) < 700f)
			{
				Owner.Heal(Math.Max(1, (int)(Owner.statLifeMax2 * spec.HealShare)));
			}

			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.6f);

			if (Main.rand.NextBool(5))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(spec.Size, spec.Size), ElementDust, -Projectile.velocity * 0.1f, 0, Color.White, 1f);
				dust.noGravity = true;
			}
		}

		private int SiblingCount()
		{
			int count = 0;

			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.owner == Projectile.owner && projectile.type == Projectile.type && projectile.ai[0] == Projectile.ai[0])
				{
					count++;
				}
			}

			return Math.Max(1, count);
		}

		private void Orbit()
		{
			float angle = Age * 0.035f + MathHelper.TwoPi * Index / SiblingCount();
			Vector2 wanted = Owner.Center + new Vector2(0f, -OrbitLift) + angle.ToRotationVector2() * OrbitRadius;
			MoveToward(wanted, 0.18f);
		}

		private void Hover()
		{
			// Sentries bob gently where they were placed.
			Projectile.velocity = new Vector2(0f, (float)Math.Sin(Age * 0.05f) * 0.3f);
		}

		private void MoveToward(Vector2 wanted, float stiffness)
		{
			Vector2 velocity = (wanted - Projectile.Center) * stiffness;

			if (velocity.Length() > 24f)
			{
				velocity = velocity.SafeNormalize(Vector2.Zero) * 24f;
			}

			Projectile.velocity = velocity;

			// Far behind (after a teleport, say), it simply catches up.
			if (Vector2.Distance(Projectile.Center, Owner.Center) > 1600f)
			{
				Projectile.Center = Owner.Center;
			}
		}

		private void Dash(MinionSpec spec)
		{
			if (target == null)
			{
				float side = Index % 2 == 0 ? -1f : 1f;
				Vector2 idle = Owner.Center + new Vector2(side * (40f + IdleSpacing * (Index / 2)), -40f - (float)Math.Sin(Age * 0.05f + Index) * 8f);
				MoveToward(idle, 0.12f);
				Projectile.rotation = Projectile.velocity.X * 0.05f;
				return;
			}

			// A lunge every so often, drifting between lunges.
			int phase = (Age + Index * 9) % spec.DashInterval;

			if (phase == 0)
			{
				Projectile.velocity = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * spec.DashSpeed;
				SoundEngine.PlaySound(SoundID.Item1 with { Volume = 0.4f, Pitch = 0.4f }, Projectile.Center);
			}
			else if (phase > spec.DashInterval * 0.6f)
			{
				Vector2 wanted = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 6f;
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, 0.1f);
			}
			else
			{
				Projectile.velocity *= 0.96f;
			}

			Projectile.rotation = Projectile.velocity.ToRotation();
		}

		private void Shoot(MinionSpec spec)
		{
			if (target == null || Projectile.owner != Main.myPlayer || (Age + Index * 11) % spec.FireInterval != 0)
			{
				return;
			}

			if (spec.Zap)
			{
				Chain.Arc(Owner, Projectile.Center, target.Center, Projectile.damage, Element);
				return;
			}

			if (spec.Shot == null)
			{
				return;
			}

			Vector2 aim = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);

			for (int i = 0; i < spec.ShotCount; i++)
			{
				float offset = spec.ShotCount == 1 ? 0f : MathHelper.Lerp(-spec.Spread / 2f, spec.Spread / 2f, i / (float)(spec.ShotCount - 1));
				Vector2 velocity = aim.RotatedBy(offset) * spec.ShotSpeed;

				// Arcing shots are thrown a little high.
				if (spec.Shot.Gravity > 0f)
				{
					velocity.Y -= 3f;
				}

				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, velocity, ModContent.ProjectileType<SpellBolt>(), Projectile.damage, 2f, Projectile.owner, spec.Shot.Id);
			}

			SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.35f, MaxInstances = 6 }, Projectile.Center);
		}

		private void Pull(MinionSpec spec)
		{
			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - npc.Center;
				float distance = toCenter.Length();

				if (distance < spec.PullRange && distance > 16f)
				{
					npc.velocity += toCenter / distance * spec.Pull * (1f - distance / spec.PullRange) * npc.knockBackResist;
				}
			}

			SpellDistortionSystem.Add(Projectile.Center, spec.PullRange * 0.5f, 0.8f, DistortionKind.Swirl, 0f, Palette.Cool, 0f);
		}

		// Only rammers hurt on contact.
		public override bool? CanDamage()
		{
			return Spec.Mode == MinionMode.Dasher ? null : false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			MinionSpec spec = Spec;

			if (spec.Debuff > 0)
			{
				target.AddBuff(spec.Debuff, spec.DebuffTime);
			}

			if (spec.LifeSteal > 0f)
			{
				Form.StealLife(damageDone * spec.LifeSteal);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			MinionSpec spec = Spec;
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float size = spec.Size;
			float time = Age;
			float appear = MathHelper.Clamp(Age / 15f, 0f, 1f);

			if (spec.Mode == MinionMode.Sentry && Projectile.timeLeft < 30)
			{
				appear *= Projectile.timeLeft / 30f;
			}

			Vector2 look = target != null ? (target.Center - Projectile.Center).SafeNormalize(Vector2.Zero) : new Vector2(Owner.direction, 0f);

			if (spec.Art != null)
			{
				DrawArt(spec, center, look, palette, lightColor, appear);
				return false;
			}

			switch (spec.Look)
			{
				case MinionLook.Golem:
					DrawGolem(center, size, time, look, palette, lightColor, appear);
					break;

				case MinionLook.Eye:
					DrawEye(center, size, time, look, palette, appear);
					break;

				case MinionLook.Fairy:
					DrawFairy(center, size, time, palette, appear);
					break;

				case MinionLook.Flame:
					DrawFlame(center, size, time, palette, appear);
					break;

				case MinionLook.Coil:
					DrawCoil(center, size, time, palette, appear);
					break;

				case MinionLook.Totem:
					DrawTotem(center, size, time, look, palette, appear);
					break;

				default:
					DrawTrail(palette.Hot, size * 2f, 0.35f * appear);
					ProceduralFx.DrawOrb(center, size * appear, palette.Hot, palette.Cool, palette.Core, time, flares: true, opacity: appear);
					break;
			}

			return false;
		}

		// Sprite summons turn to face along a lunge, or else toward their target.
		private void DrawArt(MinionSpec spec, Vector2 center, Vector2 look, ElementPalette palette, Color lightColor, float appear)
		{
			SpriteArt art = spec.Art;
			int frame = art.FrameFor(Projectile.identity, Age);
			float rotation = art.Facing == ArtFacing.None ? art.RotationOffset : 0f;
			SpriteEffects effects = SpriteEffects.None;
			bool lunging = (art.Facing is ArtFacing.Velocity or ArtFacing.VelocityUp) && Projectile.velocity.LengthSquared() > 4f;

			if (art.Facing == ArtFacing.Spin)
			{
				rotation = Age * art.Spin;
			}
			else if (lunging)
			{
				rotation = art.RotationFor(Projectile.velocity, Projectile.rotation);

				if (art.Facing == ArtFacing.Velocity && Projectile.velocity.X < 0f)
				{
					effects = SpriteEffects.FlipVertically;
				}
			}
			else if (art.RotationOffset == 0f && (look.X > 0f) == art.FacesLeft)
			{
				effects = SpriteEffects.FlipHorizontally;
			}

			Color hue = spec.RainbowArt ? Main.hslToRgb((Index * 0.17f + Age * 0.004f) % 1f, 1f, 0.7f) : palette.Hot;
			Color color = spec.RainbowArt ? Glow(hue) * appear : art.ColorFor(lightColor, appear);
			DrawTrail(hue, spec.Size * 2.4f, 0.3f * appear);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(hue) * (0.45f * appear), spec.Size * 4f);
			art.Draw(center, frame, rotation, color, appear, effects);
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

		// Stones circling a glowing heart, with two eyes watching the target.
		private void DrawGolem(Vector2 center, float size, float time, Vector2 look, ElementPalette palette, Color light, float appear)
		{
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot) * (0.5f * appear), size * 3.5f);

			for (int i = 0; i < 4; i++)
			{
				float angle = time * 0.04f + MathHelper.TwoPi * i / 4f;
				Vector2 at = center + angle.ToRotationVector2() * new Vector2(size * 1.1f, size * 0.7f);
				Stone.DrawRock(at, size * 0.55f * appear, angle, light);
			}

			Stone.DrawRock(center, size * 0.8f * appear, time * 0.01f, light);

			for (int side = -1; side <= 1; side += 2)
			{
				Vector2 eye = center + look * 3f + new Vector2(side * size * 0.3f, -size * 0.15f);
				ProceduralTextures.Draw(ProceduralTextures.Glow, eye, Glow(palette.Core) * appear, size * 0.5f);
			}
		}

		// A floating eye: a dark ball rimmed in light, its iris following the target.
		private void DrawEye(Vector2 center, float size, float time, Vector2 look, ElementPalette palette, float appear)
		{
			float blink = (Age + Index * 37) % 240 < 8 ? 0.2f : 1f;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * (0.7f * appear), size * 3.2f);
			ProceduralTextures.Draw(ProceduralTextures.Disc, center, Color.Black * appear, size * 2f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(palette.Hot) * appear, size * 2.1f, time * 0.03f);

			Vector2 iris = center + look * size * 0.35f;
			ProceduralTextures.DrawTilted(ProceduralTextures.Glow, iris, Glow(palette.Hot) * appear, size * 1.1f, blink, 0f);
			ProceduralTextures.DrawTilted(ProceduralTextures.Disc, iris, Color.Black * appear, size * 0.45f, blink, 0f);
		}

		// A bright mote with two pairs of beating wings.
		private void DrawFairy(Vector2 center, float size, float time, ElementPalette palette, float appear)
		{
			DrawTrail(palette.Cool, size * 1.6f, 0.3f * appear);
			float flap = 0.4f + 0.6f * Math.Abs((float)Math.Sin(time * 0.35f));

			for (int side = -1; side <= 1; side += 2)
			{
				Vector2 wing = center + new Vector2(side * size * 0.7f, -size * 0.2f);
				ProceduralTextures.DrawTilted(ProceduralTextures.Glow, wing, Glow(palette.Cool) * (0.8f * appear), size * 1.8f, 0.45f * flap, side * 0.6f);
				ProceduralTextures.DrawTilted(ProceduralTextures.Glow, wing + new Vector2(0f, size * 0.5f), Glow(palette.Hot) * (0.5f * appear), size * 1.2f, 0.45f * flap, side * -0.4f);
			}

			ProceduralFx.DrawOrb(center, size * 0.55f * appear, palette.Hot, palette.Cool, palette.Core, time, opacity: appear);
		}

		// A bird of flame: a bright head trailing a long tail of fire.
		private void DrawFlame(Vector2 center, float size, float time, ElementPalette palette, float appear)
		{
			DrawTrail(palette.Cool, size * 2.6f, 0.5f * appear);
			float rotation = Projectile.velocity.LengthSquared() > 1f ? Projectile.velocity.ToRotation() : -MathHelper.PiOver2;
			Vector2 back = -rotation.ToRotationVector2();

			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center + back * size, Glow(palette.Hot) * appear, size * 4f, size * 1.6f, rotation);

			for (int side = -1; side <= 1; side += 2)
			{
				float wingAngle = rotation + side * (MathHelper.PiOver2 + 0.3f * (float)Math.Sin(time * 0.3f));
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center + wingAngle.ToRotationVector2() * size * 0.9f, Glow(palette.Hot) * (0.8f * appear), size * 2.2f, size * 0.7f, wingAngle);
			}

			ProceduralFx.DrawOrb(center, size * 0.6f * appear, palette.Hot, palette.Cool, palette.Core, time, opacity: appear);
		}

		// A tesla coil: stacked rings around a spine with a crackling crown.
		private void DrawCoil(Vector2 center, float size, float time, ElementPalette palette, float appear)
		{
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center + new Vector2(0f, size), Glow(palette.Cool) * appear, size * 4f, size * 0.8f, MathHelper.PiOver2);

			for (int i = 0; i < 3; i++)
			{
				Vector2 at = center + new Vector2(0f, size * (1.6f - i * 0.8f));
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, at, Glow(palette.Hot) * (0.8f * appear), size * (1.8f - i * 0.3f), 0.35f, 0f);
			}

			Vector2 crown = center - new Vector2(0f, size * 0.6f);
			ProceduralFx.DrawOrb(crown, size * 0.6f * appear, palette.Hot, palette.Cool, palette.Core, time, flares: true, opacity: appear);

			if ((Age / 3) % 3 == 0)
			{
				Vector2 spark = crown + Main.rand.NextVector2CircularEdge(size * 1.6f, size * 1.6f);
				Chain.DrawJagged(crown, spark, 2f, palette.Hot * appear, palette.Core * appear, Age);
			}
		}

		// A dark obelisk with one burning eye.
		private void DrawTotem(Vector2 center, float size, float time, Vector2 look, ElementPalette palette, float appear)
		{
			Vector2 basePoint = center + new Vector2(0f, size * 1.5f);
			Vector2 scale = new Vector2(ProceduralTextures.ScaleFor(size * 1.6f), ProceduralTextures.ScaleFor(size * 4f)) * appear;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot) * (0.45f * appear), size * 4f);
			Main.EntitySpriteDraw(ProceduralTextures.Spike, basePoint, null, Glow(palette.Hot) * (0.6f * appear), 0f, ProceduralTextures.SpikeBase, scale * 1.12f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0);
			Main.EntitySpriteDraw(ProceduralTextures.Spike, basePoint, null, Color.Lerp(palette.Cool, Color.Black, 0.65f) * appear, 0f, ProceduralTextures.SpikeBase, scale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0);

			float pulse = 0.8f + 0.2f * (float)Math.Sin(time * 0.15f);
			Vector2 eye = center + look * 2f;
			ProceduralTextures.Draw(ProceduralTextures.Glow, eye, Glow(palette.Hot) * appear, size * 1.3f * pulse);
			ProceduralTextures.Draw(ProceduralTextures.Glow, eye, Glow(palette.Core) * appear, size * 0.5f);
		}
	}
}
