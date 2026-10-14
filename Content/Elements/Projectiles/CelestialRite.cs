using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// The planetary cultists' ultimates. Each one calls up its pillar's sky for as long as
	// it lasts. ai[0] is the element and ai[1] the duration; the projectile is spawned at
	// the cursor, which the solar planet falls onto.
	//   Solar    - the planet falls from the sky onto the cursor amid a meteor storm.
	//   Nebula   - beams of the nebula fall on every enemy and their minds come apart.
	//   Stardust - a colossal stardust dragon and a rain of stars.
	//   Vortex   - a singularity at the cursor (a zone), with the sky crackling above.
	public class CelestialRite : ElementProjectile
	{
		private const float Reach = 1200f;
		private const int PlanetFallTicks = 100;
		private const float PlanetStartHeight = 1400f;
		private const float PlanetDiameter = 380f;
		private const float ImpactRadius = 560f;

		private static Asset<Texture2D> solarPlanet;

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		private int Age => (int)Projectile.localAI[0];

		private int Duration => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 300;

		private float Fade => MathHelper.Min(MathHelper.Clamp(Age / 20f, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
			Projectile.tileCollide = false;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Element == Element.Solar ? PlanetFallTicks + 40 : Duration;
				SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.3f }, Projectile.Center);
				Begin();
			}

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			PlanetSkySystem.Request(Element);

			switch (Element)
			{
				case Element.Solar:
					SolarImpact();
					break;

				case Element.Nebula:
					Mindstorm();
					break;

				case Element.Stardust:
					Starfall();
					break;

				case Element.Vortex:
					SpellDistortionSystem.SetBrightness(-0.1f * Fade);
					break;
			}
		}

		private void Begin()
		{
			// ZA WARUDO (Jotaro, JoJo): time stops for everyone but the cultist while the great
			// dragon hunts.
			if (Element == Element.Stardust)
			{
				TimeStopSystem.Begin(Duration);
				SoundEngine.PlaySound(SoundID.Item119 with { Pitch = -0.8f, Volume = 1.4f }, Owner.Center);
				CombatText.NewText(Owner.getRect(), Palette.Core, "ZA WARUDO!", dramatic: true);
			}

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			var source = Projectile.GetSource_FromThis();

			if (Element == Element.Stardust)
			{
				Projectile.NewProjectile(source, Owner.Center, new Vector2(0f, -12f), ModContent.ProjectileType<StarDragon>(), Projectile.damage * 2, 6f, Projectile.owner, 22f, Duration, 2.2f);
			}
			else if (Element == Element.Vortex)
			{
				Projectile.NewProjectile(source, Projectile.Center, Vector2.Zero, ModContent.ProjectileType<SpellZone>(), Projectile.damage, 2f, Projectile.owner, Spellbook.VortexSingularity.Id, Duration);
			}
		}

		// The planet's fall: from high above to the cursor, easing in, with meteors ahead
		// of it and a great impact at the end.
		private float FallProgress => MathHelper.Clamp(Age / (float)PlanetFallTicks, 0f, 1f);

		private Vector2 PlanetPosition => Projectile.Center - new Vector2(0f, PlanetStartHeight * (1f - FallProgress * FallProgress));

		private void SolarImpact()
		{
			SpellDistortionSystem.SetBrightness(0.15f * FallProgress);

			if (Age < PlanetFallTicks)
			{
				Lighting.AddLight(PlanetPosition, 2f, 1.2f, 0.4f);

				if (Age % 10 == 0)
				{
					Shake(2f + FallProgress * 6f, 12);
				}

				if (Projectile.owner == Main.myPlayer && Age % 4 == 0)
				{
					Vector2 target = Projectile.Center + new Vector2(Main.rand.NextFloat(-ImpactRadius, ImpactRadius), Main.rand.NextFloat(-60f, 60f));
					Vector2 start = target + new Vector2(600f, -900f);
					Vector2 velocity = (target - start) / 45f;
					Projectile.NewProjectile(Projectile.GetSource_FromThis(), start, velocity, ModContent.ProjectileType<SpellBolt>(), Projectile.damage / 2, 4f, Projectile.owner, Spellbook.SolarMeteor.Id);
				}

				return;
			}

			if (Age == PlanetFallTicks)
			{
				Impact();
			}
		}

		private void Impact()
		{
			SoundEngine.PlaySound(SoundID.Item14 with { Volume = 1.5f, Pitch = -0.6f }, Projectile.Center);
			SoundEngine.PlaySound(SoundID.Item74 with { Volume = 1.3f, Pitch = -0.4f }, Projectile.Center);
			Shake(22f, 50);
			SpellDistortionSystem.AddPulse(Projectile.Center, ImpactRadius * 3f, 80f, 50, Palette.Hot, 0.5f);
			SpellDistortionSystem.SetBrightness(0.8f);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			var source = Projectile.GetSource_FromThis();
			Projectile.NewProjectile(source, Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage * 6, 14f, Projectile.owner, (float)Element.Solar, ImpactRadius);

			for (int i = 0; i < 8; i++)
			{
				Vector2 ground = FindGround(Projectile.Center + new Vector2(MathHelper.Lerp(-ImpactRadius, ImpactRadius, i / 7f), -100f), 40);
				Projectile.NewProjectile(source, ground, Vector2.Zero, ModContent.ProjectileType<SpellPillar>(), Projectile.damage * 2, 6f, Projectile.owner, Spellbook.SolarPillar.Id, Math.Abs(i - 3.5f) * 3f);
			}
		}

		// Mindstorm: beams of the nebula fall on random enemies and every mind nearby breaks.
		private void Mindstorm()
		{
			SpellDistortionSystem.SetBrightness(-0.1f * Fade);

			if (Age % 30 == 0)
			{
				foreach (NPC npc in Main.ActiveNPCs)
				{
					if (!npc.friendly && npc.lifeMax > 5 && Vector2.Distance(npc.Center, Owner.Center) < Reach)
					{
						npc.AddBuff(BuffID.Confused, 180);
						npc.AddBuff(ModContent.BuffType<global::LunaticMovset.Content.Buffs.LunarWeakness>(), 300);
					}
				}
			}

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			var source = Projectile.GetSource_FromThis();

			if (Age % 6 == 0)
			{
				NPC target = RandomTarget();

				if (target != null)
				{
					Vector2 ground = FindGround(target.Center - new Vector2(0f, 20f), 30);
					Projectile.NewProjectile(source, ground, Vector2.Zero, ModContent.ProjectileType<SpellPillar>(), Projectile.damage, 4f, Projectile.owner, Spellbook.NebulaSkyBeam.Id);
				}
			}

			if (Age % 4 == 0)
			{
				Vector2 sky = new Vector2(Owner.Center.X + Main.rand.NextFloat(-Reach, Reach), Main.screenPosition.Y - 20f);
				Projectile.NewProjectile(source, sky, new Vector2(Main.rand.NextFloat(-2f, 2f), 9f), ModContent.ProjectileType<SpellBolt>(), Projectile.damage / 2, 2f, Projectile.owner, Spellbook.NebulaBlaze.Id);
			}
		}

		// Stars rain around the cultist while the great dragon hunts.
		private void Starfall()
		{
			if (Projectile.owner != Main.myPlayer || Age % 3 != 0)
			{
				return;
			}

			Vector2 sky = new Vector2(Owner.Center.X + Main.rand.NextFloat(-Reach, Reach), Main.screenPosition.Y - 20f);
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), sky, new Vector2(Main.rand.NextFloat(-3f, 3f), 15f), ModContent.ProjectileType<SpellBolt>(), Projectile.damage / 2, 2f, Projectile.owner, Spellbook.FallingStar.Id);
		}

		private NPC RandomTarget()
		{
			NPC chosen = null;
			int seen = 0;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy() || Vector2.Distance(npc.Center, Owner.Center) > Reach)
				{
					continue;
				}

				if (Main.rand.NextBool(++seen))
				{
					chosen = npc;
				}
			}

			return chosen;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (Element != Element.Solar || Age >= PlanetFallTicks)
			{
				return false;
			}

			// The solar planet itself, glowing brighter as it nears the ground.
			solarPlanet ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/SolarSky/Misc_Planet", AssetRequestMode.ImmediateLoad);
			Texture2D texture = solarPlanet.Value;
			Vector2 center = PlanetPosition - Main.screenPosition;
			float scale = PlanetDiameter / texture.Width;
			ElementPalette palette = Palette;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot) * (0.5f + FallProgress * 0.5f), PlanetDiameter * 2.2f);
			Main.EntitySpriteDraw(texture, center, null, Ink.Apply(Color.White), Age * 0.004f, texture.Size() / 2f, scale, SpriteEffects.None, 0);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center + new Vector2(0f, PlanetDiameter * 0.4f), Glow(palette.Core) * FallProgress, PlanetDiameter * 1.2f);

			return false;
		}
	}
}
