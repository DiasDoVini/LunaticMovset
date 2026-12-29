using System.Collections.Generic;
using LunaticMovset.Content.Elements.Items;
using LunaticMovset.Content.Players;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	public class CultistMask : ModItem
	{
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
			Item.consumable = false;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<LunaticFormPlayer>().MaskEquipped = true;
		}

		private const int ControlLines = 20;

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			float power = Main.LocalPlayer.GetModPlayer<LunaticFormPlayer>().SpellPower;

			// Line 0 is the power line; the rest is the control list.
			for (int i = 0; i < ControlLines; i++)
			{
				string key = "Mods.LunaticMovset.Items.CultistMask.Line" + i;
				string text = i == 0 ? Language.GetTextValue(key, (power * 100f).ToString("0")) : Language.GetTextValue(key);
				tooltips.Add(new TooltipLine(Mod, $"Lunatic{i}", text));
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
			// Placeholder recipe so the item is obtainable in a normal playthrough for testing.
			CreateRecipe()
				.AddIngredient(ItemID.WoodenSword)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
