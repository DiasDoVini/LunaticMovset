using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The Lunatic Cultist's own magic, written into tomes like everyone else's. The spells
	// are his (LunaticFormPlayer.CastFromTome), so the kit only decides what each key does
	// and how long it waits; his own cooldowns still apply underneath.
	//
	// These are the forbidden pages: their tomes are painted with the night sky itself.
	public class CosmicKit : ElementKit
	{
		private const int SphereCooldown = 40;
		private const int DeathrayCooldown = 240;
		private const int OrbCooldown = 180;
		private const int RainCooldown = 60;
		private const int PlanetCooldown = 600;
		private const int RitualCooldown = 420;
		private const int VoidCooldown = 300;
		private const int CloneCooldown = 300;
		private const int DragonCooldown = 600;
		private const int ShieldCooldown = 1200;
		private const int RenewalCooldown = 1800;
		private const int FrenzyCooldown = 1800;

		public override Element Element => Element.Cosmic;

		public override float FlightSpeed => 8f;

		public override float FlightAcceleration => 0.22f;

		public override int MovementCooldown => 45;

		public override int UltimateCooldown => 3600;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Phantasmal sphere, thrown already gathered.
			Tap(SphereCooldown, form => Cast(form, 0)),

			// Phantasmal deathray.
			Tap(DeathrayCooldown, form => Cast(form, 1)),

			// The verdant orb, which breaks into a pillar of light.
			Tap(OrbCooldown, form => Cast(form, 2)),

			// Shift: one volley of the crystal rain.
			Tap(RainCooldown, form => Cast(form, 3)),

			// Shift: the planet chosen on the cultist's own wheel.
			Tap(PlanetCooldown, form => Cast(form, 4)),

			// Shift: the star seal.
			Tap(RitualCooldown, form => Cast(form, 5)),

			// Ctrl: the corrupted sphere, which eats a tunnel.
			Tap(VoidCooldown, form => Cast(form, 6)),

			// Ctrl: illusions.
			Tap(CloneCooldown, form => Cast(form, 7)),

			// Ctrl: the cultist's dragon.
			Tap(DragonCooldown, form => Cast(form, 8)),

			// Alt: the barrier.
			Tap(ShieldCooldown, form => Cast(form, 9)),

			// Alt: lunar renewal.
			Tap(RenewalCooldown, form => Cast(form, 10)),

			// Alt: lunar frenzy.
			Tap(FrenzyCooldown, form => Cast(form, 11)),
		};

		private static void Cast(ElementalFormPlayer form, int spell)
		{
			form.PoseCast(14);
			form.Player.GetModPlayer<LunaticFormPlayer>().CastFromTome(spell, form.CastVariant);
		}

		// The worlds his planet spell can call, each with its own tome: the wheel order, plus
		// one more tome that leaves the choice to the wheel itself.
		public const int PlanetSlot = 4;

		public const int Planets = 5;

		// The cultist's teleport, which leaves a rift where it started.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.Player.GetModPlayer<LunaticFormPlayer>().CastFromTome(SpellSlots.Movement);
			form.MoveTimer = 10;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.PoseSummon(40);
			form.Player.GetModPlayer<LunaticFormPlayer>().CastFromTome(SpellSlots.Ultimate);
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			form.Player.manaRegenBonus += 6;
			Lighting.AddLight(form.Player.Center, Palette.Hot.ToVector3() * 0.5f);

			if (Main.rand.NextBool(12))
			{
				Dust dust = Dust.NewDustDirect(form.Player.position, form.Player.width, form.Player.height, DustID.PurpleTorch, 0f, -1f, 0, default, 0.9f);
				dust.noGravity = true;
			}
		}
	}
}
