using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// The umbramancer: fear itself. Shadow bolts, a reaper's sweep whose kills give up
	// healing souls, curses that send enemies fleeing, claws of shadow from the ground and
	// a swap of places with the enemy; a step through the dark to wherever the cursor
	// points; and an eclipse that swallows the light.
	// Signatures after: Sung Jinwoo (ARISE) and Itachi (Amaterasu).
	public class DarkKit : ElementKit
	{
		private const float StepRange = 640f;
		private const float SwapRange = 900f;
		private const int ArmyBase = 6;
		private const int ArmyExtra = 10;
		private const float ArmyReach = 1400f;
		private const int SoldierDamage = 40;
		private const int StepDamage = 50;
		private const float StepBlastRadius = 110f;
		private const int ClawCount = 5;
		private const float ClawSpacing = 70f;
		private const int EclipseDamage = 80;
		private const int EclipseDuration = 420;

		public override Element Element => Element.Dark;

		public override float FlightSpeed => 7f;

		public override float FlightAcceleration => 0.17f;

		public override int MovementCooldown => 55;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Shadow bolts that steal a little life.
			Repeat(11, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item8 with { Volume = 0.6f, Pitch = -0.3f });
				Cast.Bolt(form, Spellbook.ShadowBolt, form.Hands, form.Aim.RotatedByRandom(0.06f) * 14f, form.Damage(28), 2f);
			}),

			// Reaper's sweep: a scythe swung all around; what it kills gives up a healing soul.
			Tap(90, form =>
			{
				form.Spawn<ReaperSweep>(form.Player.Center, Vector2.Zero, form.Damage(75), 7f, form.Player.direction, form.Aim.ToRotation());
			}),

			// Curse.
			Tap(90, form =>
			{
				form.PoseCast(14);
				form.Sound(SoundID.Item104);
				Cast.Bolt(form, Spellbook.CurseOrb, form.Hands, form.Aim * 11f, form.Damage(70), 5f);
			}),

			// Shift: shadow daggers.
			Repeat(20, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item1 with { Pitch = 0.4f });
				Cast.Fan(form, Spellbook.Dagger, 3, 0.2f, 20f, form.Damage(24), 2f);
			}),

			// Shift: Amaterasu (Itachi, Naruto): black flames that cling to the enemy nearest
			// the cursor and burn until it is gone.
			Tap(240, form =>
			{
				NPC target = Chain.Nearest(Main.MouseWorld, 400f);

				if (target == null)
				{
					form.NoTarget();
					return;
				}

				form.PoseCast(16);
				form.Sound(SoundID.Item104 with { Pitch = -0.6f });
				target.AddBuff(ModContent.BuffType<Amaterasu>(), form.Duration(600));

				for (int i = 0; i < 40; i++)
				{
					Dust flame = Dust.NewDustDirect(target.position, target.width, target.height, DustID.Smoke, 0f, -3f, 0, Color.Black, 2.2f);
					flame.noGravity = true;
				}
			}),

			// Shift: shadow swap: trade places with the enemy nearest the cursor.
			Tap(150, ShadowSwap),

			// Ctrl: corrosion, which eats a hole in the terrain where it lands.
			Tap(25, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item104 with { Pitch = 0.4f });
				Cast.Bolt(form, Spellbook.Corrosion, form.Hands, form.Aim * 13f, form.Damage(36), 3f);
			}),

			// Ctrl: ARISE (Sung Jinwoo, Solo Leveling): the shadows of slain enemies rise as an
			// army. With no shadows left to raise, it dismisses the army instead.
			Tap(60, Arise),

			// Ctrl: dark totem.
			Sentry(Spellbook.DarkTotem, 30, 300, 1800),

			// Alt: bloodlust.
			Empower<Bloodlust>(1200, 900),

			// Alt: shroud.
			Empower<Shroud>(1500, 600),

			// Alt: shadow ward.
			Ward(40),
		};

		private static void Arise(ElementalFormPlayer form)
		{
			Player player = form.Player;
			int soldierType = ModContent.ProjectileType<ShadowSoldier>();
			int remnantType = ModContent.ProjectileType<ShadowRemnant>();
			int soldiers = player.ownedProjectileCounts[soldierType];
			int limit = ArmyBase + (int)(form.Power.PoolProgress * ArmyExtra);
			int raised = 0;

			foreach (Projectile remnant in Main.ActiveProjectiles)
			{
				if (soldiers + raised >= limit)
				{
					break;
				}

				if (remnant.owner != player.whoAmI || remnant.type != remnantType || Vector2.Distance(remnant.Center, player.Center) > ArmyReach)
				{
					continue;
				}

				form.Spawn<ShadowSoldier>(remnant.Center, Vector2.Zero, form.Damage(SoldierDamage), 4f, remnant.ai[0], 0f, soldiers + raised);
				remnant.Kill();
				raised++;

				for (int i = 0; i < 20; i++)
				{
					Dust dust = Dust.NewDustPerfect(remnant.Center, DustID.Shadowflame, new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-6f, -1f)), 0, Color.White, 1.6f);
					dust.noGravity = true;
				}
			}

			if (raised > 0)
			{
				form.PoseSummon(40);
				form.Sound(SoundID.Roar with { Pitch = -0.6f });
				CombatText.NewText(player.getRect(), form.Kit.Palette.Hot, Language.GetTextValue("Mods.LunaticMovset.Mages.Arise"), dramatic: true);
				return;
			}

			if (soldiers == 0)
			{
				form.NoTarget();
				return;
			}

			foreach (Projectile soldier in Main.ActiveProjectiles)
			{
				if (soldier.owner == player.whoAmI && soldier.type == soldierType)
				{
					soldier.Kill();
				}
			}

			form.Sound(SoundID.Item8);
			CombatText.NewText(player.getRect(), form.Kit.Palette.Cool, Language.GetTextValue("Mods.LunaticMovset.Mages.Dismissed"));
		}

		// The umbramancer and the enemy nearest the cursor trade places through the dark, and
		// the enemy is left terrified. A boss cannot be moved: the mage just appears behind it.
		private static void ShadowSwap(ElementalFormPlayer form)
		{
			Player player = form.Player;
			NPC target = Chain.Nearest(Main.MouseWorld, 300f);

			if (target == null || Vector2.Distance(target.Center, player.Center) > SwapRange)
			{
				form.NoTarget();
				return;
			}

			Vector2 mine = player.Center;
			Vector2 theirs = target.Center;

			if (target.boss || target.knockBackResist <= 0f)
			{
				float side = theirs.X >= mine.X ? 1f : -1f;
				theirs += new Vector2(side * (target.width / 2f + 60f), 0f);
			}
			else
			{
				target.Center = mine;
				target.velocity = Vector2.Zero;
				target.netUpdate = true;
			}

			if (!Collision.SolidCollision(theirs - player.Size / 2f, player.width, player.height))
			{
				player.Center = theirs;
			}

			player.velocity = Vector2.Zero;
			player.fallStart = (int)(player.position.Y / 16f);
			target.AddBuff(ModContent.BuffType<Terrified>(), 360);
			target.AddBuff(BuffID.ShadowFlame, 360);
			form.Sound(SoundID.Item103);
			Cast.Blast(form, mine, form.Damage(StepDamage), StepBlastRadius);
			Cast.Blast(form, player.Center, form.Damage(StepDamage), StepBlastRadius);
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.nightVision = true;
			player.buffImmune[BuffID.Darkness] = true;
			player.buffImmune[BuffID.Blackout] = true;

			// The night belongs to the umbramancer.
			if (!Main.dayTime)
			{
				form.DamageBonus += 0.12f;
			}

			if (player.HasBuff<Shroud>())
			{
				form.BodyAlpha = 0.4f;
			}

			if (Main.rand.NextBool(9))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Shadowflame, 0f, -1f, 100, default, 0.9f);
				dust.noGravity = true;
			}
		}

		// Shadow Step: the mage sinks into the dark and rises at the cursor, bursting out
		// of the shadows at both ends.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			Player player = form.Player;
			Vector2 start = player.Center;
			Vector2 toCursor = Main.MouseWorld - start;

			if (toCursor.Length() > StepRange)
			{
				toCursor = toCursor.SafeNormalize(Vector2.Zero) * StepRange;
			}

			// Walk back from the cursor until there is room to stand.
			Vector2 target = start;

			for (float t = 1f; t > 0f; t -= 0.05f)
			{
				Vector2 center = start + toCursor * t;
				Vector2 corner = center - player.Size / 2f;

				if (!Collision.SolidCollision(corner, player.width, player.height))
				{
					target = center;
					break;
				}
			}

			player.Center = target;
			player.velocity = Vector2.Zero;
			player.fallStart = (int)(player.position.Y / 16f);
			form.Sound(SoundID.Item103);

			if (player.whoAmI == Main.myPlayer)
			{
				Cast.Blast(form, start, form.Damage(StepDamage), StepBlastRadius);
				Cast.Blast(form, target, form.Damage(StepDamage), StepBlastRadius);
			}
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Buff<Bloodlust>(EclipseDuration);
			form.Spawn<ElementRite>(form.Player.Center, Vector2.Zero, form.Damage(EclipseDamage), 4f, (float)Element.Dark, form.Duration(EclipseDuration));
		}
	}
}
