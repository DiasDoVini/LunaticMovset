using System;
using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The voidmancer: master of gravity. Orbs and rifts that drag in enemies and loose
	// items alike, telekinesis that seizes an enemy and flings it, a crush that slams
	// everything to the ground, and a pull on items from far away; a phase shift through
	// solid rock; and the Big Crunch.
	// Signatures after: Gojo (Hollow Purple) and Pain (Shinra Tensei, Bansho Ten'in).
	public class VoidKit : ElementKit
	{
		private const float TenseiReach = 480f;
		private const float TenseiPush = 22f;
		private const int TenseiDamage = 80;
		private const int PhaseTicks = 36;
		private const int PhaseOverrun = 90;
		private const float PhaseSpeed = 12f;
		private const int CrunchDamage = 40;
		private const int CrunchDuration = 300;

		public override Element Element => Element.Void;

		public override float FlightSpeed => 6.8f;

		public override float FlightAcceleration => 0.16f;

		public override int MovementCooldown => 70;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Void orbs.
			Repeat(12, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item8 with { Pitch = -0.4f });
				Cast.Bolt(form, Spellbook.VoidOrb, form.Hands, form.Aim * 12f, form.Damage(32), 1f);
			}),

			// Rift: a singularity held at the cursor while the button is down.
			Channel(90, (form, slot) =>
			{
				Cast.Zone(form, Spellbook.Rift, Main.MouseWorld, form.Damage(14), 300, slot);
			}),

			// Shinra Tensei (Pain, Naruto): everything around the mage is hurled away at once,
			// enemies and their shots alike.
			Tap(180, ShinraTensei),

			// Shift: telekinesis: seize the enemy nearest the cursor (and loose items), drag them
			// about while held, and fling them on release.
			Channel(90, (form, slot) =>
			{
				NPC target = Telekinesis.Pick(Main.MouseWorld);
				form.Sound(SoundID.Item103 with { Pitch = 0.2f });
				form.Spawn<Telekinesis>(Main.MouseWorld, Vector2.Zero, form.Damage(60), 8f, slot, target != null ? target.whoAmI + 1 : 0);
			}),

			// Shift: Hollow Purple (Gojo, Jujutsu Kaisen): a sphere that erases whatever it
			// passes through, stone and all.
			Tap(300, form =>
			{
				form.PoseCast(20);
				form.Sound(SoundID.Item103 with { Pitch = -0.6f, Volume = 1.4f });
				Common.SpellDistortionSystem.AddPulse(form.Hands, 300f, 30f, 24, form.Kit.Palette.Hot, 0.3f);
				Cast.Bolt(form, Spellbook.HollowPurple, form.Hands, form.Aim * 9f, form.Damage(150), 12f);
			}),

			// Shift: gravity crush, slamming everything around the cursor into the ground.
			Tap(200, form =>
			{
				form.PoseCast(16);
				Cast.Zone(form, Spellbook.GravityCrush, Main.MouseWorld, form.Damage(30), 90);
			}),

			// Ctrl: erasure, which unmakes the terrain in its path.
			Tap(45, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item103 with { Pitch = 0.3f });
				Cast.Bolt(form, Spellbook.Erasure, form.Hands, form.Aim * 6f, form.Damage(35), 0f);
			}),

			// Ctrl: void eyes.
			Summon(Spellbook.VoidEye, 26),

			// Ctrl: void anchor.
			Sentry(Spellbook.VoidAnchor, 28, 360, 1500),

			// Alt: entropy.
			Empower<Entropy>(1200, 900),

			// Alt: stasis: a moment out of time that mends the body.
			Tap(1800, form =>
			{
				form.Heal(0.2f);
				form.Player.SetImmuneTimeForAllTypes(90);
				form.PoseSummon(24);
				form.Sound(SoundID.Item119);
				form.Burst(40, 7f);
				Common.SpellDistortionSystem.AddPulse(form.Player.Center, 300f, -20f, 30, form.Kit.Palette.Hot, 0.2f);
			}),

			// Alt: void ward.
			Ward(40),
		};

		private static void ShinraTensei(ElementalFormPlayer form)
		{
			Player player = form.Player;
			form.PoseSummon(24);
			form.Sound(SoundID.Item14 with { Pitch = -0.8f, Volume = 1.4f });
			Common.SpellDistortionSystem.AddPulse(player.Center, TenseiReach * 2f, 60f, 30, form.Kit.Palette.Core, 0.4f);

			foreach (NPC npc in Main.ActiveNPCs)
			{
				float distance = Vector2.Distance(npc.Center, player.Center);

				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f || distance > TenseiReach)
				{
					continue;
				}

				npc.velocity = (npc.Center - player.Center).SafeNormalize(Vector2.UnitY) * (TenseiPush * (1f - distance / TenseiReach) + 8f);
				npc.netUpdate = true;
			}

			foreach (Projectile shot in Main.ActiveProjectiles)
			{
				if (shot.hostile && shot.width <= 90 && Vector2.Distance(shot.Center, player.Center) < TenseiReach)
				{
					shot.velocity = (shot.Center - player.Center).SafeNormalize(Vector2.UnitY) * Math.Max(12f, shot.velocity.Length());
					shot.hostile = false;
					shot.friendly = true;
				}
			}

			Cast.Blast(form, player.Center, form.Damage(TenseiDamage), TenseiReach * 0.8f);
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			form.ArmorPenetration += 10;
			player.buffImmune[BuffID.Darkness] = true;
			player.buffImmune[BuffID.Blackout] = true;
			player.buffImmune[BuffID.Obstructed] = true;

			if (Main.rand.NextBool(10))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Shadowflame, 0f, 0f, 0, default, 0.9f);
				dust.noGravity = true;
				dust.velocity *= 0.3f;
			}
		}

		// Phase Shift: the mage steps out of the world for a moment, drifting through
		// solid rock, untouchable, and only returns once there is room to stand.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = PhaseTicks;
			form.MoveDirection = direction;
			form.Counter = 0;
			form.Sound(SoundID.Item8 with { Pitch = -0.6f });
			form.Burst(DustID.Shadowflame, 30, 6f);
		}

		public override bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			if (form.MoveTimer <= 0)
			{
				return false;
			}

			Player player = form.Player;

			if (input != Vector2.Zero)
			{
				form.MoveDirection = input;
			}

			player.position += form.MoveDirection * PhaseSpeed;
			player.velocity = Vector2.Zero;
			player.fallStart = (int)(player.position.Y / 16f);
			player.buffImmune[BuffID.Suffocation] = true;
			form.BodyAlpha = 0.35f;

			form.MoveTimer--;

			// Never surface inside a wall: keep drifting until there is room.
			if (form.MoveTimer == 0 && Collision.SolidCollision(player.position, player.width, player.height) && form.Counter++ < PhaseOverrun)
			{
				form.MoveTimer = 1;
			}

			if (Main.rand.NextBool(2))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Shadowflame);
				dust.noGravity = true;
				dust.velocity = -form.MoveDirection * 2f;
			}

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			Cast.Zone(form, Spellbook.BigCrunch, Main.MouseWorld, form.Damage(CrunchDamage), CrunchDuration);
		}
	}
}
