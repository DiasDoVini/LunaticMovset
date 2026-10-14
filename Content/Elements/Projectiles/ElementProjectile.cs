using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Shared ground for the elemental spells, which are all drawn procedurally.
	public abstract class ElementProjectile : ModProjectile
	{
		// Every projectile needs a texture to load, even when it never draws it.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Particle_White_Shine_4_Point_Star";

		protected abstract Element Element { get; }

		public Element SpellElement => Element;

		protected ElementPalette Palette => ElementPalette.Of(Element);

		// Additive, and drained of colour when the null cultist is the one casting (see Ink).
		protected static Color Glow(Color color) => ProceduralTextures.Additive(Ink.Apply(color));

		protected Player Owner => Main.player[Projectile.owner];

		protected ElementalFormPlayer Form => Owner.GetModPlayer<ElementalFormPlayer>();

		// True while the owner is alive and still in this element's form.
		// The spell runs while its caster wears that form, or carries a tome of it: the null
		// cultist and a plain character casting from a book both borrow spells this way.
		protected bool OwnerInForm => Owner.active && !Owner.dead && Form.CastsAs(Element);

		protected int ElementDust => DustFor(Element);

		public static int DustFor(Element element)
		{
			return element switch
			{
				Element.Water => DustID.Water,
				Element.Fire => DustID.Torch,
				Element.Earth => DustID.Dirt,
				Element.Air => DustID.Cloud,
				Element.Lightning => DustID.Electric,
				Element.Void => DustID.Shadowflame,
				Element.Light => DustID.GoldFlame,
				Element.Dark => DustID.RedTorch,
				Element.Blood => DustID.Blood,
				Element.Ice => DustID.IceTorch,
				Element.Solar => DustID.SolarFlare,
				Element.Nebula => DustID.PinkTorch,
				Element.Stardust => DustID.BlueTorch,
				Element.Vortex => DustID.Vortex,
				_ => DustID.WhiteTorch,
			};
		}

		// The lingering effect each element leaves on what its blasts hit (0 for none).
		public static int DebuffFor(Element element)
		{
			return element switch
			{
				Element.Water => ModContent.BuffType<Buffs.Soaked>(),
				Element.Fire => ModContent.BuffType<Buffs.Scorched>(),
				Element.Earth => ModContent.BuffType<Buffs.Petrified>(),
				Element.Air => ModContent.BuffType<Buffs.Windswept>(),
				Element.Lightning => ModContent.BuffType<Buffs.Paralyzed>(),
				Element.Void => ModContent.BuffType<Buffs.Crushed>(),
				Element.Light => ModContent.BuffType<Buffs.RadiantMark>(),
				Element.Dark => ModContent.BuffType<Buffs.Terrified>(),
				Element.Blood => ModContent.BuffType<Buffs.Hemorrhage>(),
				Element.Ice => BuffID.Frostburn2,
				Element.Solar => ModContent.BuffType<Buffs.SolarDetonation>(),
				Element.Nebula => BuffID.Confused,
				Element.Stardust => ModContent.BuffType<Buffs.Constellation>(),
				Element.Vortex => ModContent.BuffType<Buffs.VortexShred>(),
				_ => 0,
			};
		}

		protected NPC FindTarget(float range)
		{
			NPC target = null;
			float bestDist = range;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy(Projectile))
				{
					continue;
				}

				float dist = Vector2.Distance(npc.Center, Projectile.Center);

				if (dist < bestDist)
				{
					bestDist = dist;
					target = npc;
				}
			}

			return target;
		}

		protected void Shake(float strength, int frames)
		{
			if (!Main.dedServ)
			{
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), strength, 10f, frames, 2000f));
			}
		}

		protected void DustBurst(int count, float speed, float scale = 1.5f)
		{
			for (int i = 0; i < count; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, ElementDust, Main.rand.NextVector2Circular(speed, speed), 0, Color.White, scale * Main.rand.NextFloat(0.8f, 1.2f));
				dust.noGravity = true;
			}
		}

		// The first empty point below a position, for spells that rise from the ground.
		public static Vector2 FindGround(Vector2 from, int maxTiles = 40)
		{
			Vector2 point = from;

			for (int i = 0; i < maxTiles * 2; i++)
			{
				Point below = (point + new Vector2(0f, 8f)).ToTileCoordinates();

				if (!WorldGen.InWorld(below.X, below.Y, 1) || WorldGen.SolidTile(below.X, below.Y))
				{
					break;
				}

				point.Y += 8f;
			}

			return point;
		}
	}

	// A burst of an element: ai[0] the element, ai[1] the radius, ai[2] set to 1 for a
	// lightning strike falling onto the spot.
	public class ElementBlast : ElementProjectile
	{
		private const int LifeTicks = 24;

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		private float Radius => Projectile.ai[1] > 0f ? Projectile.ai[1] : 80f;

		public const float NoDebuff = 2f;

		private bool Lightning => Projectile.ai[2] == 1f;

		private float Progress => 1f - Projectile.timeLeft / (float)LifeTicks;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = LifeTicks + 1;
		}

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				Detonate();
			}

			Color hot = Palette.Hot;
			Lighting.AddLight(Projectile.Center, hot.ToVector3() * (1f - Progress) * 1.4f);
		}

		private void Detonate()
		{
			var sound = Element switch
			{
				Element.Water => SoundID.Item96,
				Element.Earth => SoundID.Item62,
				Element.Air => SoundID.Item122,
				Element.Lightning => SoundID.Item94,
				Element.Void => SoundID.Item103,
				Element.Light => SoundID.Item29,
				Element.Dark => SoundID.Item104,
				Element.Blood => SoundID.NPCDeath19,
				Element.Ice => SoundID.Item27,
				Element.Solar => SoundID.Item74,
				Element.Nebula => SoundID.Item117,
				Element.Stardust => SoundID.Item9,
				Element.Vortex => SoundID.Item94,
				_ => SoundID.Item14,
			};

			Terraria.Audio.SoundEngine.PlaySound(Lightning ? SoundID.Item122 : sound, Projectile.Center);
			SpellDistortionSystem.AddPulse(Projectile.Center, Radius * 2.2f, Radius * 0.15f, 18, Palette.Hot, 0.2f);
			DustBurst((int)(Radius / 5f), Radius / 18f);

			if (Radius >= 150f)
			{
				Shake(Radius / 40f, 20);
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			int debuff = DebuffFor(Element);

			// Bursts set off by a debuff (ai[2] = 2) do not spread it again.
			if (debuff > 0 && Projectile.ai[2] != NoDebuff)
			{
				target.AddBuff(debuff, 240);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float front = Radius * (1f - (1f - Progress) * (1f - Progress));
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.Distance(closest, Projectile.Center) <= front + 12f;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			ElementPalette palette = Palette;

			if (Lightning)
			{
				// A bolt from well above the screen onto the spot, fading fast.
				float fade = 1f - Progress;
				Vector2 top = center - new Vector2(Main.rand.NextFloat(-30f, 30f), 900f);
				ProceduralFx.DrawBeam(top, (center - top).SafeNormalize(Vector2.UnitY), (center - top).Length(), 22f * fade, palette.Hot, palette.Core, Projectile.timeLeft, fade);
			}

			ProceduralFx.DrawBlast(center, Radius, Progress, palette.Hot, palette.Cool, palette.Core, rays: 6);

			// Some elements burst with real art over the shapes: its frames play out with the blast.
			SpriteArt burst = Spellbook.BurstArtFor(Element);

			if (burst != null)
			{
				int frame = System.Math.Min(burst.Frames - 1, (int)(Progress * burst.Frames));
				float scale = Radius * 2f / (burst.Texture.Width * burst.Scale);
				burst.Draw(center, frame, 0f, burst.ColorFor(Color.White, 1f - Progress * 0.5f), scale);
			}

			return false;
		}
	}

	// A damaging shroud around the owner while a movement technique runs: ai[0] the
	// element, ai[1] how many ticks it lasts.
	public class ElementAura : ElementProjectile
	{
		private const float Radius = 56f;

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 30;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
		}

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f && Projectile.ai[1] > 0f)
			{
				Projectile.timeLeft = (int)Projectile.ai[1];
			}

			Projectile.localAI[0]++;

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.Center = Owner.Center;
			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3());
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(Radius * 2f)));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float flicker = 0.85f + 0.15f * (float)System.Math.Sin(Projectile.localAI[0] * 0.5f);

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * 0.6f, Radius * 3f * flicker);
			ProceduralTextures.Draw(ProceduralTextures.Shell, center, Glow(palette.Hot) * 0.7f, Radius * 2f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(palette.Core) * 0.8f, Radius * 2.1f);

			return false;
		}
	}
}
