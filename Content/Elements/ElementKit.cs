using System;
using System.Collections.Generic;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// Runs one spell for a tick while its button is pressed or held. slot is the spell's
	// own cooldown slot, so shared helpers can start the right cooldown.
	public delegate void SpellAction(ElementalFormPlayer form, int slot, bool pressed, bool held);

	// Every mage has twelve spells: three buttons (left, middle, right) under four
	// stances (none, Shift, Ctrl, Alt). The layout is the same for every mage:
	//   none  - the basic attack, the special and the secondary
	//   Shift - a second set of attacks
	//   Ctrl  - a spell that digs through terrain, a summon and a sentry or field
	//   Alt   - an empowering buff, a sustaining spell and a ward
	public static class SpellSlots
	{
		public const int Buttons = 3;
		public const int Stances = 4;
		public const int SpellCount = Buttons * Stances;
		public const int Movement = SpellCount;
		public const int Ultimate = SpellCount + 1;
		public const int Total = SpellCount + 2;

		public const int Left = 0;
		public const int Middle = 1;
		public const int Right = 2;

		public const int None = 0;
		public const int Shift = 1;
		public const int Ctrl = 2;
		public const int Alt = 3;

		public static int Of(int stance, int button) => stance * Buttons + button;

		public static int ButtonOf(int slot) => slot % Buttons;
	}

	// One elemental form's moveset. Kits are shared by every player, so anything that
	// changes during play lives on ElementalFormPlayer, which is passed in.
	public abstract class ElementKit
	{
		private SpellAction[] spells;

		public abstract Element Element { get; }

		public string Name => Language.GetTextValue($"Mods.LunaticMovset.Mages.{Element}.Name");

		public string UltimateShout => Language.GetTextValue($"Mods.LunaticMovset.Mages.{Element}.Ultimate");

		public ElementPalette Palette => ElementPalette.Of(Element);

		public virtual float FlightSpeed => 6.5f;

		public virtual float FlightAcceleration => 0.18f;

		public virtual int MovementCooldown => 40;

		public virtual int UltimateCooldown => 3600;

		// The twelve spells in slot order: none L/M/R, Shift L/M/R, Ctrl L/M/R, Alt L/M/R.
		public SpellAction[] Spells => spells ??= CreateSpells();

		protected abstract SpellAction[] CreateSpells();

		public virtual void UpdatePassive(ElementalFormPlayer form)
		{
		}

		public abstract void Movement(ElementalFormPlayer form, Vector2 direction);

		public abstract void Ultimate(ElementalFormPlayer form);

		// Called before normal flight each tick; return true when the technique is steering
		// the player itself.
		public virtual bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			return false;
		}

		public virtual bool Invulnerable(ElementalFormPlayer form)
		{
			return false;
		}

		// Fires once per press when off cooldown.
		protected static SpellAction Tap(int cooldown, Action<ElementalFormPlayer> cast)
		{
			return (form, slot, pressed, held) =>
			{
				if (!pressed)
				{
					return;
				}

				if (!form.Ready(slot))
				{
					form.ShowCooldown(slot);
					return;
				}

				form.StartCooldown(slot, cooldown);
				form.CastingSlot = slot;
				cast(form);
			};
		}

		// Fires again and again while the button is held.
		protected static SpellAction Repeat(int interval, Action<ElementalFormPlayer> cast)
		{
			return (form, slot, pressed, held) =>
			{
				if (!held || !form.Ready(slot))
				{
					return;
				}

				form.StartCooldown(slot, interval);
				cast(form);
			};
		}

		// Starts a spell that keeps itself going while its button stays down (beams, rifts,
		// charges); the cast gets the slot so the projectile can watch it.
		protected static SpellAction Channel(int cooldown, Action<ElementalFormPlayer, int> cast)
		{
			return (form, slot, pressed, held) =>
			{
				if (!pressed)
				{
					return;
				}

				if (!form.Ready(slot))
				{
					form.ShowCooldown(slot);
					return;
				}

				form.StartCooldown(slot, cooldown);
				form.CastingSlot = slot;
				cast(form, slot);
			};
		}

		// Two summoned spirits at first, up to four as life and mana grow.
		protected static int SummonCount(ElementalFormPlayer form) => 2 + (int)(form.Power.PoolProgress * 2.5f);

		// A self buff, lasting longer with the character's scaling.
		protected static SpellAction Empower<T>(int cooldown, int duration) where T : ModBuff
		{
			return Tap(cooldown, form =>
			{
				form.Buff<T>(duration);
				form.PoseSummon(24);
				form.Sound(SoundID.Item4);
				form.Burst(30, 6f);
				Common.SpellDistortionSystem.AddPulse(form.Player.Center, 220f, 14f, 18, form.Kit.Palette.Hot, 0.2f);
			});
		}

		// Calls the element's spirits to fight beside the mage, or dismisses them.
		protected static SpellAction Summon(MinionSpec spec, int damage)
		{
			return Tap(60, form => SpellMinion.Toggle(form, spec, SummonCount(form), form.Damage(damage)));
		}

		// Places a sentry at the cursor for a while.
		protected static SpellAction Sentry(MinionSpec spec, int damage, int cooldown, int duration)
		{
			return Tap(cooldown, form => SpellMinion.PlaceSentry(form, spec, Main.MouseWorld, form.Damage(damage), duration));
		}

		// A ring of the element that guards against projectiles.
		protected static SpellAction Ward(int damage, int cooldown = 1500, int duration = 900)
		{
			return Tap(cooldown, form =>
			{
				form.PoseSummon(20);
				Cast.Ward(form, form.Damage(damage), duration);
			});
		}
	}

	public static class ElementKits
	{
		// The ten mages, cycled by the Omni Maguus.
		public static readonly Element[] Mages =
		{
			Element.Water, Element.Fire, Element.Earth, Element.Air,
			Element.Lightning, Element.Void, Element.Light, Element.Dark,
			Element.Blood, Element.Ice,
		};

		// The four planetary cultists, cycled by the Celestial Tablet.
		public static readonly Element[] Cultists =
		{
			Element.Solar, Element.Nebula, Element.Stardust, Element.Vortex,
		};

		// Every form with a kit: the mages, the cultists and the null cultist.
		public static readonly Element[] All =
		{
			Element.Water, Element.Fire, Element.Earth, Element.Air,
			Element.Lightning, Element.Void, Element.Light, Element.Dark,
			Element.Blood, Element.Ice, Element.Solar, Element.Nebula,
			Element.Stardust, Element.Vortex, Element.Cosmic,
		};

		private static readonly Dictionary<Element, ElementKit> kits = new()
		{
			[Element.Water] = new WaterKit(),
			[Element.Fire] = new FireKit(),
			[Element.Earth] = new EarthKit(),
			[Element.Air] = new AirKit(),
			[Element.Lightning] = new LightningKit(),
			[Element.Void] = new VoidKit(),
			[Element.Light] = new LightKit(),
			[Element.Dark] = new DarkKit(),
			[Element.Blood] = new BloodKit(),
			[Element.Ice] = new IceKit(),
			[Element.Solar] = new SolarKit(),
			[Element.Nebula] = new NebulaKit(),
			[Element.Stardust] = new StardustKit(),
			[Element.Vortex] = new VortexKit(),
			[Element.Null] = new NullKit(),
			[Element.Cosmic] = new CosmicKit(),
		};

		public static ElementKit Get(Element element)
		{
			return kits.TryGetValue(element, out ElementKit kit) ? kit : null;
		}
	}

	// The groups of forms a single item can turn between with Q. The order is kept in
	// saves, so only add to the end.
	public static class FormCycles
	{
		public const int MageCycle = 0;
		public const int CultistCycle = 1;

		public static readonly Element[][] Lists = { ElementKits.Mages, ElementKits.Cultists };

		public static readonly Element[] Defaults = { Element.Water, Element.Solar };

		public static readonly string[] SaveKeys = { "omniElement", "celestialElement" };

		public static int Count => Lists.Length;

		public static int CycleOf(Element element)
		{
			for (int i = 0; i < Lists.Length; i++)
			{
				if (Array.IndexOf(Lists[i], element) >= 0)
				{
					return i;
				}
			}

			return -1;
		}
	}
}
