using System;
using System.Collections.Generic;
using System.Linq;
using LunaticMovset.Content.Elements;
using LunaticMovset.Content.Elements.Items;
using LunaticMovset.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// The cult's sanctuary: a hall of lunar brick raised around the player, with one chest
	// for every form, each holding that form's mask and the tomes of its spells, sorted by
	// what they do. The hall replaces whatever stood there, so it is raised on purpose and
	// never by accident (see SanctuarySeal).
	public static class Sanctuary
	{
		public const int Width = 58;
		public const int Height = 24;

		private const int WallThickness = 2;
		private const int FloorRow = Height - 4;
		private const int UpperRow = Height / 2 - 1;
		private const int ChestSpacing = 6;
		private const int FirstChestX = 8;
		private const int StairX = WallThickness;
		private const int StairWidth = 3;
		private const int TorchSpacing = 8;

		// Where the hall stands: centred on the player, its floor just under their feet.
		public static Point Corner(Player player)
		{
			Point feet = (player.Bottom + new Vector2(0f, 8f)).ToTileCoordinates();
			return new Point(feet.X - Width / 2, feet.Y - FloorRow);
		}

		public static bool Fits(Point corner)
		{
			return WorldGen.InWorld(corner.X, corner.Y, 10) && WorldGen.InWorld(corner.X + Width, corner.Y + Height, 10);
		}

		public static void Raise(Player player)
		{
			Point corner = Corner(player);

			if (!Fits(corner))
			{
				return;
			}

			Hollow(corner);
			Shell(corner);
			Floors(corner);
			Fill(corner, player);

			if (Main.netMode != NetmodeID.SinglePlayer)
			{
				NetMessage.SendTileSquare(-1, corner.X, corner.Y, Width, Height);
			}

			SpellDistortionSystem.AddPulse(player.Center, 640f, 40f, 40, CosmicPalette.Magenta, 0.3f);
		}

		// Everything inside goes, walls included, so the hall is never built into a hillside.
		private static void Hollow(Point corner)
		{
			for (int x = 0; x < Width; x++)
			{
				for (int y = 0; y < Height; y++)
				{
					int tileX = corner.X + x;
					int tileY = corner.Y + y;

					WorldGen.KillTile(tileX, tileY, noItem: true);
					WorldGen.KillWall(tileX, tileY, fail: false);
				}
			}
		}

		// The outer box of lunar brick, with the hall's own wall behind it.
		private static void Shell(Point corner)
		{
			for (int x = 0; x < Width; x++)
			{
				for (int y = 0; y < Height; y++)
				{
					int tileX = corner.X + x;
					int tileY = corner.Y + y;
					bool edge = x < WallThickness || x >= Width - WallThickness || y < WallThickness || y >= Height - WallThickness;

					if (edge)
					{
						WorldGen.PlaceTile(tileX, tileY, TileID.LunarBrick, mute: true, forced: true);
					}

					WorldGen.PlaceWall(tileX, tileY, WallID.LunarBrickWall, mute: true);
				}
			}
		}

		// The floor the chests stand on, the upper gallery, and a stair of platforms between.
		private static void Floors(Point corner)
		{
			for (int x = WallThickness; x < Width - WallThickness; x++)
			{
				WorldGen.PlaceTile(corner.X + x, corner.Y + FloorRow + 1, TileID.LunarBrick, mute: true, forced: true);

				// The gallery leaves a gap at the near end for the stair.
				if (x < StairX || x >= StairX + StairWidth)
				{
					WorldGen.PlaceTile(corner.X + x, corner.Y + UpperRow + 1, TileID.LunarBrick, mute: true, forced: true);
				}
			}

			for (int y = UpperRow + 1; y <= FloorRow; y++)
			{
				for (int x = 0; x < StairWidth; x++)
				{
					WorldGen.PlaceTile(corner.X + StairX + x, corner.Y + y, TileID.Platforms, mute: true, forced: true);
				}
			}

			// Torches along both floors.
			for (int x = FirstChestX - 2; x < Width - WallThickness; x += TorchSpacing)
			{
				WorldGen.PlaceTile(corner.X + x, corner.Y + FloorRow - 3, TileID.Torches, mute: true, forced: true, style: 19);
				WorldGen.PlaceTile(corner.X + x, corner.Y + UpperRow - 3, TileID.Torches, mute: true, forced: true, style: 19);
			}
		}

		// One chest per form, and one for the masks and the rest of the cult's things.
		private static void Fill(Point corner, Player player)
		{
			List<(string Name, List<Item> Items)> hoards = Hoards();
			int index = 0;

			foreach ((string name, List<Item> items) in hoards)
			{
				int row = index < 8 ? FloorRow : UpperRow;
				int column = FirstChestX + index % 8 * ChestSpacing;
				Place(corner.X + column, corner.Y + row, name, items);
				index++;
			}
		}

		private static void Place(int x, int y, string name, List<Item> items)
		{
			int chest = WorldGen.PlaceChest(x, y, TileID.Containers, notNearOtherChests: false, style: 1);

			if (chest < 0)
			{
				return;
			}

			Main.chest[chest].name = name;

			for (int i = 0; i < items.Count && i < Chest.maxItems; i++)
			{
				Main.chest[chest].item[i] = items[i];
			}
		}

		// What goes in each chest: the form's mask first, then its spells in the order they
		// sit on the keys, so a chest reads like the mask's own list.
		private static List<(string, List<Item>)> Hoards()
		{
			List<(string, List<Item>)> hoards = new();
			LunaticMovset mod = ModContent.GetInstance<LunaticMovset>();
			List<SpellTome> tomes = mod.GetContent<SpellTome>().ToList();

			foreach (Element element in ElementKits.All)
			{
				List<Item> items = new();
				int mask = FormMasks.MaskOf(element);

				if (mask > 0)
				{
					items.Add(new Item(mask));
				}

				foreach (SpellTome tome in tomes.Where(t => t.Spell.Element == element).OrderBy(t => t.Spell.Slot).ThenBy(t => t.Spell.Variant))
				{
					items.Add(new Item(tome.Type));
				}

				hoards.Add((Language.GetTextValue($"Mods.LunaticMovset.Mages.{element}.Name"), items));
			}

			// The last chest holds what belongs to no single form.
			List<Item> relics = new()
			{
				new Item(ModContent.ItemType<NullMask>()),
				new Item(ModContent.ItemType<OmniMaguus>()),
				new Item(ModContent.ItemType<CelestialTablet>()),
				new Item(ModContent.ItemType<CosmicDye>()),
				new Item(ModContent.ItemType<StarlitHourglass>()),
			};

			hoards.Add((Language.GetTextValue("Mods.LunaticMovset.Sanctuary.Relics"), relics));
			return hoards;
		}
	}
}
