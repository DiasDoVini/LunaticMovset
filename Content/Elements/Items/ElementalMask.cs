using System.Collections.Generic;
using LunaticMovset.Content.Items;
using LunaticMovset.Content.Players;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Items
{
	// Decides which form F calls up when several masks are carried: an equipped mask wins,
	// otherwise the first mask found in the inventory.
	public static class FormMasks
	{
		private const int FirstAccessorySlot = 3;
		private const int LastAccessorySlot = 9;

		// Which mask item grants a form, filled in the first time it is asked for.
		private static Dictionary<Element, int> masks;

		public static int MaskOf(Element element)
		{
			if (masks == null)
			{
				masks = new Dictionary<Element, int>();

				foreach (ElementalMask mask in ModContent.GetInstance<LunaticMovset>().GetContent<ElementalMask>())
				{
					masks[mask.Element] = mask.Type;
				}

				// The Lunatic Cultist's own mask is not an elemental one, but his magic is written
				// into tomes all the same.
				masks[Element.Cosmic] = ModContent.ItemType<CultistMask>();
			}

			return masks.TryGetValue(element, out int type) ? type : 0;
		}

		// Worn in one of the accessory slots, rather than merely carried.
		public static bool Equipped(Player player, int type)
		{
			for (int i = FirstAccessorySlot; i <= LastAccessorySlot; i++)
			{
				if (player.armor[i].type == type)
				{
					return true;
				}
			}

			return false;
		}

		// Worn in an accessory slot or carried in the inventory.
		public static bool Carries(Player player, int type)
		{
			return Equipped(player, type) || player.HasItem(type);
		}

		public static bool IsFormMask(Item item)
		{
			return !item.IsAir && (item.ModItem is ElementalMask || item.ModItem is FormCycleItem || item.type == ModContent.ItemType<CultistMask>());
		}

		public static Item Chosen(Player player)
		{
			for (int i = FirstAccessorySlot; i <= LastAccessorySlot; i++)
			{
				if (IsFormMask(player.armor[i]))
				{
					return player.armor[i];
				}
			}

			foreach (Item item in player.inventory)
			{
				if (IsFormMask(item))
				{
					return item;
				}
			}

			return null;
		}

		// Takes on the form a mask belongs to, or drops it if already worn. Only one form is
		// ever active, so taking one ends the other.
		public static void Toggle(Player player, Item mask)
		{
			LunaticFormPlayer cultist = player.GetModPlayer<LunaticFormPlayer>();
			ElementalFormPlayer elemental = player.GetModPlayer<ElementalFormPlayer>();

			// A cycle item calls up whichever form is selected on it, or ends any form.
			if (mask.ModItem is FormCycleItem cycler)
			{
				if (cultist.Transformed)
				{
					cultist.ToggleForm();
				}

				if (elemental.Active)
				{
					elemental.EndForm();
				}
				else
				{
					elemental.ToggleForm(elemental.CycleSelection[cycler.Cycle]);
				}

				return;
			}

			if (mask.ModItem is ElementalMask elementalMask)
			{
				if (cultist.Transformed)
				{
					cultist.ToggleForm();
				}

				elemental.ToggleForm(elementalMask.Element);
				return;
			}

			elemental.EndForm();
			cultist.ToggleForm();
		}
	}

	// A mask that grants one of the elemental forms, worn as an accessory or carried.
	public abstract class ElementalMask : ModItem
	{
		public abstract Element Element { get; }

		protected abstract int RecipeIngredient { get; }

		protected virtual int RecipeAmount => 10;

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.accessory = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.UseSound = SoundID.Item29;
			Item.value = 0;
			Item.rare = ItemRarityID.LightRed;
			Item.maxStack = 1;
		}

		// The spell list itself is the item's localized tooltip; this adds the live spell
		// power above it.
		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			float power = Main.LocalPlayer.GetModPlayer<LunaticFormPlayer>().SpellPower;
			string text = Language.GetTextValue("Mods.LunaticMovset.Mages.PowerLine", (power * 100f).ToString("0"));
			int index = tooltips.FindIndex(line => line.Name == "Tooltip0");
			TooltipLine powerLine = new TooltipLine(Mod, "ElementalPower", text) { OverrideColor = ElementPalette.Of(Element).Hot };

			if (index >= 0)
			{
				tooltips.Insert(index, powerLine);
			}
			else
			{
				tooltips.Add(powerLine);
			}
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer)
			{
				FormMasks.Toggle(player, Item);
			}

			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(RecipeIngredient, RecipeAmount)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}

	public class WaterMask : ElementalMask
	{
		public override Element Element => Element.Water;

		protected override int RecipeIngredient => ItemID.BottledWater;
	}

	public class FireMask : ElementalMask
	{
		public override Element Element => Element.Fire;

		protected override int RecipeIngredient => ItemID.Torch;
	}

	public class EarthMask : ElementalMask
	{
		public override Element Element => Element.Earth;

		protected override int RecipeIngredient => ItemID.StoneBlock;

		protected override int RecipeAmount => 20;
	}

	public class AirMask : ElementalMask
	{
		public override Element Element => Element.Air;

		protected override int RecipeIngredient => ItemID.Feather;

		protected override int RecipeAmount => 3;
	}

	public class LightningMask : ElementalMask
	{
		public override Element Element => Element.Lightning;

		protected override int RecipeIngredient => ItemID.Topaz;

		protected override int RecipeAmount => 3;
	}

	public class VoidMask : ElementalMask
	{
		public override Element Element => Element.Void;

		protected override int RecipeIngredient => ItemID.Obsidian;
	}

	public class LightMask : ElementalMask
	{
		public override Element Element => Element.Light;

		protected override int RecipeIngredient => ItemID.FallenStar;

		protected override int RecipeAmount => 3;
	}

	public class DarkMask : ElementalMask
	{
		public override Element Element => Element.Dark;

		protected override int RecipeIngredient => ItemID.Lens;

		protected override int RecipeAmount => 3;
	}

	public class BloodMask : ElementalMask
	{
		public override Element Element => Element.Blood;

		protected override int RecipeIngredient => ItemID.LesserHealingPotion;

		protected override int RecipeAmount => 5;
	}

	public class IceMask : ElementalMask
	{
		public override Element Element => Element.Ice;

		protected override int RecipeIngredient => ItemID.IceBlock;

		protected override int RecipeAmount => 20;
	}

	public class SolarMask : ElementalMask
	{
		public override Element Element => Element.Solar;

		protected override int RecipeIngredient => ItemID.HellstoneBar;

		protected override int RecipeAmount => 5;
	}

	public class NebulaMask : ElementalMask
	{
		public override Element Element => Element.Nebula;

		protected override int RecipeIngredient => ItemID.Amethyst;

		protected override int RecipeAmount => 5;
	}

	public class StardustMask : ElementalMask
	{
		public override Element Element => Element.Stardust;

		protected override int RecipeIngredient => ItemID.Sapphire;

		protected override int RecipeAmount => 5;
	}

	public class VortexMask : ElementalMask
	{
		public override Element Element => Element.Vortex;

		protected override int RecipeIngredient => ItemID.Emerald;

		protected override int RecipeAmount => 5;
	}

	// The null cultist: a form with no magic of its own, which casts whatever spell tomes
	// are put in its grimoire (the window that opens with the inventory).
	public class NullMask : ElementalMask
	{
		public override Element Element => Element.Null;

		protected override int RecipeIngredient => ItemID.FallenStar;

		protected override int RecipeAmount => 15;
	}
}
