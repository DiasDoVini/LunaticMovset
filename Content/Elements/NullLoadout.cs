using System;
using LunaticMovset.Content.Elements.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace LunaticMovset.Content.Elements
{
	// One spell of one form: which form it was taken from and which of its slots it is.
	public readonly struct SpellRef
	{
		public readonly Element Element;
		public readonly int Slot;

		// Which of several tomes for the same slot this is, when one spell comes in more than
		// one flavour: the lunatic cultist has a tome for each of his planets. 0 is the only
		// tome, or the one that leaves the choice to him.
		public readonly int Variant;

		public SpellRef(Element element, int slot, int variant = 0)
		{
			Element = element;
			Slot = slot;
			Variant = variant;
		}

		public bool Valid => Element != Element.None && Element != Element.Null && Slot >= 0 && Slot < SpellSlots.Total && ElementKits.Get(Element) != null;

		public ElementKit Kit => ElementKits.Get(Element);

		// The delegate for one of the twelve spells; movement and the ultimate are methods
		// on the kit instead, so they are run through Cast.
		public SpellAction Action => Slot < SpellSlots.SpellCount ? Kit?.Spells[Slot] : null;
	}

	// The null cultist's grimoire: which spell tome sits in each of his slots. The tomes are
	// held as real items, so a spell is only his while he carries the book for it, and the
	// window (NullGrimoireUI) moves them about like any other item slot.
	public class NullLoadout : ModPlayer
	{
		private const string SaveKey = "nullGrimoire";

		public readonly Item[] Slots = new Item[SpellSlots.Total];

		// Where the grimoire window sits and whether it is open, kept with the player so it
		// stays where it was left.
		public Vector2 WindowPosition = Vector2.Zero;

		public bool WindowOpen = true;

		public override void Initialize()
		{
			for (int i = 0; i < Slots.Length; i++)
			{
				Slots[i] = new Item();
			}
		}

		// What the tome in this slot casts, if there is one.
		public SpellRef At(int slot)
		{
			if (slot < 0 || slot >= Slots.Length)
			{
				return default;
			}

			return Slots[slot]?.ModItem is SpellTome tome ? tome.Spell : default;
		}

		public bool Holds(int slot) => At(slot).Valid;

		// Any tome fits any key: a dash can be bound to a mouse button and an ultimate to the
		// dash, and NullKit works out how to cast it there.
		public bool Fits(Item item, int slot)
		{
			return item.IsAir || item.ModItem is SpellTome;
		}

		public override void SaveData(TagCompound tag)
		{
			for (int i = 0; i < Slots.Length; i++)
			{
				if (!Slots[i].IsAir)
				{
					tag[$"{SaveKey}{i}"] = ItemIO.Save(Slots[i]);
				}
			}

			tag["nullWindowX"] = WindowPosition.X;
			tag["nullWindowY"] = WindowPosition.Y;
			tag["nullWindowOpen"] = WindowOpen;
		}

		public override void LoadData(TagCompound tag)
		{
			for (int i = 0; i < Slots.Length; i++)
			{
				string key = $"{SaveKey}{i}";
				Slots[i] = tag.ContainsKey(key) ? ItemIO.Load(tag.GetCompound(key)) : new Item();
			}

			WindowPosition = new Vector2(tag.GetFloat("nullWindowX"), tag.GetFloat("nullWindowY"));
			WindowOpen = !tag.ContainsKey("nullWindowOpen") || tag.GetBool("nullWindowOpen");
		}

		// The books are the player's, so they come back on death like the rest of the
		// inventory rather than dropping.
		public override void UpdateDead()
		{
		}
	}

	// The null cultist: a form with no magic of its own, which runs whatever spells its
	// grimoire holds. Anything left empty simply does nothing.
	public class NullKit : ElementKit
	{
		private const int EmptyDashSpeed = 13;
		private const int EmptyDashGuard = 10;

		public override Element Element => Element.Null;

		public override float FlightSpeed => 7f;

		public override float FlightAcceleration => 0.2f;

		public override int MovementCooldown => 40;

		protected override SpellAction[] CreateSpells()
		{
			SpellAction[] spells = new SpellAction[SpellSlots.SpellCount];

			for (int i = 0; i < spells.Length; i++)
			{
				int key = i;
				spells[i] = (form, casting, pressed, held) => BorrowedSpell.Cast(form, Tome(form, key), key, pressed, held);
			}

			return spells;
		}

		private static SpellRef Tome(ElementalFormPlayer form, int key)
		{
			return form.Player.GetModPlayer<NullLoadout>().At(key);
		}

		// With no tome for it, the dash is a plain lunge, so the form is never stuck.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			SpellRef borrowed = Tome(form, SpellSlots.Movement);

			if (borrowed.Valid)
			{
				BorrowedSpell.Cast(form, borrowed, SpellSlots.Movement, true, true, direction);
				return;
			}

			form.Player.velocity = direction * EmptyDashSpeed;
			form.MoveTimer = EmptyDashGuard;
			form.Sound(Terraria.ID.SoundID.Item8);
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			BorrowedSpell.Cast(form, Tome(form, SpellSlots.Ultimate), SpellSlots.Ultimate, true, true);
		}

		// Only a dash tome steers the flight or guards against damage, and only while it is
		// the one on the dash key.
		public override bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			SpellRef borrowed = Tome(form, SpellSlots.Movement);
			return borrowed.Valid && borrowed.Slot == SpellSlots.Movement && borrowed.Kit.UpdateMovement(form, input);
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			SpellRef borrowed = Tome(form, SpellSlots.Movement);
			return borrowed.Valid && borrowed.Slot == SpellSlots.Movement && borrowed.Kit.Invulnerable(form);
		}

		// Mana and life flow a little faster, since the form has nothing of its own.
		public override void UpdatePassive(ElementalFormPlayer form)
		{
			form.Player.manaRegenBonus += 4;
			form.Player.lifeRegen += 2;
		}
	}

	// Casting a spell taken from another form, on whichever key it was put: a normal spell
	// runs itself, while a dash or an ultimate put on another key is cast once per press, on
	// its own cooldown. The same path serves the null cultist's grimoire and a plain
	// character reading from the tome in their hand.
	public static class BorrowedSpell
	{
		public static void Cast(ElementalFormPlayer form, SpellRef borrowed, int key, bool pressed, bool held, Vector2 direction = default)
		{
			if (!borrowed.Valid)
			{
				return;
			}

			// One of the twelve spells: it runs itself, on the key's own cooldown.
			if (borrowed.Action is SpellAction spell)
			{
				form.CastVariant = borrowed.Variant;
				spell(form, key, pressed, held);
				return;
			}

			if (!pressed)
			{
				return;
			}

			bool ultimate = borrowed.Slot == SpellSlots.Ultimate;
			int cooldown = ultimate ? borrowed.Kit.UltimateCooldown : borrowed.Kit.MovementCooldown;

			if (!form.Ready(key))
			{
				form.ShowCooldown(key);
				return;
			}

			form.StartCooldown(key, cooldown);
			form.CastingSlot = key;

			if (ultimate)
			{
				Main.NewText(borrowed.Kit.UltimateShout, borrowed.Kit.Palette.Hot);
				borrowed.Kit.Ultimate(form);
				return;
			}

			// A dash goes the way it was aimed: the way the player is moving when it is the
			// dash itself, toward the cursor when it was put on another key.
			borrowed.Kit.Movement(form, direction == default ? form.Aim : direction);
		}
	}
}
