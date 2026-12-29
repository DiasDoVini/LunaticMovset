using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// Sent over the network as a byte, so keep the values stable.
	public enum TimeAction : byte
	{
		Dawn,
		Noon,
		Dusk,
		Midnight,
		FreezeTime,
		Rain,
		Sandstorm,
		SlimeRain,
		Wind,
		ClearSky,
		BloodMoon,
		Eclipse,
		GoblinArmy,
		Pirates,
		FrostLegion,
		Martians,
		PumpkinMoon,
		FrostMoon,
		Party,
		StopEvents,
	}

	public enum LunaticPacket : byte
	{
		TimeAction,
		SummonBoss,
	}

	// The cultist's command over time, weather and events. World state belongs to the
	// server, so a client only asks for the change and the server applies and syncs it.
	public class TimeControlSystem : ModSystem
	{
		private const float StrongWind = 0.8f;
		private const int WindHoldTicks = 60 * 60 * 10;

		// While frozen the clock stops, but the world keeps updating as usual.
		public static bool Frozen { get; private set; }

		public static bool Windy => Math.Abs(Main.windSpeedTarget) >= StrongWind * 0.9f;

		public static bool InvasionActive(int type) => Main.invasionType == type && Main.invasionSize > 0;

		public static void Request(TimeAction action)
		{
			SoundEngine.PlaySound(SoundID.Item4);

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket packet = ModContent.GetInstance<TimeControlSystem>().Mod.GetPacket();
				packet.Write((byte)LunaticPacket.TimeAction);
				packet.Write((byte)action);
				packet.Send();
				return;
			}

			Apply(action);
		}

		public static void Apply(TimeAction action)
		{
			NetworkText message = Perform(action);

			if (Main.netMode == NetmodeID.Server)
			{
				NetMessage.SendData(MessageID.WorldData);
				ChatHelper.BroadcastChatMessage(message, MessageColor);
			}
			else
			{
				Main.NewText(message.ToString(), MessageColor);
			}
		}

		// Messages are sent as localization keys, so every player reads them in their own language.
		private static NetworkText Msg(string key, params object[] args) => NetworkText.FromKey("Mods.LunaticMovset.TimeControl." + key, args);

		private static NetworkText Event(string name) => NetworkText.FromKey("Mods.LunaticMovset.TimeControl.Events." + name);

		private static readonly Color MessageColor = new Color(150, 210, 255);

		private static NetworkText Perform(TimeAction action)
		{
			switch (action)
			{
				case TimeAction.Dawn:
					Main.SkipToTime(0, true);
					return Msg("Dawn");

				case TimeAction.Noon:
					Main.SkipToTime(27000, true);
					return Msg("Noon");

				case TimeAction.Dusk:
					Main.SkipToTime(0, false);
					return Msg("Dusk");

				case TimeAction.Midnight:
					Main.SkipToTime(16200, false);
					return Msg("Midnight");

				case TimeAction.FreezeTime:
					Frozen = !Frozen;
					return Msg(Frozen ? "TimeFrozen" : "TimeResumed");

				case TimeAction.Rain:
					if (Main.raining)
					{
						Main.StopRain();
						return Msg("RainStops");
					}

					Main.StartRain();
					return Msg("RainStarts");

				case TimeAction.Sandstorm:
					if (Sandstorm.Happening)
					{
						Sandstorm.StopSandstorm();
						return Msg("SandstormEnds");
					}

					Sandstorm.StartSandstorm();
					return Msg("SandstormStarts");

				case TimeAction.SlimeRain:
					if (Main.slimeRain)
					{
						Main.StopSlimeRain(true);
					}
					else
					{
						Main.StartSlimeRain(true);
					}

					return Msg(Main.slimeRain ? "SlimeRainStarts" : "SlimeRainEnds");

				case TimeAction.Wind:
					if (Windy)
					{
						Main.windSpeedTarget = 0f;
						Main.windCounter = 60;
						return Msg("WindCalms");
					}

					// Holding the counter keeps vanilla from rolling a new wind right away.
					Main.windSpeedTarget = Main.rand.NextBool() ? StrongWind : -StrongWind;
					Main.windCounter = WindHoldTicks;
					return Msg("WindBlows");

				case TimeAction.ClearSky:
					Main.StopRain();
					Sandstorm.StopSandstorm();

					if (Main.slimeRain)
					{
						Main.StopSlimeRain(true);
					}

					Main.windSpeedTarget = 0f;
					Main.windCounter = 60;
					return Msg("SkyClears");

				case TimeAction.BloodMoon:
					if (Main.bloodMoon)
					{
						Main.bloodMoon = false;
						return Msg("BloodMoonEnds");
					}

					// A blood moon only exists at night.
					if (Main.dayTime)
					{
						Main.SkipToTime(0, false);
					}

					Main.bloodMoon = true;
					return Msg("BloodMoonRises");

				case TimeAction.Eclipse:
					if (Main.eclipse)
					{
						Main.eclipse = false;
						return Msg("EclipseEnds");
					}

					if (!Main.dayTime)
					{
						Main.SkipToTime(0, true);
					}

					Main.eclipse = true;
					return Msg("EclipseBegins");

				case TimeAction.GoblinArmy:
					return ToggleInvasion(InvasionID.GoblinArmy, "GoblinArmy");

				case TimeAction.Pirates:
					return ToggleInvasion(InvasionID.PirateInvasion, "Pirates");

				case TimeAction.FrostLegion:
					return ToggleInvasion(InvasionID.SnowLegion, "FrostLegion");

				case TimeAction.Martians:
					return ToggleInvasion(InvasionID.MartianMadness, "Martians");

				case TimeAction.PumpkinMoon:
					return ToggleMoonEvent(Main.pumpkinMoon, Main.startPumpkinMoon, "PumpkinMoon");

				case TimeAction.FrostMoon:
					return ToggleMoonEvent(Main.snowMoon, Main.startSnowMoon, "FrostMoon");

				case TimeAction.Party:
					BirthdayParty.ToggleManualParty();
					return Msg(BirthdayParty.ManualParty ? "PartyStarts" : "PartyEnds");

				case TimeAction.StopEvents:
					StopEvents();
					return Msg("StopEvents");
			}

			return NetworkText.Empty;
		}

		private static NetworkText ToggleInvasion(int type, string name)
		{
			if (InvasionActive(type))
			{
				StopInvasion();
				return Msg("EventRetreats", Event(name));
			}

			StopInvasion();
			Main.invasionDelay = 0;
			Main.StartInvasion(type);

			// Vanilla refuses to start an invasion until someone has at least 200 max life.
			return Main.invasionType == type ? Msg("EventApproaches", Event(name)) : Msg("EventNeedsLife", Event(name));
		}

		private static NetworkText ToggleMoonEvent(bool active, Action start, string name)
		{
			if (active)
			{
				Main.stopMoonEvent();
				return Msg("EventEnds", Event(name));
			}

			if (Main.pumpkinMoon || Main.snowMoon)
			{
				Main.stopMoonEvent();
			}

			// The moon events only run at night.
			if (Main.dayTime)
			{
				Main.SkipToTime(0, false);
			}

			start();
			return Msg("EventRising", Event(name));
		}

		private static void StopInvasion()
		{
			Main.invasionType = InvasionID.None;
			Main.invasionSize = 0;
		}

		private static void StopEvents()
		{
			Main.bloodMoon = false;
			Main.eclipse = false;

			if (Main.pumpkinMoon || Main.snowMoon)
			{
				Main.stopMoonEvent();
			}

			StopInvasion();

			if (BirthdayParty.ManualParty)
			{
				BirthdayParty.ToggleManualParty();
			}

			if (Main.slimeRain)
			{
				Main.StopSlimeRain(true);
			}
		}

		public override void ModifyTimeRate(ref double timeRate, ref double tileUpdateRate, ref double eventUpdateRate)
		{
			if (Frozen)
			{
				timeRate = 0;
			}
		}

		public override void OnWorldLoad()
		{
			Frozen = false;
		}

		public override void OnWorldUnload()
		{
			Frozen = false;
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(Frozen);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Frozen = reader.ReadBoolean();
		}
	}
}
