using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// Purely visual: a magic circle that bursts outward from the caster when a ward is cast.
	// ai[0] picks the palette: 0 renewal, 1 frenzy.
	public class WardPulse : ModProjectile
	{
		private const int LifeTicks = 34;
		private const float StartDiameter = 40f;
		private const float EndDiameter = 360f;

		private static readonly Color RenewalColor = CosmicPalette.Teal;
		private static readonly Color FrenzyColor = CosmicPalette.EclipseHot;

		// Drawn procedurally; the sprite only satisfies the texture every projectile needs.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Lunatic_Outer_Magic_Circle";

		private bool Frenzy => Projectile.ai[0] == 1f;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			Projectile.Center = owner.Center;
			Projectile.velocity = Vector2.Zero;

			Color glow = Tint;
			Lighting.AddLight(Projectile.Center, glow.R / 255f, glow.G / 255f, glow.B / 255f);

			// A ring of bent air rides just outside the expanding seal.
			float progress = 1f - Projectile.timeLeft / (float)LifeTicks;
			float eased = 1f - (1f - progress) * (1f - progress);
			SpellDistortionSystem.Add(Projectile.Center, EndDiameter * 0.6f, 24f, DistortionKind.Shockwave, eased, glow, 0.25f);
		}

		private Color Tint => Frenzy ? FrenzyColor : RenewalColor;

		public override bool PreDraw(ref Color lightColor)
		{
			float progress = 1f - Projectile.timeLeft / (float)LifeTicks;
			float eased = 1f - (1f - progress) * (1f - progress);
			float diameter = MathHelper.Lerp(StartDiameter, EndDiameter, eased);
			float fade = 1f - progress;
			Vector2 center = Projectile.Center - Main.screenPosition;

			// A shell of light races just ahead of the circle, over a glow that fades from the caster.
			Color glow = ProceduralTextures.Additive(Tint);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, glow * (0.5f * fade), diameter * 0.9f);
			ProceduralTextures.Draw(ProceduralTextures.Shell, center, glow * (0.7f * fade), diameter * 1.15f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, glow * fade, diameter * 1.15f);

			// Renewal draws a calm five-point circle, frenzy a sharp eight-point one.
			MagicCircle.Draw(center, diameter / 2f, Tint, progress * 1.5f, fade, Frenzy ? 8 : 5);

			return false;
		}
	}
}
