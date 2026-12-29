using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// Summons vanilla bosses on a player, the way their summoning items do. Like the time
	// control, a client only asks and the server does the spawning.
	public static class BossSummoner
	{
		public sealed class Boss
		{
			public string Key;

			public string NameKey => "Mods.LunaticMovset.Bosses." + Key;

			public string Name => Language.GetTextValue(NameKey);
			public int Icon;
			public int[] Types;
		}

		// Sent over the network by index, so keep the order stable.
		public static readonly Boss[] Bosses =
		{
			Entry("KingSlime", ItemID.SlimeCrown, NPCID.KingSlime),
			Entry("EyeOfCthulhu", ItemID.SuspiciousLookingEye, NPCID.EyeofCthulhu),
			Entry("EaterOfWorlds", ItemID.WormFood, NPCID.EaterofWorldsHead),
			Entry("BrainOfCthulhu", ItemID.BloodySpine, NPCID.BrainofCthulhu),
			Entry("QueenBee", ItemID.Abeemination, NPCID.QueenBee),
			Entry("Deerclops", ItemID.DeerThing, NPCID.Deerclops),
			Entry("Skeletron", ItemID.ClothierVoodooDoll, NPCID.SkeletronHead),
			Entry("WallOfFlesh", ItemID.GuideVoodooDoll, NPCID.WallofFlesh),
			Entry("QueenSlime", ItemID.QueenSlimeCrystal, NPCID.QueenSlimeBoss),
			Entry("Destroyer", ItemID.MechanicalWorm, NPCID.TheDestroyer),
			Entry("Twins", ItemID.MechanicalEye, NPCID.Retinazer, NPCID.Spazmatism),
			Entry("SkeletronPrime", ItemID.MechanicalSkull, NPCID.SkeletronPrime),
			Entry("Plantera", ItemID.PlanteraBossBag, NPCID.Plantera),
			Entry("Golem", ItemID.LihzahrdPowerCell, NPCID.Golem),
			Entry("DukeFishron", ItemID.TruffleWorm, NPCID.DukeFishron),
			Entry("EmpressOfLight", ItemID.EmpressButterfly, NPCID.HallowBoss),
			Entry("LunaticCultist", ItemID.CultistBossBag, NPCID.CultistBoss),
			Entry("MoonLord", ItemID.CelestialSigil, NPCID.MoonLordCore),
		};

		private static readonly Color MessageColor = new Color(255, 120, 120);

		private static Boss Entry(string key, int icon, params int[] types)
		{
			return new Boss { Key = key, Icon = icon, Types = types };
		}

		public static void Request(int index)
		{
			if (index < 0 || index >= Bosses.Length)
			{
				return;
			}

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket packet = ModContent.GetInstance<TimeControlSystem>().Mod.GetPacket();
				packet.Write((byte)LunaticPacket.SummonBoss);
				packet.Write((byte)index);
				packet.Send();
				return;
			}

			Summon(index, Main.myPlayer);
		}

		public static void Summon(int index, int playerIndex)
		{
			if (index < 0 || index >= Bosses.Length)
			{
				return;
			}

			Boss boss = Bosses[index];
			Player player = Main.player[playerIndex];

			if (!player.active || player.dead)
			{
				return;
			}

			if (NPC.AnyNPCs(boss.Types[0]))
			{
				Say("BossPresent", boss);
				return;
			}

			if (boss.Types[0] == NPCID.WallofFlesh)
			{
				SummonWallOfFlesh(player, boss);
				return;
			}

			SoundEngine.PlaySound(SoundID.Roar, player.Center);

			// SpawnOnPlayer announces the boss and syncs it, like a summoning item.
			foreach (int type in boss.Types)
			{
				NPC.SpawnOnPlayer(playerIndex, type);
			}
		}

		// The wall can only rise from the underworld, the same rule its voodoo doll follows.
		private static void SummonWallOfFlesh(Player player, Boss boss)
		{
			if (player.Center.Y / 16f < Main.UnderworldLayer)
			{
				Say("BossNeedsUnderworld", boss);
				return;
			}

			SoundEngine.PlaySound(SoundID.Roar, player.Center);
			NPC.SpawnWOF(player.Center);
		}

		// Sent as a localization key, so every player reads it in their own language.
		private static void Say(string key, Boss boss)
		{
			NetworkText message = NetworkText.FromKey("Mods.LunaticMovset.TimeControl." + key, NetworkText.FromKey(boss.NameKey));

			if (Main.netMode == NetmodeID.Server)
			{
				ChatHelper.BroadcastChatMessage(message, MessageColor);
			}
			else
			{
				Main.NewText(message.ToString(), MessageColor);
			}
		}
	}
}
