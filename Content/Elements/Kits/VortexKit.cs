using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using CultistProjectiles = LunaticMovset.Content.Projectiles;

namespace LunaticMovset.Content.Elements
{
	// The vortex cultist: the pillar of the storm and of distance. The lunatic cultist's
	// vortex world, a rapid vortex rifle, a sniper shot charged behind a laser sight,
	// rockets that lock on to every marked enemy, phantasm arrows and a magnet sphere; hornets and a lunar turret; the vortex armour's
	// stealth; a jump through a portal that passes walls; and a singularity to finish.
	// Signatures after: Macross (the Itano Circus) and the lunatic cultist.
	public class VortexKit : ElementKit
	{
		private const float JumpDistance = 360f;
		private const int SingularityDamage = 40;
		private const int SingularityDuration = 360;

		public override Element Element => Element.Vortex;

		public override float FlightSpeed => 8f;

		public override float FlightAcceleration => 0.24f;

		public override int MovementCooldown => 40;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Vortex rifle.
			Repeat(6, form =>
			{
				form.PoseCast(8);
				form.Sound(SoundID.Item11 with { Volume = 0.5f, MaxInstances = 4 });
				Cast.Bolt(form, Spellbook.VortexArrow, form.Hands, form.Aim.RotatedByRandom(0.04f) * 24f, form.Damage(18), 1f);
			}),

			// The lunatic cultist's vortex world: a storm at the cursor that drags enemies in
			// and lashes them with lightning.
			Tap(195, form =>
			{
				form.PoseSummon(24);
				form.Sound(SoundID.Item122);
				form.Spawn<CultistProjectiles.VortexStorm>(Main.MouseWorld, Vector2.Zero, form.Damage(37), 0f, form.Duration(CultistProjectiles.VortexStorm.LifeTicks));
			}),

			// Lock-on: hold and sweep the cursor over enemies to mark them, let go to loose a
			// seeking rocket at each.
			Channel(90, (form, slot) =>
			{
				form.Sound(SoundID.Item149);
				form.Spawn<LockOn>(form.Player.Center, Vector2.Zero, form.Damage(40), 4f, slot);
			}),

			// Shift: phantasm arrows.
			Repeat(22, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item5);
				Cast.Fan(form, Spellbook.PhantasmArrow, 3, 0.3f, 16f, form.Damage(26), 2f);
			}),

			// Shift: magnet sphere.
			Tap(150, form =>
			{
				form.PoseCast(16);
				form.Sound(SoundID.Item93);
				Cast.Bolt(form, Spellbook.MagnetSphere, form.Hands, form.Aim * 5f, form.Damage(32), 1f);
			}),

			// Shift: sniper shot: hold to aim and charge, let go to fire across the screen.
			Channel(60, (form, slot) =>
			{
				form.Sound(SoundID.Item149 with { Pitch = -0.4f });
				form.Spawn<SniperScope>(form.Hands, form.Aim, form.Damage(70), 8f, slot);
			}),

			// Ctrl: phantasmal drill, which bores through terrain.
			Tap(15, form =>
			{
				form.PoseCast(8);
				form.Sound(SoundID.Item12);
				Cast.Bolt(form, Spellbook.PhantasmalDrill, form.Hands, form.Aim * 14f, form.Damage(24));
			}),

			// Ctrl: vortex hornets.
			Summon(Spellbook.Hornet, 26),

			// Ctrl: lunar turret.
			Sentry(Spellbook.VortexTurret, 30, 300, 1800),

			// Alt: vortex stealth.
			Empower<VortexStealth>(1200, 600),

			// Alt: vortex overdrive, with a little healing.
			Tap(1800, form =>
			{
				form.Buff<VortexOverdrive>(900);
				form.Heal(0.1f);
				form.PoseSummon(24);
				form.Sound(SoundID.Item93);
				form.Burst(40, 7f);
			}),

			// Alt: vortex ward.
			Ward(40),
		};

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			form.ArmorPenetration += 15;
			form.CritBonus += 10f;
			player.moveSpeed += 0.15f;
			player.buffImmune[BuffID.VortexDebuff] = true;
			player.buffImmune[BuffID.Electrified] = true;

			if (Main.rand.NextBool(9))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Vortex, 0f, -1f);
				dust.noGravity = true;
			}
		}

		// Portal Jump: the cultist steps through a portal and out of another a long way off,
		// passing through walls on the way, as long as there is room at the other end.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			Player player = form.Player;
			Vector2 start = player.Center;

			for (float distance = JumpDistance; distance > 16f; distance -= 16f)
			{
				Vector2 center = start + direction * distance;

				if (!Collision.SolidCollision(center - player.Size / 2f, player.width, player.height))
				{
					player.Center = center;
					break;
				}
			}

			player.velocity = direction * 6f;
			player.fallStart = (int)(player.position.Y / 16f);
			form.Sound(SoundID.Item8 with { Pitch = -0.3f });

			foreach (Vector2 end in new[] { start, player.Center })
			{
				Common.SpellDistortionSystem.AddPulse(end, 140f, 18f, 18, Palette.Hot, 0.25f);

				for (int i = 0; i < 20; i++)
				{
					Dust dust = Dust.NewDustPerfect(end, DustID.Vortex, Main.rand.NextVector2CircularEdge(5f, 5f), 0, Color.White, 1.4f);
					dust.noGravity = true;
				}
			}
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<CelestialRite>(Main.MouseWorld, Vector2.Zero, form.Damage(SingularityDamage), 4f, (float)Element.Vortex, form.Duration(SingularityDuration));
		}
	}
}
