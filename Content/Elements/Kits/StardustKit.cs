using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using CultistProjectiles = LunaticMovset.Content.Projectiles;

namespace LunaticMovset.Content.Elements
{
	// The stardust cultist: the pillar of the stars, and of those who fight beside you.
	// The lunatic cultist's stardust world, star bolts, a constellation that shares every
	// blow among its stars, the guardian's blow; a stardust
	// dragon, cells and jellyfish at their side; a dash that leaves a constellation of
	// mines; and the colossal dragon to finish.
	// Signatures after: Jotaro (Star Platinum, ZA WARUDO) and the lunatic cultist.
	public class StardustKit : ElementKit
	{
		private const float ConstellationReach = 380f;
		private const int DashTicks = 14;
		private const float DashSpeed = 26f;
		private const float DashSteering = 0.12f;
		private const int MineInterval = 3;
		private const int MineDamage = 40;
		private const int DragonDamage = 70;
		private const int DragonDuration = 480;

		public override Element Element => Element.Stardust;

		public override float FlightSpeed => 7f;

		public override float FlightAcceleration => 0.18f;

		public override int MovementCooldown => 45;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Star bolts.
			Repeat(10, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item9 with { Volume = 0.5f, MaxInstances = 4 });
				Cast.Bolt(form, Spellbook.StarBolt, form.Hands, form.Aim.RotatedByRandom(0.08f) * 18f, form.Damage(24), 2f);
			}),

			// The lunatic cultist's stardust world: a field of stardust at the cursor that slows
			// every hostile projectile passing through.
			Tap(195, form =>
			{
				form.PoseSummon(24);
				form.Sound(SoundID.Item122);
				form.Spawn<CultistProjectiles.StardustField>(Main.MouseWorld, Vector2.Zero, form.Damage(30), 0f, form.Duration(CultistProjectiles.StardustField.LifeTicks));
			}),

			// Constellation: every enemy near the cursor becomes a star of one constellation, and
			// what hurts one of them hurts them all.
			Tap(150, form =>
			{
				int mark = ModContent.BuffType<Constellation>();
				NPC previous = null;

				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.CanBeChasedBy() || Vector2.Distance(npc.Center, Main.MouseWorld) > ConstellationReach)
					{
						continue;
					}

					npc.AddBuff(mark, form.Duration(600));

					// The stars are joined up as they are named.
					if (previous != null)
					{
						Chain.Arc(form.Player, previous.Center, npc.Center, form.Damage(30), Element.Stardust);
					}

					previous = npc;
				}

				if (previous == null)
				{
					form.NoTarget();
					return;
				}

				form.PoseCast(16);
				form.Sound(SoundID.Item9 with { Pitch = -0.3f, Volume = 1.2f });
			}),

			// Shift: thunder spear shots that pierce everything in a line.
			Repeat(16, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item12);
				Cast.Bolt(form, Spellbook.ThunderSpearShot, form.Hands, form.Aim * 14f, form.Damage(26), 2f);
			}),

			// Shift: Star Platinum (Jotaro, JoJo): a stand of stardust rains punches at the cursor
			// while the button is held. ORA ORA ORA!
			Channel(90, (form, slot) =>
			{
				form.Spawn<StandRush>(form.Player.Center, form.Aim, form.Damage(22), 2f, slot);
			}),

			// Shift: stardust dragon, called or dismissed.
			Tap(60, form =>
			{
				int segments = 6 + (int)(form.Power.PoolProgress * 8f);
				StarDragon.Toggle(form, segments, form.Damage(34));
			}),

			// Ctrl: star drill, which spins through terrain.
			Tap(25, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item9);
				Cast.Bolt(form, Spellbook.StarDrill, form.Hands, form.Aim * 10f, form.Damage(28));
			}),

			// Ctrl: stardust cells.
			Summon(Spellbook.StardustCell, 20),

			// Ctrl: jellyfish sentry.
			Sentry(Spellbook.Jellyfish, 26, 300, 1800),

			// Alt: stellar guardian.
			Empower<StellarGuardian>(1200, 900),

			// Alt: stardust renewal, with a burst of healing.
			Tap(1800, form =>
			{
				form.Buff<StardustRenewal>(900);
				form.Heal(0.15f);
				form.PoseSummon(24);
				form.Sound(SoundID.Item4);
				form.Burst(40, 7f);
			}),

			// Alt: stardust ward.
			Ward(40),
		};

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.lifeRegen += 4;
			player.statDefense += 8;
			player.nightVision = true;
			Lighting.AddLight(player.Center, 0.3f, 0.5f, 0.9f);

			if (Main.rand.NextBool(9))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.BlueTorch, 0f, -1f);
				dust.noGravity = true;
			}
		}

		// Constellation Dash: a steerable dash that sows star mines behind it.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = DashTicks;
			form.MoveDirection = direction;
			form.Counter = 0;
			form.Sound(SoundID.Item9);
			form.Burst(DustID.BlueTorch, 30, 6f);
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
				form.MoveDirection = Vector2.Lerp(form.MoveDirection, input, DashSteering).SafeNormalize(input);
			}

			Player player = form.Player;
			player.velocity = form.MoveDirection * DashSpeed;
			player.maxFallSpeed = DashSpeed;

			if (++form.Counter % MineInterval == 0 && player.whoAmI == Main.myPlayer)
			{
				Cast.Bolt(form, Spellbook.StarMine, player.Center, Vector2.Zero, form.Damage(MineDamage), 3f);
			}

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<CelestialRite>(form.Player.Center, Vector2.Zero, form.Damage(DragonDamage), 4f, (float)Element.Stardust, form.Duration(DragonDuration));
		}
	}
}
