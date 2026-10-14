using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	// A crate made from a single dirt block that holds one of every item in the mod, for
	// testing and for quick starts. The list is built from the mod's own items, so new ones
	// are included without touching this.
	public class LunaticCrate : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.GoldenCrate}";

		public override void SetStaticDefaults()
		{
			ItemID.Sets.OpenableBag[Type] = true;
		}

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.rare = ItemRarityID.Purple;
			Item.value = 0;
		}

		public override bool CanRightClick() => true;

		public override void ModifyItemLoot(ItemLoot itemLoot)
		{
			foreach (ModItem item in Mod.GetContent<ModItem>())
			{
				// Not itself, nor the hidden items that only carry an effect, and not the
				// hundreds of spell tomes, which are written at a bookcase.
				if (item.Type == Type || ItemID.Sets.Deprecated[item.Type] || item is Elements.Items.SpellTome)
				{
					continue;
				}

				itemLoot.Add(ItemDropRule.Common(item.Type));
			}
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.Register();
		}
	}
}
