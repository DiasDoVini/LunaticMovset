using System.Collections.Generic;
using LunaticMovset.Content.Elements.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace LunaticMovset.Content.Elements.UI
{
	// The null cultist's grimoire: a window with one slot for every key of the form, which
	// opens with the inventory while his mask is worn. A spell tome dropped into a slot is
	// the spell that key casts (see NullLoadout and NullKit).
	//
	// The window is dragged by its bar and closed with its cross; the button beside the
	// inventory opens it again.
	public class NullGrimoireUI : ModSystem
	{
		private const int SlotSize = 44;
		private const int Gap = 8;
		private const int Columns = SpellSlots.Buttons;
		private const int Padding = 12;
		private const int BarHeight = 26;
		private const int LabelWidth = 44;
		private const int ButtonSize = 38;
		private const float Margin = 20f;

		private static readonly Color PanelColor = new(28, 22, 48, 235);
		private static readonly Color PanelEdge = new(120, 100, 190, 255);
		private static readonly Color BarColor = new(52, 42, 88, 245);

		private static bool dragging;
		private static Vector2 dragOffset;

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int index = layers.FindIndex(layer => layer.Name == "Vanilla: Inventory");

			if (index < 0)
			{
				return;
			}

			layers.Insert(index + 1, new LegacyGameInterfaceLayer("LunaticMovset: Null Grimoire", () =>
			{
				if (!Visible())
				{
					dragging = false;
					return true;
				}

				NullLoadout grimoire = Main.LocalPlayer.GetModPlayer<NullLoadout>();
				DrawToggle(Main.spriteBatch, grimoire);

				if (grimoire.WindowOpen)
				{
					Draw(Main.spriteBatch, grimoire);
				}

				return true;
			}, InterfaceScaleType.UI));
		}

		// Only with the null cultist's mask actually worn, in an accessory slot.
		private static bool Visible()
		{
			return Main.playerInventory && !Main.LocalPlayer.dead && FormMasks.Equipped(Main.LocalPlayer, FormMasks.MaskOf(Element.Null));
		}

		private static float PanelWidth() => Padding * 2 + LabelWidth + Columns * SlotSize + (Columns - 1) * Gap;

		private static float PanelHeight() => BarHeight + Padding / 2f + (SpellSlots.Stances + 1) * (SlotSize + Gap) + Padding / 2f;

		private static float ScreenWidth => Main.screenWidth / Main.UIScale;

		private static float ScreenHeight => Main.screenHeight / Main.UIScale;

		// Where the window sits: wherever it was dragged to, or against the right edge below
		// the minimap the first time. It is always pulled back onto the screen.
		private static Vector2 Origin(NullLoadout grimoire)
		{
			Vector2 wanted = grimoire.WindowPosition;

			if (wanted == Vector2.Zero)
			{
				wanted = new Vector2(ScreenWidth - PanelWidth() - Margin, MathHelper.Min(260f, ScreenHeight - PanelHeight() - Margin));
			}

			return Clamp(wanted, PanelWidth(), PanelHeight());
		}

		private static Vector2 Clamp(Vector2 position, float width, float height)
		{
			return new Vector2(
				MathHelper.Clamp(position.X, 0f, MathHelper.Max(0f, ScreenWidth - width)),
				MathHelper.Clamp(position.Y, 0f, MathHelper.Max(0f, ScreenHeight - height)));
		}

		// The button that opens the window again, under the coin and ammo slots.
		private static void DrawToggle(SpriteBatch spriteBatch, NullLoadout grimoire)
		{
			int mask = FormMasks.MaskOf(Element.Null);
			Vector2 at = Clamp(new Vector2(ScreenWidth - ButtonSize - Margin, Main.instance.invBottom / Main.UIScale + 10f), ButtonSize, ButtonSize);
			Rectangle area = new((int)at.X, (int)at.Y, ButtonSize, ButtonSize);
			bool hovered = area.Contains(Main.mouseX, Main.mouseY);

			Fill(spriteBatch, area, hovered ? new Color(70, 60, 120, 245) : new Color(40, 34, 70, 235));
			Frame(spriteBatch, area, 1);

			if (mask > 0)
			{
				Main.instance.LoadItem(mask);
				Texture2D texture = TextureAssets.Item[mask].Value;
				float scale = MathHelper.Min(1f, (ButtonSize - 10f) / MathHelper.Max(texture.Width, texture.Height));
				spriteBatch.Draw(texture, area.Center.ToVector2(), null, Color.White, 0f, texture.Size() / 2f, scale, SpriteEffects.None, 0f);
			}

			if (!hovered)
			{
				return;
			}

			Main.LocalPlayer.mouseInterface = true;
			Main.instance.MouseText(Language.GetTextValue("Mods.LunaticMovset.Grimoire.Title"));

			if (Main.mouseLeft && Main.mouseLeftRelease)
			{
				Main.mouseLeftRelease = false;
				grimoire.WindowOpen = !grimoire.WindowOpen;
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		private static void Draw(SpriteBatch spriteBatch, NullLoadout grimoire)
		{
			Vector2 origin = Origin(grimoire);
			Rectangle panel = new((int)origin.X, (int)origin.Y, (int)PanelWidth(), (int)PanelHeight());

			Fill(spriteBatch, panel, PanelColor);
			Frame(spriteBatch, panel, 2);
			DrawBar(spriteBatch, grimoire, origin);

			if (panel.Contains(Main.mouseX, Main.mouseY))
			{
				Main.LocalPlayer.mouseInterface = true;
			}

			for (int stance = 0; stance < SpellSlots.Stances; stance++)
			{
				float y = origin.Y + BarHeight + Padding / 2f + stance * (SlotSize + Gap);
				Utils.DrawBorderString(spriteBatch, StanceName(stance), new Vector2(origin.X + Padding, y + SlotSize / 4f), Color.Lavender, 0.75f);

				for (int button = 0; button < Columns; button++)
				{
					float x = origin.X + Padding + LabelWidth + button * (SlotSize + Gap);
					DrawSlot(spriteBatch, grimoire, SpellSlots.Of(stance, button), new Vector2(x, y));
				}
			}

			// The last row holds the two keys that are not a mouse button.
			float lastY = origin.Y + BarHeight + Padding / 2f + SpellSlots.Stances * (SlotSize + Gap);
			Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.LunaticMovset.Grimoire.Keys"), new Vector2(origin.X + Padding, lastY + SlotSize / 4f), Color.Lavender, 0.75f);
			DrawSlot(spriteBatch, grimoire, SpellSlots.Movement, new Vector2(origin.X + Padding + LabelWidth, lastY));
			DrawSlot(spriteBatch, grimoire, SpellSlots.Ultimate, new Vector2(origin.X + Padding + LabelWidth + SlotSize + Gap, lastY));
		}

		// The bar the window is dragged by, with the cross that closes it.
		private static void DrawBar(SpriteBatch spriteBatch, NullLoadout grimoire, Vector2 origin)
		{
			Rectangle bar = new((int)origin.X + 2, (int)origin.Y + 2, (int)PanelWidth() - 4, BarHeight - 2);
			Rectangle close = new(bar.Right - BarHeight + 4, bar.Y + 2, BarHeight - 8, BarHeight - 8);
			bool overClose = close.Contains(Main.mouseX, Main.mouseY);

			Fill(spriteBatch, bar, BarColor);
			Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.LunaticMovset.Grimoire.Title"), new Vector2(bar.X + 8f, bar.Y + 3f), Color.White, 0.85f);
			Fill(spriteBatch, close, overClose ? new Color(170, 60, 80, 245) : new Color(70, 58, 110, 245));
			Utils.DrawBorderString(spriteBatch, "X", new Vector2(close.X + 4f, close.Y - 1f), Color.White, 0.8f);

			if (overClose)
			{
				Main.LocalPlayer.mouseInterface = true;

				if (Main.mouseLeft && Main.mouseLeftRelease)
				{
					Main.mouseLeftRelease = false;
					grimoire.WindowOpen = false;
					dragging = false;
					SoundEngine.PlaySound(SoundID.MenuClose);
				}

				return;
			}

			if (dragging)
			{
				grimoire.WindowPosition = Clamp(new Vector2(Main.mouseX, Main.mouseY) - dragOffset, PanelWidth(), PanelHeight());
				Main.LocalPlayer.mouseInterface = true;

				if (!Main.mouseLeft)
				{
					dragging = false;
				}

				return;
			}

			if (bar.Contains(Main.mouseX, Main.mouseY))
			{
				Main.LocalPlayer.mouseInterface = true;

				if (Main.mouseLeft && Main.mouseLeftRelease)
				{
					Main.mouseLeftRelease = false;
					dragging = true;
					dragOffset = new Vector2(Main.mouseX, Main.mouseY) - origin;
				}
			}
		}

		private static void Fill(SpriteBatch spriteBatch, Rectangle area, Color color)
		{
			spriteBatch.Draw(TextureAssets.MagicPixel.Value, area, color);
		}

		private static void Frame(SpriteBatch spriteBatch, Rectangle area, int thickness)
		{
			Fill(spriteBatch, new Rectangle(area.X, area.Y, area.Width, thickness), PanelEdge);
			Fill(spriteBatch, new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), PanelEdge);
			Fill(spriteBatch, new Rectangle(area.X, area.Y, thickness, area.Height), PanelEdge);
			Fill(spriteBatch, new Rectangle(area.Right - thickness, area.Y, thickness, area.Height), PanelEdge);
		}

		private static void DrawSlot(SpriteBatch spriteBatch, NullLoadout grimoire, int slot, Vector2 position)
		{
			Item item = grimoire.Slots[slot];
			Rectangle area = new((int)position.X, (int)position.Y, SlotSize, SlotSize);
			bool hovered = !dragging && area.Contains(Main.mouseX, Main.mouseY);
			bool fits = grimoire.Fits(Main.mouseItem, slot);

			// The slot is lit when what is held would fit it, and reddened when it would not.
			Color back = new(40, 34, 70, 230);

			if (hovered)
			{
				back = fits ? new Color(70, 60, 120, 240) : new Color(90, 40, 50, 240);
			}

			Fill(spriteBatch, area, back);
			Frame(spriteBatch, area, 1);

			if (!item.IsAir)
			{
				DrawItem(spriteBatch, item, area);
			}
			else
			{
				Utils.DrawBorderString(spriteBatch, ButtonName(slot), position + new Vector2(6f, SlotSize / 2f - 8f), new Color(150, 140, 190), 0.7f);
			}

			if (!hovered)
			{
				return;
			}

			Main.LocalPlayer.mouseInterface = true;
			Hover(grimoire, slot, item, fits);
		}

		private static void DrawItem(SpriteBatch spriteBatch, Item item, Rectangle area)
		{
			Main.instance.LoadItem(item.type);
			Texture2D texture = TextureAssets.Item[item.type].Value;
			Rectangle frame = Main.itemAnimations[item.type]?.GetFrame(texture) ?? texture.Frame();
			float scale = MathHelper.Min(1f, MathHelper.Min((SlotSize - 10f) / frame.Width, (SlotSize - 10f) / frame.Height));
			Color tint = item.ModItem is SpellTome tome ? Color.Lerp(Color.White, tome.Palette.Hot, 0.75f) : Color.White;
			spriteBatch.Draw(texture, area.Center.ToVector2(), frame, tint, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		// Swapping what the cursor holds with what the slot holds, as any item slot does.
		private static void Hover(NullLoadout grimoire, int slot, Item item, bool fits)
		{
			if (!item.IsAir)
			{
				Main.HoverItem = item.Clone();
				Main.hoverItemName = item.Name;
			}
			else if (Main.mouseItem.IsAir)
			{
				Main.instance.MouseText(Language.GetTextValue("Mods.LunaticMovset.Grimoire.SlotName" + slot));
			}

			if (!Main.mouseLeft || !Main.mouseLeftRelease)
			{
				return;
			}

			if (!fits)
			{
				// A tome only fits the key it was written for.
				if (!Main.mouseItem.IsAir)
				{
					SoundEngine.PlaySound(SoundID.MenuTick);
				}

				return;
			}

			Main.mouseLeftRelease = false;
			(grimoire.Slots[slot], Main.mouseItem) = (Main.mouseItem, grimoire.Slots[slot]);
			SoundEngine.PlaySound(SoundID.Grab);
			Recipe.FindRecipes();
		}

		private static string StanceName(int stance) => Language.GetTextValue("Mods.LunaticMovset.Grimoire.Stance" + stance);

		private static string ButtonName(int slot)
		{
			if (slot == SpellSlots.Movement)
			{
				return Language.GetTextValue("Mods.LunaticMovset.Grimoire.Move");
			}

			if (slot == SpellSlots.Ultimate)
			{
				return Language.GetTextValue("Mods.LunaticMovset.Grimoire.Ultimate");
			}

			return Language.GetTextValue("Mods.LunaticMovset.Grimoire.Button" + SpellSlots.ButtonOf(slot));
		}
	}
}
