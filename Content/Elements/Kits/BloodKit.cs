using System;
using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// The hemomancer: vampire knives, a tether that drains one enemy dry, spikes of blood
	// torn out of the ground, blood rain, and a hemoclysm that bursts every bleeding wound
	// at once; power that grows as their own life runs low, and a pact that trades life
	// for strength. A rush of blood to move, and a blood moon.
	// Signatures after: Choso (Supernova, Piercing Blood).
	public class BloodKit : ElementKit
	{
		private const int SpikeCount = 6;
		private const float SpikeSpread = 150f;
		private const int RushTicks = 16;
		private const float RushSpeed = 28f;
		private const float RushSteering = 0.15f;
		private const int RushDamage = 40;
		private const float PactLifeCost = 0.1f;
		private const float TransfusionReach = 400f;
		private const float LowLifeBonus = 0.35f;
		private const float ClysmReach = 900f;
		private const int ClysmDamage = 60;
		private const float ClysmRadius = 110f;
		private const float ClysmHealEach = 0.02f;
		private const float ClysmMaxHeal = 0.3f;
		private const int MoonDamage = 80;
		private const int MoonDuration = 420;

		public override Element Element => Element.Blood;

		public override float FlightSpeed => 7.2f;

		public override float FlightAcceleration => 0.18f;

		public override int MovementCooldown => 50;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Vampire knives.
			Repeat(12, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item39);
				Cast.Fan(form, Spellbook.VampireKnife, 3, 0.18f, 16f, form.Damage(22), 2f);
			}),

			// Vampiric tether: a cord of blood that drains the enemy nearest the cursor while held.
			Channel(60, (form, slot) =>
			{
				NPC target = Chain.Nearest(Main.MouseWorld, 450f);

				if (target == null)
				{
					form.NoTarget();
					return;
				}

				form.Sound(SoundID.Item3);
				form.Spawn<VampiricTether>(form.Hands, Vector2.Zero, form.Damage(26), 0f, slot, target.whoAmI + 1);
			}),

			// Sharp tears: spikes of blood tear out of the ground around the cursor.
			Tap(80, form =>
			{
				form.PoseCast(16);

				for (int i = 0; i < SpikeCount; i++)
				{
					float offset = MathHelper.Lerp(-SpikeSpread, SpikeSpread, i / (float)(SpikeCount - 1)) + Main.rand.NextFloat(-15f, 15f);
					Vector2 ground = ElementProjectile.FindGround(Main.MouseWorld + new Vector2(offset, -60f), 60);
					Cast.Pillar(form, Spellbook.BloodSpike, ground, form.Damage(70), Math.Abs(i - SpikeCount / 2) * 3);
				}
			}),

			// Shift: Supernova (Choso, Jujutsu Kaisen): orbs of blood circle the mage; cast again
			// to send them at the cursor, where they burst.
			Tap(40, form =>
			{
				form.PoseCast(12);

				if (BloodOrb.LaunchAll(form.Player))
				{
					form.Sound(SoundID.Item17);
					return;
				}

				form.Sound(SoundID.NPCDeath19 with { Pitch = 0.3f });

				for (int i = 0; i < BloodOrb.Count; i++)
				{
					form.Spawn<BloodOrb>(form.Player.Center, Vector2.Zero, form.Damage(40), 4f, i);
				}
			}),

			// Shift: Piercing Blood (Choso, Jujutsu Kaisen): blood compressed while held, then
			// loosed in a line faster than sight.
			Channel(90, (form, slot) =>
			{
				form.Sound(SoundID.NPCDeath19 with { Pitch = -0.4f });
				form.Spawn<SniperScope>(form.Hands, form.Aim, form.Damage(80), 6f, slot, (float)Element.Blood);
			}),

			// Shift: hemoclysm: every bleeding enemy bursts, and the mage drinks it in.
			Tap(180, Hemoclysm),

			// Ctrl: blood bore, which tunnels through terrain.
			Tap(18, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.NPCDeath19 with { Volume = 0.5f });
				Cast.Bolt(form, Spellbook.BloodBore, form.Hands, form.Aim * 10f, form.Damage(28));
			}),

			// Ctrl: bloodlets.
			Summon(Spellbook.Bloodlet, 22),

			// Ctrl: blood altar.
			Sentry(Spellbook.BloodAltar, 26, 300, 1800),

			// Alt: blood pact: a tenth of the current life buys a frenzy.
			Tap(1200, form =>
			{
				Player player = form.Player;
				int cost = Math.Max(1, (int)(player.statLife * PactLifeCost));
				player.statLife = Math.Max(1, player.statLife - cost);
				CombatText.NewText(player.getRect(), CombatText.DamagedFriendly, cost);
				form.Buff<BloodFrenzy>(600);
				form.PoseSummon(24);
				form.Sound(SoundID.NPCDeath19);
				form.Burst(40, 7f);
			}),

			// Alt: transfusion: heals the mage and opens the wounds of everything near.
			Tap(1800, form =>
			{
				form.Heal(MathHelper.Lerp(0.25f, 0.4f, form.Power.PoolProgress));

				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.friendly && npc.lifeMax > 5 && Vector2.Distance(npc.Center, form.Player.Center) < TransfusionReach)
					{
						npc.AddBuff(ModContent.BuffType<Hemorrhage>(), 600);
					}
				}

				form.PoseSummon(24);
				form.Sound(SoundID.Item4);
				form.Burst(40, 7f);
			}),

			// Alt: blood ward.
			Ward(40),
		};

		// Every enemy near that is bleeding bursts at once, harder the longer it had left to
		// bleed; the wounds close, and the mage is healed for each.
		private static void Hemoclysm(ElementalFormPlayer form)
		{
			Player player = form.Player;
			int bleed = ModContent.BuffType<Hemorrhage>();
			int burst = 0;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				int index = npc.FindBuffIndex(bleed);

				if (index < 0 || Vector2.Distance(npc.Center, player.Center) > ClysmReach)
				{
					continue;
				}

				int damage = form.Damage(ClysmDamage) + npc.buffTime[index] / 6;
				npc.DelBuff(index);
				form.Spawn<ElementBlast>(npc.Center, Vector2.Zero, damage, 6f, (float)Element.Blood, ClysmRadius, ElementBlast.NoDebuff);
				burst++;
			}

			if (burst == 0)
			{
				form.NoTarget();
				return;
			}

			form.PoseSummon(24);
			form.Sound(SoundID.NPCDeath19 with { Volume = 1.2f });
			form.Heal(Math.Min(ClysmMaxHeal, ClysmHealEach * burst));
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;

			// The closer to death, the stronger the blood.
			float missing = 1f - player.statLife / (float)Math.Max(1, player.statLifeMax2);
			form.DamageBonus += LowLifeBonus * missing;
			form.LifeSteal += 0.02f;
			player.buffImmune[BuffID.Bleeding] = true;

			if (Main.rand.NextBool(10))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Blood, 0f, 1f);
				dust.velocity *= 0.4f;
			}
		}

		// Sanguine Rush: a steerable surge of blood, untouchable, hurting all it passes.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = RushTicks;
			form.MoveDirection = direction;
			form.Sound(SoundID.NPCDeath19);
			form.Burst(DustID.Blood, 30, 6f);
			form.Spawn<ElementAura>(form.Player.Center, Vector2.Zero, form.Damage(RushDamage), 4f, (float)Element.Blood, RushTicks);
		}

		public override bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			if (form.MoveTimer <= 0)
			{
				return false;
			}

			form.MoveTimer--;

			if (input != Vector2.Zero)
			{
				form.MoveDirection = Vector2.Lerp(form.MoveDirection, input, RushSteering).SafeNormalize(input);
			}

			Player player = form.Player;
			player.velocity = form.MoveDirection * RushSpeed;
			player.maxFallSpeed = RushSpeed;

			Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Blood);
			dust.velocity = -form.MoveDirection * 3f;

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Buff<BloodFrenzy>(MoonDuration);
			form.Spawn<ElementRite>(form.Player.Center, Vector2.Zero, form.Damage(MoonDamage), 4f, (float)Element.Blood, form.Duration(MoonDuration));
		}
	}
}
