using System;
using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using CultistProjectiles = LunaticMovset.Content.Projectiles;

namespace LunaticMovset.Content.Elements
{
	// The solar cultist: the pillar of the sun. The lunatic cultist's solar world, a whip
	// of living fire, Daybreak spears, bouncing hellfire and rolling corites; drakomires at their side; the solar
	// armour's shields and dash; and the solar planet itself brought crashing down.
	// Signatures after: Escanor (Cruel Sun, strongest at noon) and the lunatic cultist.
	public class SolarKit : ElementKit
	{
		private const float EruptionReach = 520f;
		private const float NoonBonus = 0.4f;
		private const int DashTicks = 12;
		private const float DashSpeed = 32f;
		private const float DashSteering = 0.08f;
		private const int DashDamage = 70;
		private const int ImpactDamage = 90;

		public override Element Element => Element.Solar;

		public override float FlightSpeed => 7.5f;

		public override float FlightAcceleration => 0.2f;

		public override int MovementCooldown => 45;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Daybreak spears.
			Repeat(14, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item1 with { Pitch = -0.2f });
				Cast.Bolt(form, Spellbook.DaybreakSpear, form.Hands, form.Aim * 18f, form.Damage(34), 4f);
			}),

			// Solar eruption: a whip of living fire lashed at the cursor.
			Repeat(28, form =>
			{
				float reach = MathHelper.Clamp(Vector2.Distance(Main.MouseWorld, form.Hands), 160f, EruptionReach);
				form.Spawn<SolarEruption>(form.Hands, form.Aim, form.Damage(46), 6f, reach);
			}),

			// The lunatic cultist's solar world: a star that gathers at the cursor and erupts.
			Tap(195, form =>
			{
				form.PoseSummon(24);
				form.Sound(SoundID.Item122);
				form.Spawn<CultistProjectiles.SolarFlare>(Main.MouseWorld, Vector2.Zero, form.Damage(154), 0f, form.Power.ScaledChargeTime(CultistProjectiles.SolarFlare.ChargeTicks));
			}),

			// Shift: hellfire orbs that bounce around.
			Repeat(24, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item20);
				Cast.Fan(form, Spellbook.HelFire, 3, 0.3f, 12f, form.Damage(24), 2f);
			}),

			// Shift: Cruel Sun (Escanor, The Seven Deadly Sins): a small sun hurled at the
			// cursor, swelling as it flies until it bursts.
			Tap(150, form =>
			{
				form.PoseSummon(20);
				form.Sound(SoundID.Item88 with { Pitch = -0.3f });
				form.Spawn<CruelSun>(form.Hands, form.Aim * 14f, form.Damage(80), 8f);
			}),

			// Shift: corites.
			Tap(150, form =>
			{
				form.PoseCast(16);
				form.Sound(SoundID.Item45);
				Cast.Fan(form, Spellbook.Corite, 3, 0.8f, 8f, form.Damage(60), 6f);
			}),

			// Ctrl: solar drill, which melts through terrain.
			Tap(20, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item74 with { Volume = 0.5f });
				Cast.Bolt(form, Spellbook.SolarDrill, form.Hands, form.Aim * 10f, form.Damage(30));
			}),

			// Ctrl: drakomires.
			Summon(Spellbook.Drakomire, 42),

			// Ctrl: solar totem.
			Sentry(Spellbook.SolarTotem, 34, 300, 1800),

			// Alt: solar blaze.
			Empower<SolarBlaze>(1200, 900),

			// Alt: solar shields.
			Empower<SolarShield>(1500, 900),

			// Alt: solar ward.
			Ward(45),
		};

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.lavaImmune = true;
			player.fireWalk = true;
			player.buffImmune[BuffID.OnFire] = true;
			player.buffImmune[BuffID.OnFire3] = true;
			player.buffImmune[BuffID.Daybreak] = true;
			player.statDefense += 10;

			// Escanor's pride: the solar cultist grows with the sun, strongest at noon.
			if (Main.dayTime)
			{
				float noon = 1f - Math.Abs((float)(Main.time / Main.dayLength) - 0.5f) * 2f;
				form.DamageBonus += MathHelper.Lerp(0.05f, NoonBonus, noon);
			}
			Lighting.AddLight(player.Center, 0.8f, 0.5f, 0.15f);

			if (Main.rand.NextBool(8))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.SolarFlare, 0f, -1f);
				dust.noGravity = true;
			}
		}

		// Solar Dash: the solar armour's charge, bursting on arrival.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = DashTicks;
			form.MoveDirection = direction;
			form.Sound(SoundID.Item74);
			form.Burst(DustID.SolarFlare, 30, 7f);
			form.Spawn<ElementAura>(form.Player.Center, Vector2.Zero, form.Damage(DashDamage), 8f, (float)Element.Solar, DashTicks);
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

			Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.SolarFlare);
			dust.noGravity = true;
			dust.velocity = -form.MoveDirection * 3f;

			if (form.MoveTimer == 0 && player.whoAmI == Main.myPlayer)
			{
				player.velocity = form.MoveDirection * 6f;
				Cast.Blast(form, player.Center, form.Damage(DashDamage), 140f);
			}

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<CelestialRite>(Main.MouseWorld, Vector2.Zero, form.Damage(ImpactDamage), 6f, (float)Element.Solar);
		}
	}
}
