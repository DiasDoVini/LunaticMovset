using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using CultistProjectiles = LunaticMovset.Content.Projectiles;

namespace LunaticMovset.Content.Elements
{
	// The nebula cultist: the pillar of the mind. The lunatic cultist's nebula world,
	// seeking blazes, spirit flames and the nebula arcanum; mind control that turns an
	// enemy on its allies, and blasts that confuse and weaken; brains that float beside them;
	// the nebula boosters; a step to the back of any enemy; and a storm of the mind.
	// Signatures after: Tatsumaki (psychic storm) and the lunatic cultist.
	public class NebulaKit : ElementKit
	{
		private const float StepRange = 700f;
		private const float StepFallback = 480f;
		private const float StepBehind = 70f;
		private const int StepDamage = 45;
		private const int StormDamage = 70;
		private const int StormDuration = 420;

		public override Element Element => Element.Nebula;

		public override float FlightSpeed => 7f;

		public override float FlightAcceleration => 0.18f;

		public override int MovementCooldown => 50;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Nebula blazes that seek their target.
			Repeat(12, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item117 with { Volume = 0.5f, MaxInstances = 4 });
				Cast.Bolt(form, Spellbook.NebulaBlaze, form.Hands, form.Aim.RotatedByRandom(0.3f) * 12f, form.Damage(28), 2f);
			}),

			// The lunatic cultist's nebula world: a gravity well at the cursor that keeps
			// growing while the button is held, then collapses.
			Channel(195, (form, slot) =>
			{
				form.PlanetSlot = slot;
				form.PoseSummon(24);
				form.Sound(SoundID.Item122);
				form.Spawn<CultistProjectiles.NebulaCollapse>(Main.MouseWorld, Vector2.Zero, form.Damage(176), 0f);
			}),

			// Mind control: the enemy nearest the cursor turns on its own allies.
			Tap(200, form =>
			{
				NPC target = Chain.Nearest(Main.MouseWorld, 350f);

				if (target == null)
				{
					form.NoTarget();
					return;
				}

				form.PoseCast(16);
				form.Sound(SoundID.Item117 with { Pitch = -0.5f });
				target.AddBuff(ModContent.BuffType<Mindbroken>(), form.Duration(300));
				target.AddBuff(ModContent.BuffType<global::LunaticMovset.Content.Buffs.LunarWeakness>(), 600);
				Chain.Arc(form.Player, form.Hands, target.Center, form.Damage(30), Element.Nebula);
			}),

			// Shift: spirit flames that hunt on their own.
			Repeat(30, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item8);
				Cast.Fan(form, Spellbook.SpiritFlame, 4, 1.2f, 7f, form.Damage(26), 1f);
			}),

			// Shift: psychic storm (Tatsumaki, One Punch Man): rocks tear free, circle the mage
			// and are hurled at the cursor one after another.
			Tap(160, form =>
			{
				int rocks = 8 + (int)(form.Power.PoolProgress * 6f);
				form.Spawn<PsychicStorm>(form.Player.Center, Vector2.Zero, form.Damage(45), 5f, rocks);
			}),

			// Shift: mind blast.
			Tap(220, form =>
			{
				form.PoseCast(16);
				Cast.Zone(form, Spellbook.MindBlast, Main.MouseWorld, form.Damage(16), 240);
			}),

			// Ctrl: nebula drill, which carves through terrain.
			Tap(30, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item117 with { Pitch = 0.3f });
				Cast.Bolt(form, Spellbook.NebulaDrill, form.Hands, form.Aim * 8f, form.Damage(30));
			}),

			// Ctrl: nebula brains.
			Summon(Spellbook.NebulaBrain, 24),

			// Ctrl: headcrab sentry.
			Sentry(Spellbook.Headcrab, 26, 300, 1800),

			// Alt: damage booster.
			Empower<NebulaDamage>(1200, 900),

			// Alt: life booster, with a burst of healing.
			Tap(1800, form =>
			{
				form.Buff<NebulaLife>(900);
				form.Heal(0.15f);
				form.PoseSummon(24);
				form.Sound(SoundID.Item4);
				form.Burst(40, 7f);
			}),

			// Alt: nebula ward.
			Ward(40),
		};

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.manaRegenBonus += 40;
			player.buffImmune[BuffID.Confused] = true;
			form.CritBonus += 8f;

			if (Main.rand.NextBool(9))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.PinkTorch, 0f, -1f);
				dust.noGravity = true;
			}
		}

		// Mind Step: the cultist reappears just behind the enemy nearest the cursor, or at
		// the cursor itself when no enemy is close, and the air breaks where they land.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			Player player = form.Player;
			Vector2 start = player.Center;
			NPC target = Chain.Nearest(Main.MouseWorld, 260f);
			Vector2 wanted;

			if (target != null && Vector2.Distance(target.Center, start) < StepRange)
			{
				float side = target.Center.X >= start.X ? 1f : -1f;
				wanted = target.Center + new Vector2(side * (target.width / 2f + StepBehind), 0f);
			}
			else
			{
				Vector2 toCursor = Main.MouseWorld - start;
				wanted = start + (toCursor.Length() > StepFallback ? toCursor.SafeNormalize(Vector2.Zero) * StepFallback : toCursor);
			}

			// Walk back toward the start until there is room to stand.
			for (float t = 1f; t > 0f; t -= 0.05f)
			{
				Vector2 center = Vector2.Lerp(start, wanted, t);

				if (!Collision.SolidCollision(center - player.Size / 2f, player.width, player.height))
				{
					player.Center = center;
					break;
				}
			}

			player.velocity = Vector2.Zero;
			player.fallStart = (int)(player.position.Y / 16f);
			form.Sound(SoundID.Item8);

			if (target != null)
			{
				player.ChangeDir(target.Center.X >= player.Center.X ? 1 : -1);
			}

			if (player.whoAmI == Main.myPlayer)
			{
				Cast.Blast(form, player.Center, form.Damage(StepDamage), 120f);
			}

			Common.SpellDistortionSystem.AddPulse(start, 160f, 16f, 18, Palette.Hot, 0.2f);
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<CelestialRite>(form.Player.Center, Vector2.Zero, form.Damage(StormDamage), 4f, (float)Element.Nebula, form.Duration(StormDuration));
		}
	}
}
