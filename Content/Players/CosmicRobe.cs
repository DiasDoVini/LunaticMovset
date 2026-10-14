using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Players
{
	// The shader that paints the cultist's robe as a drifting night sky and makes its gold
	// trim shimmer (Assets/Effects/CosmicRobe, source in LunaticMovset-tools/Shaders). The
	// game looks armor shaders up through an item, so this hidden item only carries it.
	public class CosmicRobe : ModItem
	{
		public override string Texture => "LunaticMovset/Content/Items/CultistMask";

		// The shader id for DrawData.shader.
		public static int ShaderId => GameShaders.Armor.GetShaderIdFromItemId(ModContent.ItemType<CosmicRobe>());

		public override void SetStaticDefaults()
		{
			ItemID.Sets.Deprecated[Type] = true;

			if (!Main.dedServ)
			{
				Asset<Effect> effect = ModContent.Request<Effect>("LunaticMovset/Assets/Effects/CosmicRobe", AssetRequestMode.ImmediateLoad);
				GameShaders.Armor.BindShader(Type, new ArmorShaderData(effect, "RobePass"));
			}
		}

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 20;
		}
	}
}
