using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// Draws the elemental forms: the cultist's frames with the robe recoloured for each
	// element (Content/Elements/Players/<Element>Body.png), tilting with the flight and
	// smearing afterimages at speed.
	public class ElementalBodyLayer : PlayerDrawLayer
	{
		private const float TiltPerSpeed = 0.035f;
		private const float MaxTilt = 0.22f;
		private const float TrailMinSpeed = 4f;
		private const float TrailMaxSpeed = 14f;
		private const int TrailCopies = 4;
		private const float SelectorRadius = 62f;
		private const float TrailSpacing = 0.18f;

		// Per layer instance, so a mod reload starts from fresh assets.
		private readonly Dictionary<Element, Asset<Texture2D>> sheets = new();

		public override Position GetDefaultPosition()
		{
			return PlayerDrawLayers.AfterLastVanillaLayer;
		}

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			return drawInfo.drawPlayer.GetModPlayer<ElementalFormPlayer>().Active;
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			if (drawInfo.shadow != 0f)
			{
				return;
			}

			Player player = drawInfo.drawPlayer;
			ElementalFormPlayer form = player.GetModPlayer<ElementalFormPlayer>();
			Texture2D texture = Sheet(form.Form);

			int frameHeight = texture.Height / ElementalFormPlayer.BodyFrameCount;
			Rectangle source = new Rectangle(0, form.BodyFrame * frameHeight, texture.Width, frameHeight);
			Vector2 origin = new Vector2(source.Width / 2f, source.Height);
			Vector2 position = drawInfo.Position - Main.screenPosition + new Vector2(player.width / 2f, player.height);
			position = new Vector2((int)position.X, (int)position.Y);

			// Source art faces left, so the flip applies when the player faces right.
			SpriteEffects effects = player.direction == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			float rotation = MathHelper.Clamp(player.velocity.X * TiltPerSpeed, -MaxTilt, MaxTilt);

			// Fast movement leaves tinted copies behind along the velocity.
			float speed = player.velocity.Length();

			if (speed > TrailMinSpeed)
			{
				float strength = MathHelper.Clamp((speed - TrailMinSpeed) / (TrailMaxSpeed - TrailMinSpeed), 0f, 1f);
				Color tint = form.Kit.Palette.Hot;

				for (int i = TrailCopies; i >= 1; i--)
				{
					Vector2 offset = -player.velocity * (i * TrailSpacing * 4f);
					float fade = (1f - i / (float)(TrailCopies + 1)) * strength * 0.45f;
					drawInfo.DrawDataCache.Add(new DrawData(texture, position + offset, source, tint * (fade * form.BodyAlpha), rotation, origin, 1f, effects, 0f));
				}
			}

			drawInfo.DrawDataCache.Add(new DrawData(texture, position, source, Color.White * form.BodyAlpha, rotation, origin, 1f, effects, 0f));

			if (form.SelectorTimer > 0)
			{
				DrawSelector(ref drawInfo, form, position - new Vector2(0f, player.height / 2f));
			}
		}

		// After a cycle switch: every form in the cycle as orbs circling the body, the chosen
		// one large and ringed, fading out as the timer runs down.
		private static void DrawSelector(ref PlayerDrawSet drawInfo, ElementalFormPlayer form, Vector2 center)
		{
			int cycle = FormCycles.CycleOf(form.Form);
			Element[] all = cycle >= 0 ? FormCycles.Lists[cycle] : ElementKits.Mages;
			float fade = MathHelper.Clamp(form.SelectorTimer / 30f, 0f, 1f);
			int chosen = System.Array.IndexOf(all, form.Form);

			// The ring turns so the chosen mage sits on top.
			float turn = -MathHelper.PiOver2 - MathHelper.TwoPi * chosen / all.Length;
			Texture2D glow = Common.ProceduralTextures.Glow;
			Texture2D ring = Common.ProceduralTextures.PhotonRing;
			Vector2 origin = Common.ProceduralTextures.Origin;

			for (int i = 0; i < all.Length; i++)
			{
				ElementPalette palette = ElementPalette.Of(all[i]);
				float angle = turn + MathHelper.TwoPi * i / all.Length;
				Vector2 at = center + angle.ToRotationVector2() * SelectorRadius;
				bool selected = i == chosen;
				float size = selected ? 34f : 18f;

				AddGlow(ref drawInfo, glow, at, palette.Hot * (fade * (selected ? 1f : 0.6f)), size * 1.8f, origin);
				AddGlow(ref drawInfo, glow, at, palette.Core * fade, size * 0.6f, origin);

				if (selected)
				{
					AddGlow(ref drawInfo, ring, at, palette.Core * fade, size * 1.4f, origin);
				}
			}

			AddGlow(ref drawInfo, ring, center, form.Kit.Palette.Hot * (fade * 0.5f), SelectorRadius * 2f, origin);
		}

		private static void AddGlow(ref PlayerDrawSet drawInfo, Texture2D texture, Vector2 position, Color color, float diameter, Vector2 origin)
		{
			float scale = Common.ProceduralTextures.ScaleFor(diameter);
			drawInfo.DrawDataCache.Add(new DrawData(texture, position, null, Common.ProceduralTextures.Additive(color), 0f, origin, scale, SpriteEffects.None, 0f));
		}

		private Texture2D Sheet(Element element)
		{
			if (!sheets.TryGetValue(element, out Asset<Texture2D> asset))
			{
				asset = ModContent.Request<Texture2D>($"LunaticMovset/Content/Elements/Players/{element}Body", AssetRequestMode.ImmediateLoad);
				sheets[element] = asset;
			}

			return asset.Value;
		}
	}
}
