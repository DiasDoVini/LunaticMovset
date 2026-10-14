using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// The unseen engine behind the lightning, light and shadow ultimates: it follows the
	// mage and keeps striking everything around for as long as it lasts. ai[0] is the
	// element and ai[1] the duration.
	public class ElementRite : ElementProjectile
	{
		private const float Reach = 1100f;
		private const int KirinAt = 100;
		private const int FreezeAt = 30;

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		private int Age => (int)Projectile.localAI[0];

		private int Duration => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 360;

		private float Fade => MathHelper.Min(MathHelper.Clamp(Age / 20f, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 360;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Duration;
				SoundEngine.PlaySound(SoundID.Roar with { Pitch = Element == Element.Light ? 0.6f : -0.6f }, Projectile.Center);
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.Center = Owner.Center;

			switch (Element)
			{
				case Element.Lightning:
					Storm();
					break;

				case Element.Light:
					Judgement();
					break;

				case Element.Dark:
					Eclipse();
					break;

				case Element.Blood:
					BloodMoon();
					break;

				case Element.Ice:
					AbsoluteZero();
					break;
			}
		}

		// Wrath of the storm: bolts rain on every enemy near, with chains from the mage.
		private void Storm()
		{
			SpellDistortionSystem.SetBrightness(-0.15f * Fade);

			if (Age % 6 == 0 && Projectile.owner == Main.myPlayer)
			{
				NPC target = RandomTarget();
				Vector2 spot = target?.Center ?? Projectile.Center + new Vector2(Main.rand.NextFloat(-Reach, Reach) * 0.7f, Main.rand.NextFloat(-200f, 300f));
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), spot, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 5f, Projectile.owner, (float)Element.Lightning, 110f, 1f);
			}

			if (Age % 45 == 0 && Projectile.owner == Main.myPlayer)
			{
				Chain.Strike(Owner, Projectile.Center, -1, 10, 450f, Projectile.damage, Element.Lightning);
				SpellDistortionSystem.SetBrightness(0.35f);
			}

			// Kirin (Sasuke, Naruto): at the storm's end a dragon of lightning dives from the sky.
			if (Projectile.timeLeft == KirinAt && Projectile.owner == Main.myPlayer)
			{
				Vector2 mark = RandomTarget()?.Center ?? Main.MouseWorld;
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), mark - new Vector2(0f, 800f), new Vector2(0f, 22f), ModContent.ProjectileType<ElementSerpent>(), Projectile.damage * 3, 8f, Projectile.owner, (float)Element.Lightning, 150f, 30 * 100 + 26);
				SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.3f, Volume = 1.3f }, Projectile.Center);
				CombatText.NewText(Owner.getRect(), Palette.Hot, "KIRIN!", dramatic: true);
				SpellDistortionSystem.SetBrightness(0.6f);
			}
		}

		// Judgement: pillars of light fall on the enemies while the mage is mended.
		private void Judgement()
		{
			SpellDistortionSystem.SetBrightness(0.12f * Fade);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			if (Age % 5 == 0)
			{
				NPC target = RandomTarget();
				Vector2 above = target?.Center ?? Projectile.Center + new Vector2(Main.rand.NextFloat(-Reach, Reach) * 0.7f, -100f);
				Vector2 ground = FindGround(above - new Vector2(0f, 20f), 30);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<SpellPillar>(), Projectile.damage, 4f, Projectile.owner, Spellbook.HolyPillar.Id);
			}

			if (Age % 30 == 0)
			{
				Owner.Heal(Math.Max(1, Owner.statLifeMax2 / 50));
			}

			if (Projectile.timeLeft == 1)
			{
				Owner.Heal(Owner.statLifeMax2 / 2);
			}
		}

		// Eclipse: the world darkens, shadow claws rise under every enemy and all of them
		// are weakened and burned.
		private void Eclipse()
		{
			SpellDistortionSystem.SetBrightness(-0.4f * Fade);

			if (Age % 30 == 0)
			{
				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.friendly && npc.lifeMax > 5 && Vector2.Distance(npc.Center, Projectile.Center) < Reach)
					{
						npc.AddBuff(ModContent.BuffType<global::LunaticMovset.Content.Buffs.LunarWeakness>(), 300);
						npc.AddBuff(BuffID.ShadowFlame, 300);
						npc.AddBuff(BuffID.Confused, 120);
					}
				}
			}

			if (Age % 6 == 0 && Projectile.owner == Main.myPlayer)
			{
				NPC target = RandomTarget();

				if (target != null)
				{
					Vector2 ground = FindGround(target.Center - new Vector2(0f, 20f), 30);
					Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<SpellPillar>(), Projectile.damage, 4f, Projectile.owner, Spellbook.UmbralHand.Id);
				}
			}
		}

		// Blood moon: blood rains over the whole screen, spikes of blood tear up under the
		// enemies and every one of them bleeds.
		private void BloodMoon()
		{
			SpellDistortionSystem.SetBrightness(-0.2f * Fade);

			if (Age % 30 == 0)
			{
				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.friendly && npc.lifeMax > 5 && Vector2.Distance(npc.Center, Projectile.Center) < Reach)
					{
						npc.AddBuff(ModContent.BuffType<Buffs.Hemorrhage>(), 300);
					}
				}
			}

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			if (Age % 2 == 0)
			{
				Vector2 sky = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-Reach, Reach), Main.screenPosition.Y - 20f);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), sky, new Vector2(Main.rand.NextFloat(-1f, 1f), 14f), ModContent.ProjectileType<SpellBolt>(), Projectile.damage / 3, 1f, Projectile.owner, Spellbook.BloodDrop.Id);
			}

			if (Age % 5 == 0)
			{
				NPC target = RandomTarget();

				if (target != null)
				{
					Vector2 ground = FindGround(target.Center - new Vector2(Main.rand.NextFloat(-40f, 40f), 20f), 30);
					Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<SpellPillar>(), Projectile.damage, 4f, Projectile.owner, Spellbook.BloodSpike.Id);
				}
			}
		}

		// Absolute zero: the cold takes hold, everything around is frozen solid, ice spikes
		// burst up beneath it, and at the end every frozen enemy shatters.
		private void AbsoluteZero()
		{
			SpellDistortionSystem.SetBrightness(0.18f * Fade);

			if (Age == FreezeAt)
			{
				SoundEngine.PlaySound(SoundID.Item30 with { Pitch = -0.4f, Volume = 1.3f }, Projectile.Center);
				SpellDistortionSystem.AddPulse(Projectile.Center, Reach, 40f, 40, Palette.Core, 0.4f);
			}

			if (Age >= FreezeAt && Age % 20 == 0)
			{
				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.friendly && npc.lifeMax > 5 && Vector2.Distance(npc.Center, Projectile.Center) < Reach)
					{
						npc.AddBuff(ModContent.BuffType<Buffs.DeepFreeze>(), 60);
						npc.AddBuff(BuffID.Frostburn2, 300);
					}
				}
			}

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			if (Age % 3 == 0)
			{
				Vector2 sky = new Vector2(Projectile.Center.X + Main.rand.NextFloat(-Reach, Reach), Main.screenPosition.Y - 20f);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), sky, new Vector2(Main.rand.NextFloat(-2f, 2f), 8f), ModContent.ProjectileType<SpellBolt>(), Projectile.damage / 4, 1f, Projectile.owner, Spellbook.Snowflake.Id);
			}

			if (Age >= FreezeAt && Age % 6 == 0)
			{
				NPC target = RandomTarget();

				if (target != null)
				{
					Vector2 ground = FindGround(target.Center - new Vector2(0f, 20f), 30);
					Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<SpellPillar>(), Projectile.damage, 4f, Projectile.owner, Spellbook.IceSpikePillar.Id);
				}
			}

			// The shatter, on every enemy still in reach.
			if (Projectile.timeLeft == 2)
			{
				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (npc.CanBeChasedBy() && Vector2.Distance(npc.Center, Projectile.Center) < Reach)
					{
						Projectile.NewProjectile(Projectile.GetSource_FromThis(), npc.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage * 3, 8f, Projectile.owner, (float)Element.Ice, 140f);
					}
				}
			}
		}

		private NPC RandomTarget()
		{
			NPC chosen = null;
			int seen = 0;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy() || Vector2.Distance(npc.Center, Projectile.Center) > Reach)
				{
					continue;
				}

				seen++;

				if (Main.rand.NextBool(seen))
				{
					chosen = npc;
				}
			}

			return chosen;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float fade = Fade;

			// A great seal turning around the mage for as long as the rite lasts.
			MagicCircle.Draw(center, 150f, palette.Hot, Age * 0.02f, fade * 0.8f, 8);
			MagicCircle.Draw(center, 95f, palette.Core, -Age * 0.03f, fade * 0.6f, 5);
			return false;
		}
	}
}
