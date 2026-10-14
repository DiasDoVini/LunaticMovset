using System;
using System.Collections.Generic;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Items
{
	// A tome for one spell of one form: the null cultist's grimoire takes these, one per
	// key, and casts whatever it is given (see NullLoadout). There is one for every slot of
	// every form, written into the mod at load by SpellTomeLoader.
	//
	// The tome itself casts nothing: it is the page a spell is written on.
	public class SpellTome : ModItem
	{
		private readonly Element element;
		private readonly int slot;
		private readonly int variant;

		public SpellTome()
		{
		}

		public SpellTome(Element element, int slot, int variant = 0)
		{
			this.element = element;
			this.slot = slot;
			this.variant = variant;
		}

		public SpellRef Spell => new(element, slot, variant);

		public ElementPalette Palette => ElementPalette.Of(element);

		// Every tome is its own item type, so each needs its own stable name.
		public override string Name => variant > 0 ? $"Tome{element}{slot}v{variant}" : $"Tome{element}{slot}";

		// What kind of spell is written here. Every kit is laid out the same way, so the slot
		// tells us: Ctrl digs, summons and plants a sentry, and Alt empowers, mends and wards.
		public enum Kind
		{
			Attack,
			Mining,
			Summon,
			Sentry,
			Buff,
			Mending,
			Ward,
			Dash,
			Supreme,
		}

		public Kind Category
		{
			get
			{
				if (slot == SpellSlots.Ultimate)
				{
					return Kind.Supreme;
				}

				if (slot == SpellSlots.Movement)
				{
					return Kind.Dash;
				}

				// The lunatic cultist keeps his own order: barrier, renewal, frenzy.
				if (element == Element.Cosmic && slot >= 9)
				{
					return slot switch
					{
						9 => Kind.Ward,
						10 => Kind.Mending,
						_ => Kind.Buff,
					};
				}

				// A few attacks outside the digging slot unmake terrain as well.
				if (slot == 6 || (element == Element.Void && slot == 4) || (element == Element.Cosmic && slot == 4 && variant == 5))
				{
					return Kind.Mining;
				}

				return slot switch
				{
					7 => Kind.Summon,
					8 => Kind.Sentry,
					9 => Kind.Buff,
					10 => Kind.Mending,
					11 => Kind.Ward,
					_ => Kind.Attack,
				};
			}
		}

		// Each kind is written on its own thing, so a grimoire can be read at a glance: a
		// tome for an attack, a drill for the spells that eat terrain, a staff for summons,
		// a rod for sentries, a flask for a buff, a shield for a ward, boots for the dash and
		// a great staff for a supreme spell.
		public override string Texture => $"Terraria/Images/Item_{Cover}";

		private int Cover => Category switch
		{
			Kind.Supreme => ItemID.DiamondStaff,
			Kind.Dash => ItemID.HermesBoots,
			Kind.Mining => ItemID.Drax,
			Kind.Summon => ItemID.OpticStaff,
			Kind.Sentry => ItemID.DD2LightningAuraT1Popper,
			Kind.Buff => ItemID.WrathPotion,
			Kind.Mending => ItemID.RestorationPotion,
			Kind.Ward => ItemID.CobaltShield,
			_ => ItemID.SpellTome,
		};

		private bool Supreme => slot == SpellSlots.Ultimate;

		// The Lunatic Cultist's own pages are forbidden: they are painted with the night sky
		// instead of a plain colour.
		private bool Forbidden => element == Element.Cosmic;

		protected override bool CloneNewInstances => true;

		public string SpellName => Text("Name", $"{element} {slot}");

		public string SpellDescription => Text("Desc", string.Empty);

		// The form's own name, as the mask uses it.
		public string FormName => Language.GetTextValue($"Mods.LunaticMovset.Mages.{element}.Name");

		private string Text(string part, string fallback)
		{
			string name = variant > 0 ? $"{element}{slot}v{variant}" : $"{element}{slot}";
			string key = $"Mods.LunaticMovset.Spells.{name}.{part}";
			string value = Language.GetTextValue(key);
			return value == key ? fallback : value;
		}

		public override void SetDefaults()
		{
			(Item.width, Item.height) = Category switch
			{
				Kind.Supreme => (36, 36),
				Kind.Dash => (24, 22),
				Kind.Mining => (32, 32),
				Kind.Summon => (34, 34),
				Kind.Sentry => (28, 30),
				Kind.Buff or Kind.Mending => (22, 30),
				Kind.Ward => (26, 28),
				_ => (28, 30),
			};
			Item.maxStack = 1;
			Item.value = Item.sellPrice(silver: 20);
			Item.rare = Forbidden ? ItemRarityID.Cyan : Category switch
			{
				Kind.Supreme => ItemRarityID.Red,
				Kind.Dash => ItemRarityID.Lime,
				Kind.Mining => ItemRarityID.Orange,
				Kind.Summon or Kind.Sentry => ItemRarityID.Yellow,
				Kind.Buff or Kind.Mending or Kind.Ward => ItemRarityID.Green,
				_ => ItemRarityID.LightPurple,
			};
			Item.SetNameOverride(SpellName);

			// Read straight from the book, the spell costs nothing but its own cooldown for now.
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.useTime = 18;
			Item.useAnimation = 18;
			Item.autoReuse = true;
			Item.noMelee = true;
			Item.DamageType = DamageClass.Magic;
			Item.UseSound = SoundID.Item8;
		}

		// Out of an elemental form, the tome itself casts the spell. Inside one, the buttons
		// belong to the form, so the book stays shut.
		public override bool CanUseItem(Player player)
		{
			return Spell.Valid && !player.GetModPlayer<ElementalFormPlayer>().Active && !player.GetModPlayer<Players.LunaticFormPlayer>().Transformed;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer)
			{
				return true;
			}

			BorrowedSpell.Cast(player.GetModPlayer<ElementalFormPlayer>(), Spell, slot, true, true);
			return true;
		}

		// Channelled spells watch the key they were cast from, so while the book is held the
		// form is told which key that is and whether it is still down.
		public override void HoldItem(Player player)
		{
			ElementalFormPlayer form = player.GetModPlayer<ElementalFormPlayer>();

			if (form.Active)
			{
				return;
			}

			form.TomeSlot = slot;
			form.TomeHeld = player.controlUseItem;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			ElementPalette palette = Palette;
			int index = tooltips.FindIndex(line => line.Name == "ItemName");
			index = index < 0 ? 0 : index + 1;

			tooltips.Insert(index, new TooltipLine(Mod, "SpellForm", Language.GetTextValue("Mods.LunaticMovset.Grimoire.TomeOf", FormName)) { OverrideColor = palette.Hot });
			tooltips.Insert(index + 1, new TooltipLine(Mod, "SpellKey", Language.GetTextValue("Mods.LunaticMovset.Grimoire.SlotName" + slot)) { OverrideColor = palette.Cool });

			if (SpellDescription.Length > 0)
			{
				tooltips.Insert(index + 2, new TooltipLine(Mod, "SpellDesc", SpellDescription));
			}

			tooltips.Add(new TooltipLine(Mod, "SpellUse", Language.GetTextValue("Mods.LunaticMovset.Grimoire.TomeUse")));
			tooltips.Insert(index + 2, new TooltipLine(Mod, "SpellKind", Language.GetTextValue("Mods.LunaticMovset.Grimoire.Kind" + Category)) { OverrideColor = palette.Core });

			tooltips.Add(new TooltipLine(Mod, "SpellCast", Language.GetTextValue("Mods.LunaticMovset.Grimoire.TomeCast")));
		}

		// Every tome shares the vanilla tome sprite, coloured for its form so a grimoire
		// full of them can be read at a glance.
		private Color Tint(Color light) => Color.Lerp(light, Palette.Hot, 0.75f);

		public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
		{
			Texture2D texture = TextureAssets.Item[Type].Value;
			Vector2 centre = position + (frame.Size() / 2f - origin) * scale;

			Backdrop(centre, scale);

			if (Forbidden)
			{
				CosmicFill.Begin(ui: true);
				CosmicFill.Draw(texture, position, frame, Color.White, 0f, origin, scale);
				CosmicFill.End(ui: true);
			}
			else
			{
				spriteBatch.Draw(texture, position, frame, Tint(drawColor), 0f, origin, scale, SpriteEffects.None, 0f);
			}

			Overlay(centre, scale);
			return false;
		}

		public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
		{
			Texture2D texture = TextureAssets.Item[Type].Value;
			Vector2 centre = Item.Center - Main.screenPosition;

			Backdrop(centre, scale);

			if (Forbidden)
			{
				CosmicFill.Begin();
				CosmicFill.Draw(texture, centre, null, Color.White, rotation, texture.Size() / 2f, scale);
				CosmicFill.End();
			}
			else
			{
				spriteBatch.Draw(texture, centre, null, Tint(lightColor), rotation, texture.Size() / 2f, scale, SpriteEffects.None, 0f);
			}

			Overlay(centre, scale);
			return false;
		}

		// A tome lying in the world lights the ground around it, and a supreme one throws off
		// sparks of its element.
		public override void Update(ref float gravity, ref float maxFallSpeed)
		{
			ElementPalette palette = Palette;
			Lighting.AddLight(Item.Center, palette.Hot.ToVector3() * (Supreme ? 0.9f : 0.3f));

			if (Supreme && Main.rand.NextBool(8))
			{
				Dust dust = Dust.NewDustPerfect(Item.Center + Main.rand.NextVector2Circular(16f, 12f), DustFor(), Vector2.Zero, 0, Color.White, 1.1f);
				dust.noGravity = true;
			}
		}

		private int DustFor() => Projectiles.ElementProjectile.DustFor(element);

		// Behind the book: a glow in its own colour, and for a supreme spell a magic circle
		// turning slowly under it.
		private void Backdrop(Vector2 centre, float scale)
		{
			ElementPalette palette = Palette;
			float time = Main.GlobalTimeWrappedHourly;
			float pulse = 0.85f + 0.15f * (float)Math.Sin(time * 2.4f);

			if (!Supreme)
			{
				ProceduralTextures.Draw(ProceduralTextures.Glow, centre, ProceduralTextures.Additive(palette.Hot) * 0.35f, 34f * scale);
				return;
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, centre, ProceduralTextures.Additive(palette.Hot) * (0.55f * pulse), 64f * scale);
			ProceduralTextures.Draw(ProceduralTextures.Glow, centre, ProceduralTextures.Additive(palette.Cool) * 0.4f, 96f * scale);
			MagicCircle.Draw(centre, 22f * scale * pulse, palette.Cool, palette.Hot, palette.Core, time * 0.6f, 0.75f, points: 6);
		}

		// On the cover: the sign of the element, and for a supreme spell sparks circling it.
		private void Overlay(Vector2 centre, float scale)
		{
			ElementPalette palette = Palette;
			float time = Main.GlobalTimeWrappedHourly;

			if (Supreme)
			{
				SpellGlyph.Draw(element, centre - new Vector2(0f, 12f * scale), 9f * scale, palette, time);

				for (int i = 0; i < 3; i++)
				{
					float angle = time * 1.6f + MathHelper.TwoPi * i / 3f;
					Vector2 spark = centre + angle.ToRotationVector2() * new Vector2(20f, 14f) * scale;
					ProceduralTextures.Draw(ProceduralTextures.Glow, spark, ProceduralTextures.Additive(palette.Core) * 0.9f, 10f * scale);
				}

				return;
			}

			float bob = slot == SpellSlots.Movement ? (float)Math.Sin(time * 3f) * 1.5f * scale : 0f;
			SpellGlyph.Draw(element, centre + new Vector2(bob, 0f), 6.5f * scale, palette, time);

			// The dash tome is drawn running: streaks trail behind its sign.
			if (slot != SpellSlots.Movement)
			{
				return;
			}

			for (int i = -1; i <= 1; i++)
			{
				Vector2 at = centre + new Vector2(-14f * scale, i * 5f * scale);
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, ProceduralTextures.Additive(palette.Hot) * 0.5f, 16f * scale, 3f * scale, 0f);
			}
		}

		// Written at a bookcase by a mage who carries the form's own mask.
		public override void AddRecipes()
		{
			int mask = FormMasks.MaskOf(element);

			if (mask <= 0)
			{
				return;
			}

			CreateRecipe()
				.AddIngredient(ItemID.Book)
				.AddIngredient(ItemID.FallenStar, 3)
				.AddTile(TileID.Bookcases)
				.AddCondition(SpellTomeLoader.CarriesMask(element, mask))
				.Register();
		}
	}

	// Writes one tome for every slot of every form into the mod.
	public class SpellTomeLoader : ILoadable
	{
		private static readonly Dictionary<Element, Condition> conditions = new();

		public void Load(Mod mod)
		{
			foreach (Element element in ElementKits.All)
			{
				for (int slot = 0; slot < SpellSlots.Total; slot++)
				{
					mod.AddContent(new SpellTome(element, slot));

					// The cultist keeps a tome for each of his worlds, besides the one that
					// leaves the choice to his wheel.
					if (element != Element.Cosmic || slot != CosmicKit.PlanetSlot)
					{
						continue;
					}

					for (int planet = 1; planet <= CosmicKit.Planets; planet++)
					{
						mod.AddContent(new SpellTome(element, slot, planet));
					}
				}
			}
		}

		public void Unload()
		{
			conditions.Clear();
		}

		// The spell can only be copied out of the mask that holds it.
		public static Condition CarriesMask(Element element, int mask)
		{
			if (!conditions.TryGetValue(element, out Condition condition))
			{
				LocalizedText text = Language.GetText("Mods.LunaticMovset.Grimoire.NeedsMask");
				condition = new Condition(text, () => FormMasks.Carries(Main.LocalPlayer, mask));
				conditions[element] = condition;
			}

			return condition;
		}
	}
}
