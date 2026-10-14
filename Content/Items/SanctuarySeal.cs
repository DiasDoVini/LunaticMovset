using LunaticMovset.Common;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	// Raises the cult's sanctuary around you: a hall of lunar brick with a chest for every
	// form, each holding its mask and the tomes of its spells. It flattens whatever stood
	// there, so it asks to be used somewhere empty.
	public class SanctuarySeal : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.CelestialSigil}";

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 45;
			Item.useAnimation = 45;
			Item.UseSound = SoundID.Item117;
			Item.consumable = true;
			Item.rare = ItemRarityID.Purple;
			Item.value = 0;
		}

		public override bool CanUseItem(Player player)
		{
			return Sanctuary.Fits(Sanctuary.Corner(player));
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
			{
				return true;
			}

			Sanctuary.Raise(player);
			SoundEngine.PlaySound(SoundID.Item119, player.Center);
			Main.NewText(Language.GetTextValue("Mods.LunaticMovset.Sanctuary.Raised"), CosmicPalette.Magenta);
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.Register();
		}
	}
}
