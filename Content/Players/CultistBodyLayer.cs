using LunaticMovset.Common;
using LunaticMovset.Content.Buffs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Players
{
	public class CultistBodyLayer : PlayerDrawLayer
	{
		private const int TrailSpacing = 4;

		private const float TiltPerSpeed = 0.035f;
		private const float MaxTilt = 0.22f;
		private const float TrailMinSpeed = 2.2f;
		private const float TrailMaxSpeed = 7f;
		private const float TrailOpacity = 0.4f;

		private Asset<Texture2D> texture;

		public override Position GetDefaultPosition()
		{
			return PlayerDrawLayers.AfterLastVanillaLayer;
		}

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			LunaticFormPlayer modPlayer = drawInfo.drawPlayer.GetModPlayer<LunaticFormPlayer>();

			// While the supernova burns the cultist has become the star itself.
			return modPlayer.Transformed && !modPlayer.CastingSupernova;
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			if (drawInfo.shadow != 0f)
			{
				return;
			}

			texture ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Players/CultistBodyLayer", AssetRequestMode.ImmediateLoad);

			Player player = drawInfo.drawPlayer;
			int bodyFrame = player.GetModPlayer<LunaticFormPlayer>().BodyFrame;
			int frameHeight = texture.Height() / LunaticFormPlayer.BodyFrameCount;
			Rectangle sourceRect = new Rectangle(0, bodyFrame * frameHeight, texture.Width(), frameHeight);
			Vector2 origin = new Vector2(sourceRect.Width / 2f, sourceRect.Height);
			Vector2 position = drawInfo.Position - Main.screenPosition + new Vector2(player.width / 2f, player.height);
			position = new Vector2((int)position.X, (int)position.Y);
			// Source art faces left, so the flip applies when the player faces right.
			SpriteEffects effects = player.direction == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			float rotation = MathHelper.Clamp(player.velocity.X * TiltPerSpeed, -MaxTilt, MaxTilt);

			DrawAfterimages(ref drawInfo, player, texture.Value, sourceRect, origin, rotation, effects);

			var data = new DrawData(texture.Value, position, sourceRect, Color.White, rotation, origin, 1f, effects, 0f);
			data.shader = CosmicRobe.ShaderId;
			drawInfo.DrawDataCache.Add(data);
		}

		// Draws the cultist's current frame outside the player draw pass, for overlays that
		// must sit on top of screen filters. Expects a batch using the game's view matrix.
		public static void DrawOverlay(SpriteBatch spriteBatch, Player player)
		{
			Texture2D sheet = ModContent.Request<Texture2D>("LunaticMovset/Content/Players/CultistBodyLayer", AssetRequestMode.ImmediateLoad).Value;
			int bodyFrame = player.GetModPlayer<LunaticFormPlayer>().BodyFrame;
			int frameHeight = sheet.Height / LunaticFormPlayer.BodyFrameCount;
			Rectangle sourceRect = new Rectangle(0, bodyFrame * frameHeight, sheet.Width, frameHeight);
			Vector2 origin = new Vector2(sourceRect.Width / 2f, sourceRect.Height);
			Vector2 position = player.position - Main.screenPosition + new Vector2(player.width / 2f, player.height + player.gfxOffY);
			position = new Vector2((int)position.X, (int)position.Y);
			SpriteEffects effects = player.direction == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			float rotation = MathHelper.Clamp(player.velocity.X * TiltPerSpeed, -MaxTilt, MaxTilt);

			// The robe needs its shader, which only an immediate batch can apply to one sprite.
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.ZoomMatrix);

			DrawData data = new(sheet, position, sourceRect, Color.White, rotation, origin, 1f, effects, 0f);
			GameShaders.Armor.Apply(CosmicRobe.ShaderId, player, data);
			data.Draw(spriteBatch);

			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.ZoomMatrix);
		}

		// Fades copies of the current frame along the path just travelled. They only show
		// once the cultist is actually moving, so standing still stays clean.
		private static void DrawAfterimages(ref PlayerDrawSet drawInfo, Player player, Texture2D texture, Rectangle sourceRect, Vector2 origin, float rotation, SpriteEffects effects)
		{
			float speed = player.velocity.Length();

			if (speed < TrailMinSpeed)
			{
				return;
			}

			float strength = MathHelper.Clamp((speed - TrailMinSpeed) / (TrailMaxSpeed - TrailMinSpeed), 0f, 1f);
			Color trailColor = player.HasBuff<LunarFrenzy>() ? CosmicPalette.EclipseHot : CosmicPalette.Violet;
			Vector2[] trail = player.GetModPlayer<LunaticFormPlayer>().Trail;
			int steps = trail.Length / TrailSpacing;

			for (int i = steps - 1; i >= 1; i--)
			{
				Vector2 point = trail[i * TrailSpacing];

				if (point == Vector2.Zero)
				{
					continue;
				}

				float fade = (1f - i / (float)steps) * strength * TrailOpacity;
				Vector2 screenPos = point - Main.screenPosition + new Vector2(0f, player.height / 2f);
				screenPos = new Vector2((int)screenPos.X, (int)screenPos.Y);

				drawInfo.DrawDataCache.Add(new DrawData(texture, screenPos, sourceRect, trailColor * fade, rotation, origin, 1f, effects, 0f) { shader = CosmicRobe.ShaderId });
			}
		}
	}
}
