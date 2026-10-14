using System;
using System.Collections.Generic;
using LunaticMovset.Content.Elements;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace LunaticMovset.Common
{
	// The sky of a celestial pillar, built from the art in Assets/Utils/<Planet>Sky: the
	// gradient, the planet, and each sky's own touch (falling meteors, drifting rocks,
	// twinkling stars, lightning). The planetary cultists call it up with their ultimates.
	public class PlanetSky : CustomSky
	{
		private const string Root = "LunaticMovset/Content/Assets/Utils/";
		private const float FadeSpeed = 0.02f;
		private const int Motes = 40;

		private readonly Element element;
		private readonly string folder;
		private readonly float planetSize;
		private readonly Color tileTint;

		private readonly Vector2[] motes = new Vector2[Motes];
		private readonly float[] moteDepth = new float[Motes];
		private readonly UnifiedRandom random = new UnifiedRandom(7);

		private Asset<Texture2D> gradient;
		private Asset<Texture2D> planet;
		private readonly List<Asset<Texture2D>> extras = new();

		private bool active;
		private float opacity;
		private int flashTimer;
		private Vector2 boltPosition;

		public PlanetSky(Element element, string folder, float planetSize, Color tileTint)
		{
			this.element = element;
			this.folder = folder;
			this.planetSize = planetSize;
			this.tileTint = tileTint;

			// Set here rather than in OnLoad, which is not called for skies added after load.
			for (int i = 0; i < Motes; i++)
			{
				motes[i] = new Vector2(random.NextFloat(), random.NextFloat());
				moteDepth[i] = random.NextFloat(0.3f, 1f);
			}
		}

		private Texture2D Load(ref Asset<Texture2D> asset, string name)
		{
			asset ??= ModContent.Request<Texture2D>(Root + folder + "/" + name, AssetRequestMode.ImmediateLoad);
			return asset.Value;
		}

		private Texture2D Extra(int index, string name)
		{
			while (extras.Count <= index)
			{
				extras.Add(null);
			}

			Asset<Texture2D> asset = extras[index];
			Texture2D texture = Load(ref asset, name);
			extras[index] = asset;
			return texture;
		}

		public override void Update(GameTime gameTime)
		{
			opacity = MathHelper.Clamp(opacity + (active ? FadeSpeed : -FadeSpeed), 0f, 1f);

			if (opacity <= 0f)
			{
				return;
			}

			// Each sky moves its motes its own way, in screen fractions.
			for (int i = 0; i < Motes; i++)
			{
				float depth = moteDepth[i];
				Vector2 drift = element switch
				{
					Element.Solar => new Vector2(-0.004f, 0.006f) * depth,
					Element.Nebula => new Vector2(0.0006f, -0.0003f) * depth,
					_ => Vector2.Zero,
				};

				motes[i] += drift;

				if (motes[i].X < -0.1f || motes[i].Y > 1.1f || motes[i].X > 1.1f || motes[i].Y < -0.1f)
				{
					motes[i] = element == Element.Solar ? new Vector2(random.NextFloat(0.2f, 1.2f), -0.1f) : new Vector2(random.NextFloat(), random.NextFloat());
				}
			}

			if (element == Element.Vortex)
			{
				if (flashTimer > 0)
				{
					flashTimer--;
				}
				else if (random.NextBool(90))
				{
					flashTimer = 20;
					boltPosition = new Vector2(random.NextFloat(0.1f, 0.9f), random.NextFloat(0.05f, 0.3f));
				}
			}
		}

		public override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)
		{
			// Everything sits in the farthest layer, behind the vanilla backgrounds.
			if (maxDepth < float.MaxValue || minDepth >= float.MaxValue || opacity <= 0f)
			{
				return;
			}

			Rectangle screen = new Rectangle(0, 0, Main.screenWidth, Main.screenHeight);
			spriteBatch.Draw(TextureAssets.BlackTile.Value, screen, Color.Black * (opacity * 0.85f));
			spriteBatch.Draw(Load(ref gradient, "Misc_SkyGradient"), screen, Color.White * opacity);

			DrawMotes(spriteBatch);

			Texture2D planetTexture = Load(ref planet, "Misc_Planet");
			float scale = planetSize * Main.screenHeight / 1080f / planetTexture.Height;
			Vector2 at = new Vector2(Main.screenWidth * 0.5f, Main.screenHeight * 0.32f);
			spriteBatch.Draw(planetTexture, at, null, Color.White * opacity, 0f, planetTexture.Size() / 2f, scale, SpriteEffects.None, 0f);

			if (element == Element.Vortex && flashTimer > 0)
			{
				DrawLightning(spriteBatch);
			}
		}

		private void DrawMotes(SpriteBatch spriteBatch)
		{
			for (int i = 0; i < Motes; i++)
			{
				Vector2 at = motes[i] * new Vector2(Main.screenWidth, Main.screenHeight);
				float depth = moteDepth[i];

				switch (element)
				{
					case Element.Solar:
					{
						Texture2D meteor = Extra(0, "Misc_MeteorStreak");
						int frameHeight = meteor.Height / 4;
						Rectangle frame = new Rectangle(0, (i % 4) * frameHeight, meteor.Width, frameHeight);
						spriteBatch.Draw(meteor, at, frame, Color.White * (opacity * depth), 0f, frame.Size() / 2f, depth, SpriteEffects.None, 0f);
						break;
					}

					case Element.Nebula:
					{
						Texture2D rock = Extra(i % 3, $"Misc_FloatingRock_{i % 3}");
						float bob = (float)Math.Sin(Main.GlobalTimeWrappedHourly + i) * 6f;
						Color shade = Color.Lerp(Color.Black, new Color(255, 180, 240), depth) * opacity;
						spriteBatch.Draw(rock, at + new Vector2(0f, bob), null, shade, i * 0.7f, rock.Size() / 2f, depth * 2f, SpriteEffects.None, 0f);
						break;
					}

					case Element.Stardust:
					{
						Texture2D star = Extra(i % 2, $"Misc_TwinkleStar_{i % 2}");
						float twinkle = 0.5f + 0.5f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3f + i * 1.3f);
						spriteBatch.Draw(star, at, null, (Color.White with { A = 0 }) * (opacity * twinkle * depth), 0f, star.Size() / 2f, depth * 0.6f, SpriteEffects.None, 0f);
						break;
					}
				}
			}
		}

		private void DrawLightning(SpriteBatch spriteBatch)
		{
			float fade = flashTimer / 20f;
			Texture2D bolt = Extra(0, "Misc_LightningBolt");
			Texture2D flash = Extra(1, "Misc_LightningFlash");
			Vector2 at = boltPosition * new Vector2(Main.screenWidth, Main.screenHeight);
			spriteBatch.Draw(flash, at, null, (Color.White with { A = 0 }) * (opacity * fade), 0f, new Vector2(flash.Width / 2f, 0f), 1.4f, SpriteEffects.None, 0f);
			spriteBatch.Draw(bolt, at, null, (Color.White with { A = 0 }) * (opacity * fade), 0f, new Vector2(bolt.Width / 2f, 0f), 1.4f, SpriteEffects.None, 0f);
		}

		public override Color OnTileColor(Color inColor)
		{
			return Color.Lerp(inColor, inColor.MultiplyRGB(tileTint), opacity * 0.6f);
		}

		public override float GetCloudAlpha()
		{
			return 1f - opacity;
		}

		public override void Activate(Vector2 position, params object[] args)
		{
			active = true;
		}

		public override void Deactivate(params object[] args)
		{
			active = false;
		}

		public override void Reset()
		{
			active = false;
			opacity = 0f;
		}

		// Whether it has been asked for, as opposed to still fading out.
		public bool Wanted => active;

		public override bool IsActive()
		{
			return active || opacity > 0f;
		}
	}

	// Registers the four planet skies and keeps each one up for as long as something asks
	// for it every tick.
	public class PlanetSkySystem : ModSystem
	{
		private const int HoldTicks = 10;

		private static readonly Dictionary<Element, int> requests = new();

		public static string KeyFor(Element element) => $"LunaticMovset:{element}Sky";

		// Called every tick while an ultimate wants its sky.
		public static void Request(Element element)
		{
			if (!Main.dedServ)
			{
				requests[element] = HoldTicks;
			}
		}

		public override void Load()
		{
			if (Main.dedServ)
			{
				return;
			}

			SkyManager.Instance[KeyFor(Element.Solar)] = new PlanetSky(Element.Solar, "SolarSky", 520f, new Color(255, 200, 150));
			SkyManager.Instance[KeyFor(Element.Nebula)] = new PlanetSky(Element.Nebula, "NebulaSky", 900f, new Color(255, 170, 235));
			SkyManager.Instance[KeyFor(Element.Stardust)] = new PlanetSky(Element.Stardust, "StarDustSky", 520f, new Color(170, 210, 255));
			SkyManager.Instance[KeyFor(Element.Vortex)] = new PlanetSky(Element.Vortex, "VortexSky", 480f, new Color(170, 255, 210));
		}

		public override void Unload()
		{
			requests.Clear();
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
			{
				return;
			}

			foreach (Element element in new[] { Element.Solar, Element.Nebula, Element.Stardust, Element.Vortex })
			{
				string key = KeyFor(element);
				requests.TryGetValue(element, out int left);
				bool wanted = left > 0;

				if (wanted)
				{
					requests[element] = left - 1;
				}

				if (SkyManager.Instance[key] is not PlanetSky sky)
				{
					continue;
				}

				if (wanted && !sky.Wanted)
				{
					SkyManager.Instance.Activate(key, Main.LocalPlayer.Center);
				}
				else if (!wanted && sky.Wanted)
				{
					SkyManager.Instance.Deactivate(key);
				}
			}
		}
	}
}
