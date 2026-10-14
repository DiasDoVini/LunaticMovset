using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	// A dye that paints whatever wears it with the Lunatic Cultist's night sky: the same
	// drifting nebula, clouds and stars as his robe. It uses the shader's FillPass, which
	// reads the armour's own shading and paints the sky over it, so folds and plates still
	// read.
	public class CosmicDye : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.MidnightRainbowDye}";

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 28;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Purple;
			Item.dye = (byte)GameShaders.Armor.GetShaderIdFromItemId(Type);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.BottledWater)
				.AddIngredient(ItemID.FallenStar, 5)
				.AddTile(TileID.DyeVat)
				.Register();
		}
	}

	// The shader is bound once every item type exists, so the dye can be looked up by its
	// own type.
	public class CosmicDyeLoader : ModSystem
	{
		public override void PostSetupContent()
		{
			if (Main.dedServ)
			{
				return;
			}

			Asset<Effect> effect = ModContent.Request<Effect>("LunaticMovset/Assets/Effects/CosmicRobe", AssetRequestMode.ImmediateLoad);
			GameShaders.Armor.BindShader(ModContent.ItemType<CosmicDye>(), new ArmorShaderData(effect, "FillPass"));
		}
	}
}
