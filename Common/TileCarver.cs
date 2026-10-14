using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Common
{
	// Terrain destruction shared by the spells that eat through the world.
	public static class TileCarver
	{
		// Leaves alone anything a player would not want eaten: storage, furniture and other
		// multi-tile pieces, pylons, altars (smashing them spawns ore and wraiths), and the
		// dungeon and temple bricks that are meant to gate progression.
		public static bool CanConsume(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 10))
			{
				return false;
			}

			Tile tile = Main.tile[x, y];

			if (!tile.HasTile)
			{
				return false;
			}

			int type = tile.TileType;

			if (Main.tileContainer[type] || Main.tileFrameImportant[type] || Main.tileDungeon[type])
			{
				return false;
			}

			if (type == TileID.LihzahrdBrick || type == TileID.DemonAltar || type == TileID.TeleportationPylon)
			{
				return false;
			}

			return WorldGen.CanKillTile(x, y);
		}

		// Destroys one tile if allowed. noItem skips the drop, for spells that erase so much
		// terrain at once that the drops would flood the item cap.
		public static bool Carve(int x, int y, bool noItem)
		{
			if (!CanConsume(x, y))
			{
				return false;
			}

			WorldGen.KillTile(x, y, noItem: noItem);

			if (Main.netMode == NetmodeID.Server)
			{
				NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, noItem ? 4 : 0, x, y);
			}

			return true;
		}

		// Carves every allowed tile inside a circle of world pixels, up to a budget.
		public static int CarveCircle(Vector2 center, float radius, bool noItem, int budget = int.MaxValue)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				return 0;
			}

			Point middle = center.ToTileCoordinates();
			int tiles = (int)(radius / 16f);
			int carved = 0;

			for (int x = middle.X - tiles; x <= middle.X + tiles && carved < budget; x++)
			{
				for (int y = middle.Y - tiles; y <= middle.Y + tiles && carved < budget; y++)
				{
					int dx = x - middle.X;
					int dy = y - middle.Y;

					if (dx * dx + dy * dy > tiles * tiles)
					{
						continue;
					}

					if (Carve(x, y, noItem))
					{
						carved++;
					}
				}
			}

			return carved;
		}
	}
}
