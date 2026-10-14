using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// Supernova power: a huge column of starlight poured straight down from the star. It
	// follows the star as it flies, so the caster can sweep it across the ground. The
	// corrupted version is a column of negative light that erases the terrain it covers.
	public class SupernovaDeathray : ModProjectile
	{
		public const int LifeTicks = 100;

		private const float Length = 1800f;
		private const float BeamWidth = 170f;
		private const int FadeTicks = 8;
		private const float ImpactStep = 16f;

		// Tiles the corrupted ray may destroy per tick, so a fresh column erodes over a few
		// frames instead of vanishing at once.
		private const int CarveBudget = 140;

		// Teal around a white core, in the cultist's night-sky palette, like his own deathray.
		private static readonly Color OuterColor = CosmicPalette.Teal;
		private static readonly Color CoreColor = CosmicPalette.Star;

		// The corrupted palette is the negative, matching the void sphere: eclipse crimson
		// around a near-black core.
		private static readonly Color CorruptOuterColor = CosmicPalette.EclipseHot;
		private static readonly Color CorruptCoreColor = new Color(20, 4, 16);
		private static readonly Color CorruptGlow = new Color(200, 40, 110);

		// Drawn procedurally; the sprite only satisfies the texture every projectile needs.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Projectile_White_3_Part_Beam";

		private int Age => Duration - Projectile.timeLeft;

		// ai[0]: 1 for the corrupted ray, a negative-light column that eats the terrain.
		private bool Corrupted => Projectile.ai[0] == 1f;

		private Color Outer => Corrupted ? CorruptOuterColor : OuterColor;

		private Color Core => Corrupted ? CorruptCoreColor : CoreColor;

		private Color Glow => Corrupted ? CorruptGlow : OuterColor;

		// ai[1]: how long the ray lasts, scaled by the caster; LifeTicks if unset.
		private int Duration => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : LifeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = Duration;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 6;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];

			// The beam belongs to the roaming star; once it collapses the beam goes with it.
			if (!owner.active || owner.dead || !owner.GetModPlayer<LunaticFormPlayer>().SupernovaRoaming)
			{
				Projectile.Kill();
				return;
			}

			Projectile.Center = owner.Center;
			Projectile.velocity = Vector2.UnitY;

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Zombie104, Projectile.Center);

				if (!Main.dedServ)
				{
					Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Vector2.UnitY, 14f, 6f, 30, 2000f));
				}
			}

			float thickness = Thickness();
			float width = BeamWidth * thickness;

			SpellDistortionSystem.Add(Projectile.Center, width * 0.9f, 7f, DistortionKind.Beam, 0f, Glow, 0.25f * thickness, MathHelper.PiOver2, Length);

			if (Age % 8 == 0 && !Main.dedServ)
			{
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 3f * thickness, 14f, 8, 2000f));
			}

			if (Corrupted)
			{
				CarveColumn(width);
			}

			ImpactEffects(width);

			Vector3 light = Corrupted ? new Vector3(1.1f, 0.45f, 0.15f) : new Vector3(0.5f, 1f, 1.4f);

			for (float y = 0f; y < Length; y += 80f)
			{
				Lighting.AddLight(Projectile.Center + new Vector2(0f, y), light * thickness);
			}
		}

		// Scans the column top-down, so the shaft opens from the star downward. Drops are
		// skipped: a column this size would flood the world with items.
		private void CarveColumn(float width)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				return;
			}

			Point top = Projectile.Center.ToTileCoordinates();
			int halfWidth = (int)(width / 2f / 16f);
			int rows = (int)(Length / 16f);
			int carved = 0;

			for (int row = 0; row < rows && carved < CarveBudget; row++)
			{
				for (int column = -halfWidth; column <= halfWidth && carved < CarveBudget; column++)
				{
					if (TileCarver.Carve(top.X + column, top.Y + row, noItem: true))
					{
						carved++;
					}
				}
			}
		}

		// The beam passes through terrain, but it still scorches the first ground it meets.
		private void ImpactEffects(float width)
		{
			for (float y = 0f; y < Length; y += ImpactStep)
			{
				Point tile = (Projectile.Center + new Vector2(0f, y)).ToTileCoordinates();

				if (!WorldGen.InWorld(tile.X, tile.Y, 1) || !WorldGen.SolidTile(tile.X, tile.Y))
				{
					continue;
				}

				Vector2 impact = Projectile.Center + new Vector2(0f, y);

				for (int i = 0; i < 5; i++)
				{
					Vector2 velocity = new Vector2(Main.rand.NextFloat(-9f, 9f), Main.rand.NextFloat(-9f, -2f));
					Vector2 spawn = impact + new Vector2(Main.rand.NextFloat(-width, width) * 0.5f, 0f);
					int type = Corrupted
						? (Main.rand.NextBool() ? DustID.RedTorch : DustID.Smoke)
						: (Main.rand.NextBool() ? DustID.IceTorch : DustID.WhiteTorch);

					Dust dust = Dust.NewDustPerfect(spawn, type, velocity, 0, Color.White, Main.rand.NextFloat(1.4f, 2.4f));
					dust.noGravity = true;
				}

				Lighting.AddLight(impact, Corrupted ? new Vector3(1.5f, 0.6f, 0.2f) : new Vector3(0.9f, 1.6f, 2f));
				return;
			}
		}

		private float Thickness()
		{
			float growth = MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f);
			float decay = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);

			// A slight throb keeps the column alive while it holds.
			float throb = 0.93f + 0.07f * (float)System.Math.Sin(Age * 0.6f);

			return MathHelper.Min(growth, decay) * throb;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float collisionPoint = 0f;
			Vector2 start = Projectile.Center;
			Vector2 end = start + new Vector2(0f, Length);

			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, BeamWidth * Thickness(), ref collisionPoint);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float thickness = Thickness();

			if (thickness <= 0f)
			{
				return false;
			}

			// A cyan column with a white-hot core down its middle, or for the corrupted ray
			// an ember column around a core of near-black.
			Vector2 start = Projectile.Center - Main.screenPosition;
			ProceduralFx.DrawBeam(start, Vector2.UnitY, Length, BeamWidth * thickness, Outer, Core, Age, thickness);

			if (!Corrupted)
			{
				CosmicFill.Begin();
				CosmicFill.Beam(start, MathHelper.PiOver2, Length, BeamWidth * thickness * 1.1f, Color.White * thickness);
				CosmicFill.End();
			}

			return false;
		}
	}
}
