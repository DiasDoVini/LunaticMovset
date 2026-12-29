using System;
using System.Collections.Generic;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace LunaticMovset.Common
{
	// A radial menu for the time control. G opens it at the middle of the screen; the left
	// button picks a category or option, the right button steps back, and G or Escape
	// closes it.
	public class TimeWheelSystem : ModSystem
	{
		private const Keys ToggleKey = Keys.G;
		private const float BaseRadius = 150f;
		private const float SlotSpacing = 8f;
		private const float InnerDeadZone = 45f;
		private const float SlotSize = 54f;
		private const float IconSize = 32f;
		private const float HoverScale = 1.25f;

		private static readonly Color ActiveColor = new Color(120, 255, 170);
		private static readonly Color AccentColor = new Color(120, 200, 255);

		private sealed class Option
		{
			public LocalizedText Label;
			public int Icon;
			public Action Invoke;
			public Option[] Children;
			public Func<bool> IsActive;

			// What the centre text says for a toggle in each state.
			public LocalizedText ActiveHint = T("ActiveHint");
			public LocalizedText IdleHint = T("IdleHint");
		}

		private static Option[] root;
		private static Option[] current;
		private static LocalizedText currentTitle;
		private static int hovered = -1;
		private static bool wasToggleKey;
		private static float openTime;
		private static bool wasMouseLeft;
		private static bool wasMouseRight;
		private static Action pendingAction;

		public static bool IsOpen => current != null;

		public override void Load()
		{
			if (Main.dedServ)
			{
				return;
			}

			Option[] time =
			{
				Pick(T("Dawn"), ItemID.Sundial, TimeAction.Dawn),
				Pick(T("Noon"), ItemID.SunStone, TimeAction.Noon),
				Pick(T("Dusk"), ItemID.Moondial, TimeAction.Dusk),
				Pick(T("Midnight"), ItemID.MoonStone, TimeAction.Midnight),
				Pick(T("FreezeTime"), ItemID.Stopwatch, TimeAction.FreezeTime, () => TimeControlSystem.Frozen),
			};

			Option[] weather =
			{
				Pick(T("Rain"), ItemID.Umbrella, TimeAction.Rain, () => Main.raining),
				Pick(T("Sandstorm"), ItemID.SandstorminaBottle, TimeAction.Sandstorm, () => Sandstorm.Happening),
				Pick(T("SlimeRain"), ItemID.SlimeCrown, TimeAction.SlimeRain, () => Main.slimeRain),
				Pick(T("Wind"), ItemID.KiteBlue, TimeAction.Wind, () => TimeControlSystem.Windy),
				Pick(T("ClearSky"), ItemID.WeatherRadio, TimeAction.ClearSky),
			};

			Option[] events =
			{
				Pick(T("BloodMoon"), ItemID.BloodMoonStarter, TimeAction.BloodMoon, () => Main.bloodMoon),
				Pick(T("Eclipse"), ItemID.SolarTablet, TimeAction.Eclipse, () => Main.eclipse),
				Pick(T("GoblinArmy"), ItemID.GoblinBattleStandard, TimeAction.GoblinArmy, () => TimeControlSystem.InvasionActive(InvasionID.GoblinArmy)),
				Pick(T("Pirates"), ItemID.PirateMap, TimeAction.Pirates, () => TimeControlSystem.InvasionActive(InvasionID.PirateInvasion)),
				Pick(T("FrostLegion"), ItemID.SnowGlobe, TimeAction.FrostLegion, () => TimeControlSystem.InvasionActive(InvasionID.SnowLegion)),
				Pick(T("Martians"), ItemID.MartianConduitPlating, TimeAction.Martians, () => TimeControlSystem.InvasionActive(InvasionID.MartianMadness)),
				Pick(T("PumpkinMoon"), ItemID.PumpkinMoonMedallion, TimeAction.PumpkinMoon, () => Main.pumpkinMoon),
				Pick(T("FrostMoon"), ItemID.NaughtyPresent, TimeAction.FrostMoon, () => Main.snowMoon),
				Pick(T("Party"), ItemID.PartyPresent, TimeAction.Party, () => BirthdayParty.ManualParty),
			};

			Option[] bosses = new Option[BossSummoner.Bosses.Length];

			for (int i = 0; i < bosses.Length; i++)
			{
				int index = i;
				BossSummoner.Boss boss = BossSummoner.Bosses[i];

				bosses[i] = new Option
				{
					Label = Language.GetText(boss.NameKey),
					Icon = boss.Icon,
					Invoke = () => BossSummoner.Request(index),
					IsActive = () => NPC.AnyNPCs(boss.Types[0]),
					ActiveHint = T("BossPresent"),
					IdleHint = T("BossSummon"),
				};
			}

			root = new[]
			{
				Group(T("GroupTime"), ItemID.Sundial, time),
				Group(T("GroupWeather"), ItemID.Umbrella, weather),
				Group(T("GroupEvents"), ItemID.BloodMoonStarter, events),
				Group(T("GroupBosses"), ItemID.SuspiciousLookingEye, bosses),
				Pick(T("StopEvents"), ItemID.CalmingPotion, TimeAction.StopEvents),
			};
		}

		public override void Unload()
		{
			root = null;
			current = null;
		}

		private static LocalizedText T(string key) => Language.GetText("Mods.LunaticMovset.TimeWheel." + key);

		private static Option Pick(LocalizedText label, int icon, TimeAction action, Func<bool> isActive = null)
		{
			return new Option { Label = label, Icon = icon, Invoke = () => TimeControlSystem.Request(action), IsActive = isActive };
		}

		private static Option Group(LocalizedText label, int icon, Option[] children)
		{
			return new Option { Label = label, Icon = icon, Children = children };
		}

		private static void Open(Option[] options, LocalizedText title)
		{
			current = options;
			currentTitle = title;
			hovered = -1;
			openTime = 0f;

			// A button already held when the menu opens must not count as a click on it.
			wasMouseLeft = Main.mouseLeft;
			wasMouseRight = Main.mouseRight;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		private static void Close()
		{
			current = null;
			hovered = -1;
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void OnWorldUnload()
		{
			current = null;
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (root == null || Main.gameMenu)
			{
				return;
			}

			Player player = Main.LocalPlayer;
			bool allowed = player.active && !player.dead && player.GetModPlayer<LunaticFormPlayer>().Transformed;

			bool keyDown = Main.keyState.IsKeyDown(ToggleKey) && !Main.drawingPlayerChat && !Main.editSign && !Main.editChest;
			bool pressed = keyDown && !wasToggleKey;
			wasToggleKey = keyDown;

			if (!allowed)
			{
				current = null;
				return;
			}

			// The pick is made while drawing; the world change itself waits for the update.
			if (pendingAction != null)
			{
				pendingAction();
				pendingAction = null;
			}

			if (pressed)
			{
				if (IsOpen)
				{
					Close();
				}
				else
				{
					Open(root, T("Title"));
				}

				return;
			}

			if (IsOpen && Main.keyState.IsKeyDown(Keys.Escape))
			{
				Close();
			}
		}

		// Runs inside the unscaled interface layer, where the mouse coordinates are in the
		// same raw screen space the wheel is drawn in. During UpdateUI they are scaled by the
		// UI scale instead, so hover tests there miss whenever it isn't 100%. The clicks are
		// tracked here too, since the vanilla release flags may already be consumed.
		private static void HandlePointer()
		{
			hovered = FindHovered();

			bool leftPressed = Main.mouseLeft && !wasMouseLeft;
			bool rightPressed = Main.mouseRight && !wasMouseRight;
			wasMouseLeft = Main.mouseLeft;
			wasMouseRight = Main.mouseRight;

			if (leftPressed && hovered >= 0)
			{
				Select(current[hovered]);
				return;
			}

			if (rightPressed)
			{
				if (current == root)
				{
					Close();
				}
				else
				{
					Open(root, T("Title"));
				}
			}
		}

		private static void Select(Option option)
		{
			if (option.Children != null)
			{
				Open(option.Children, option.Label);
				return;
			}

			pendingAction = option.Invoke;
			current = null;
			hovered = -1;
		}

		private static Vector2 Center => new Vector2(Main.screenWidth, Main.screenHeight) / 2f;

		// The ring widens when a menu has more slots than fit around the base radius.
		private static float Radius => Math.Max(BaseRadius, current.Length * (SlotSize + SlotSpacing) / MathHelper.TwoPi);

		private static float OuterReach => Radius + 60f;

		private static Vector2 SlotPosition(int index, int count)
		{
			float angle = -MathHelper.PiOver2 + MathHelper.TwoPi * index / count;
			return Center + angle.ToRotationVector2() * Radius;
		}

		private static int FindHovered()
		{
			Vector2 offset = new Vector2(Main.mouseX, Main.mouseY) - Center;
			float distance = offset.Length();

			if (distance < InnerDeadZone || distance > OuterReach)
			{
				return -1;
			}

			// Sectors are centred on each slot, starting from the top and going clockwise.
			int count = current.Length;
			float angle = (float)Math.Atan2(offset.Y, offset.X) + MathHelper.PiOver2;
			float sector = MathHelper.TwoPi / count;
			float wrapped = MathHelper.WrapAngle(angle + sector / 2f);

			if (wrapped < 0f)
			{
				wrapped += MathHelper.TwoPi;
			}

			return (int)(wrapped / sector) % count;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");

			if (index < 0)
			{
				return;
			}

			layers.Insert(index, new LegacyGameInterfaceLayer("LunaticMovset: Time Wheel", () =>
			{
				if (IsOpen)
				{
					// Keeps clicks on the wheel from also using the held item.
					Main.LocalPlayer.mouseInterface = true;
					HandlePointer();
				}

				// Handling the pointer may have closed the menu.
				if (IsOpen)
				{
					openTime += 1f;
					DrawWheel(Main.spriteBatch);
				}

				return true;
			}, InterfaceScaleType.None));
		}

		private void DrawWheel(SpriteBatch spriteBatch)
		{
			float grow = MathHelper.Clamp(openTime / 8f, 0f, 1f);
			float ease = 1f - (1f - grow) * (1f - grow);
			Vector2 center = Center;

			// Dark backdrop with a slowly turning seal behind the slots.
			DrawBubble(spriteBatch, center, Color.Black * (0.55f * ease), (OuterReach * 2f + 20f) * ease);
			float sealDiameter = (Radius * 2f + SlotSize) * ease;
			float sealScale = ProceduralTextures.ScaleFor(sealDiameter);
			float spin = Main.GlobalTimeWrappedHourly * 0.3f;
			spriteBatch.Draw(ProceduralTextures.PhotonRing, center, null, Color.White * (0.55f * ease), 0f, ProceduralTextures.Origin, sealScale, SpriteEffects.None, 0f);
			spriteBatch.Draw(ProceduralTextures.Star, center, null, ProceduralTextures.Additive(Color.White) * (0.3f * ease), spin, ProceduralTextures.Origin, sealScale, SpriteEffects.None, 0f);
			spriteBatch.Draw(ProceduralTextures.Star, center, null, ProceduralTextures.Additive(Color.White) * (0.3f * ease), -spin + MathHelper.PiOver4, ProceduralTextures.Origin, sealScale, SpriteEffects.None, 0f);

			int count = current.Length;

			for (int i = 0; i < count; i++)
			{
				Option option = current[i];
				bool isHovered = i == hovered;
				bool active = option.IsActive?.Invoke() ?? false;
				Vector2 position = Vector2.Lerp(center, SlotPosition(i, count), ease);
				float scale = isHovered ? HoverScale : 1f;

				Color back = active ? ActiveColor : (isHovered ? AccentColor : new Color(40, 50, 90));
				DrawBubble(spriteBatch, position, back * (isHovered ? 0.95f : 0.7f), SlotSize * scale);
				DrawItemIcon(spriteBatch, option.Icon, position, IconSize * scale);
			}

			DrawCenterText(spriteBatch, center);
		}

		private void DrawCenterText(SpriteBatch spriteBatch, Vector2 center)
		{
			string title = currentTitle.Value;
			string detail = T(current == root ? "HintRoot" : "HintSub").Value;
			Color color = Color.White;

			if (hovered >= 0)
			{
				Option option = current[hovered];
				title = option.Label.Value;

				if (option.Children != null)
				{
					detail = T("OpenCategory").Value;
				}
				else if (option.IsActive != null)
				{
					bool active = option.IsActive();
					detail = (active ? option.ActiveHint : option.IdleHint).Value;
					color = active ? ActiveColor : Color.White;
				}
				else
				{
					detail = T("ClickToUse").Value;
				}
			}

			Utils.DrawBorderString(spriteBatch, title, center + new Vector2(0f, -10f), color, 1f, 0.5f, 0.5f);
			Utils.DrawBorderString(spriteBatch, detail, center + new Vector2(0f, 14f), Color.LightGray, 0.7f, 0.5f, 0.5f);
		}

		private void DrawBubble(SpriteBatch spriteBatch, Vector2 position, Color color, float diameter)
		{
			spriteBatch.Draw(ProceduralTextures.Disc, position, null, color, 0f, ProceduralTextures.Origin, ProceduralTextures.ScaleFor(diameter), SpriteEffects.None, 0f);
		}

		private static void DrawItemIcon(SpriteBatch spriteBatch, int itemType, Vector2 position, float size)
		{
			Main.instance.LoadItem(itemType);
			Texture2D texture = TextureAssets.Item[itemType].Value;
			Rectangle frame = Main.itemAnimations[itemType]?.GetFrame(texture) ?? texture.Frame();
			float scale = size / Math.Max(frame.Width, frame.Height);

			spriteBatch.Draw(texture, position, frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}
	}
}
