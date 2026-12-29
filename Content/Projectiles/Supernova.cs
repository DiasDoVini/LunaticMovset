using System;
using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The cultist's ultimate. He becomes a star that swells while drinking in the space
	// around it, then is his to steer at speed, burning what it touches, for as long as he
	// likes. From there he can rain Genesis orbs, pour a death ray downward, or detonate:
	// the star falls into a black hole of its own making and goes supernova with a white
	// flash, a moment of inverted colour and a shockwave that sweeps the whole screen. The
	// corrupted collapse is its negative, blacking out the screen and carving a crater.
	public class Supernova : ModProjectile
	{
		// Drawn entirely in PreDraw; no sprite is shipped, so this points at an empty vanilla texture.
		public override string Texture => "Terraria/Images/Projectile_0";

		public const int GatherTicks = 110;
		public const int ImplodeTicks = 18;
		public const int BlastTicks = 70;

		// Long enough to cover the gather; the roam keeps topping it up until detonation.
		private const int TotalTicks = GatherTicks + ImplodeTicks + BlastTicks;
		private const int RoamHitCooldown = 12;
		private const float RoamDamageRatio = 0.2f;
		private const float RoamHitDiameter = 190f;
		private const int TrailLength = 12;
		private const float BlastReach = 1500f;
		private const float GatherReach = 760f;
		private const float PullStrength = 0.9f;
		private const float StarDiameter = 34f;
		private const float PeakStarDiameter = 130f;
		private const int InvertTicks = 14;

		// On the collapse the star falls into a black hole of this radius, drawn with the
		// black hole's shapes and lensed with its filter.
		private const float CollapseHorizon = 26f;
		private const float CollapseSwirl = 3f;
		private const float LensElevation = 0.2f;

		// The cultist's night-sky palette: teal around a white core, with a nebula-magenta
		// outer glow and a body of drifting sky.
		private static readonly Color CoreColor = CosmicPalette.Star;
		private static readonly Color HotColor = CosmicPalette.Teal;
		private static readonly Color CoolColor = CosmicPalette.Magenta;

		// The corrupted collapse is the starlight's negative, like the void sphere: a black
		// star and a crimson eclipse wave that eats a crater and drags its victims inward.
		private static readonly Color CorruptCoreColor = new Color(20, 4, 16);
		private static readonly Color CorruptHotColor = CosmicPalette.EclipseHot;
		private static readonly Color CorruptCoolColor = CosmicPalette.EclipseCool;
		private const float CraterRadius = 360f;
		private const int CraterBudgetPerTick = 250;
		private const int CorruptInvertTicks = 30;

		private Vector2[] trail;
		private bool drivingLens;

		private int Age => (int)Projectile.localAI[0];

		// ai[0]: how long the star takes to gather, shortened by the caster; GatherTicks if
		// unset. Only ever shorter, so TotalTicks still covers it.
		private int GatherDuration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : GatherTicks;

		private bool Gathering => Age < GatherDuration;

		// ai[1] holds the age at which the collapse was triggered, or 0 while roaming.
		private bool Triggered => Projectile.ai[1] > 0f;

		public bool Roaming => Age >= GatherDuration && !Triggered;

		private bool Imploding => Triggered && Age >= ImplodeStart && Age < BlastStart;

		private bool Blasting => Triggered && Age >= BlastStart;

		// ai[2]: 1 when the detonation was triggered in the corrupted stance.
		private bool Corrupted => Projectile.ai[2] == 1f;

		private Color Core => Corrupted ? CorruptCoreColor : CoreColor;

		private Color Hot => Corrupted ? CorruptHotColor : HotColor;

		private Color Cool => Corrupted ? CorruptCoolColor : CoolColor;

		private int ImplodeStart => (int)Projectile.ai[1];

		private int BlastStart => ImplodeStart + ImplodeTicks;

		private float GatherProgress => MathHelper.Clamp(Age / (float)GatherDuration, 0f, 1f);

		private float ImplodeProgress => MathHelper.Clamp((Age - ImplodeStart) / (float)ImplodeTicks, 0f, 1f);

		private float BlastProgress => MathHelper.Clamp((Age - BlastStart) / (float)BlastTicks, 0f, 1f);

		// The wave races out and slows as it spreads.
		private float WaveRadius => BlastReach * (1f - (1f - BlastProgress) * (1f - BlastProgress));

		private float StarSize
		{
			get
			{
				if (Gathering)
				{
					float eased = GatherProgress * GatherProgress;
					return MathHelper.Lerp(StarDiameter, PeakStarDiameter, eased);
				}

				if (Roaming)
				{
					return PeakStarDiameter * (0.92f + 0.08f * (float)Math.Sin(Age * 0.3f));
				}

				if (Imploding)
				{
					return MathHelper.Lerp(PeakStarDiameter, 6f, ImplodeProgress * ImplodeProgress);
				}

				return 0f;
			}
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = TotalTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			// One hit per enemy as the wave passes over it.
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = TotalTicks;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			Projectile.velocity = Vector2.Zero;

			if (!Blasting)
			{
				if (!owner.active || owner.dead)
				{
					Projectile.Kill();
					return;
				}

				// The cultist has become the star: it sits where he is, and for a while he
				// steers it himself.
				Projectile.Center = owner.Center;
				owner.GetModPlayer<LunaticFormPlayer>().HoldSupernovaPose(Roaming);
			}

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item117, Projectile.Center);
			}

			if (Age == GatherDuration)
			{
				// Free to fly: the star now burns whatever it touches.
				Projectile.friendly = true;
				Projectile.localNPCHitCooldown = RoamHitCooldown;
				SoundEngine.PlaySound(SoundID.Item74, Projectile.Center);
			}

			// The star lasts until its caster chooses to detonate it.
			if (!Triggered)
			{
				Projectile.timeLeft = TotalTicks;
			}

			if (Triggered && Age == ImplodeStart)
			{
				Projectile.friendly = false;
				SoundEngine.PlaySound(SoundID.Item15, Projectile.Center);
			}

			if (Triggered && Age == BlastStart)
			{
				Detonate();
			}

			if (Gathering)
			{
				Gather();
			}
			else if (Roaming)
			{
				Roam();
			}
			else if (Imploding)
			{
				Implode();
			}
			else
			{
				Blast();
			}

			Projectile.localAI[0]++;
		}

		private void Gather()
		{
			float progress = GatherProgress;

			DragEnemiesIn(GatherReach, PullStrength * progress);
			InwardStreams(GatherReach, (int)MathHelper.Lerp(4f, 14f, progress), MathHelper.Lerp(6f, 14f, progress));

			SpellDistortionSystem.Add(Projectile.Center, StarSize * 2.6f, MathHelper.Lerp(0.3f, 0.75f, progress), DistortionKind.Pinch, 0.2f, HotColor, 0.2f);
			SpellDistortionSystem.Add(Projectile.Center, GatherReach, MathHelper.Lerp(0.2f, 2.2f, progress), DistortionKind.Swirl, 0f, CoolColor, 0.1f * progress);

			// The world dims as the star steals its light.
			SpellDistortionSystem.SetBrightness(-0.35f * progress);
			Shake(progress * 3f);

			Lighting.AddLight(Projectile.Center, new Vector3(0.6f, 0.9f, 1f) * (0.6f + progress * 1.4f));
		}

		private void Roam()
		{
			RecordTrail();

			Vector2 motion = Projectile.position - Projectile.oldPosition;

			DragEnemiesIn(GatherReach * 0.6f, PullStrength * 0.5f);

			SpellDistortionSystem.Add(Projectile.Center, StarSize * 2.4f, 0.6f, DistortionKind.Pinch, 0.2f, HotColor, 0.2f);
			SpellDistortionSystem.Add(Projectile.Center, StarSize * 2f, 6f, DistortionKind.Heat, 0f, HotColor, 0.1f);

			// A shimmering wake stretches behind the star while it moves.
			if (motion.LengthSquared() > 4f)
			{
				SpellDistortionSystem.Add(Projectile.Center, StarSize * 0.45f, 5f, DistortionKind.Beam, 0f, HotColor, 0.15f, (-motion).ToRotation(), motion.Length() * 8f);
			}

			SpellDistortionSystem.SetBrightness(-0.3f);

			for (int i = 0; i < 4; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2Circular(StarSize * 0.45f, StarSize * 0.45f);
				int type = Main.rand.NextBool() ? DustID.IceTorch : DustID.PinkTorch;
				Dust dust = Dust.NewDustPerfect(spawn, type, -motion * 0.2f + Main.rand.NextVector2Circular(2f, 2f), 0, Color.White, Main.rand.NextFloat(1.3f, 2.1f));
				dust.noGravity = true;
			}

			Lighting.AddLight(Projectile.Center, new Vector3(0.9f, 1.3f, 1.6f));
		}

		// Supernova - Explosion: starts the collapse, ending the star form with the blast.
		public void TriggerExplosion(bool corrupted)
		{
			if (!Roaming)
			{
				return;
			}

			Projectile.ai[1] = Age;
			Projectile.ai[2] = corrupted ? 1f : 0f;
			Projectile.timeLeft = ImplodeTicks + BlastTicks + 1;
			Projectile.netUpdate = true;
		}

		private void RecordTrail()
		{
			if (trail == null)
			{
				trail = new Vector2[TrailLength];

				for (int i = 0; i < TrailLength; i++)
				{
					trail[i] = Projectile.Center;
				}
			}

			for (int i = TrailLength - 1; i > 0; i--)
			{
				trail[i] = trail[i - 1];
			}

			trail[0] = Projectile.Center;
		}

		private void Implode()
		{
			float progress = ImplodeProgress;

			DragEnemiesIn(GatherReach, PullStrength * 2f);
			InwardStreams(GatherReach * (1f - progress * 0.6f), 16, 20f);

			// The black hole's lens does the heavy bending; a light swirl rides on top.
			DriveLens(CollapseHoleRadius, CollapseSwirl * progress, progress);
			SpellDistortionSystem.Add(Projectile.Center, GatherReach, MathHelper.Lerp(1f, 2.5f, progress), DistortionKind.Swirl, 0f, Cool, 0.15f);

			// A held breath of darkness right before the flash.
			float darkest = Corrupted ? -0.9f : -0.75f;
			SpellDistortionSystem.SetBrightness(MathHelper.Lerp(-0.35f, darkest, progress));
			Shake(3f + progress * 3f);

			Lighting.AddLight(Projectile.Center, new Vector3(0.6f, 0.7f, 1f) * 2f);
		}

		// Grows over the collapse, eased so the hole opens quickly and then settles.
		private float CollapseHoleRadius => CollapseHorizon * (float)Math.Sqrt(ImplodeProgress);

		private void Detonate()
		{
			ReleaseLens();
			Projectile.friendly = true;

			// Enemies scorched while roaming would still be on cooldown; the wave hits each once.
			Array.Clear(Projectile.localNPCImmunity);
			Projectile.localNPCHitCooldown = TotalTicks;

			SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
			SoundEngine.PlaySound(SoundID.Item62, Projectile.Center);
			SoundEngine.PlaySound(Corrupted ? SoundID.Roar with { Pitch = -0.7f } : SoundID.Roar, Projectile.Center);

			for (int i = 0; i < 160; i++)
			{
				Vector2 velocity = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(8f, 30f);
				int type = BlastDust(Main.rand.Next(3));

				Dust dust = Dust.NewDustPerfect(Projectile.Center, type, velocity, 0, Color.White, Main.rand.NextFloat(1.6f, 2.8f));
				dust.noGravity = true;
			}

			if (!Main.dedServ)
			{
				Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 26f, 7f, 45, 2400f, FullName));
			}
		}

		private int BlastDust(int pick)
		{
			if (Corrupted)
			{
				return pick switch
				{
					0 => DustID.PinkTorch,
					1 => DustID.RedTorch,
					_ => DustID.Smoke,
				};
			}

			return pick switch
			{
				0 => DustID.PinkTorch,
				1 => DustID.IceTorch,
				_ => DustID.WhiteTorch,
			};
		}

		private void Blast()
		{
			float progress = BlastProgress;
			int blastAge = Age - BlastStart;
			float settle = MathHelper.Clamp(progress * 2.2f, 0f, 1f);

			if (Corrupted)
			{
				// A black-out instead of a white-out, and a longer spell of negative colour.
				SpellDistortionSystem.SetBrightness(MathHelper.Lerp(-0.85f, 0f, settle));

				if (blastAge < CorruptInvertTicks)
				{
					SpellDistortionSystem.SetInvert(1f - blastAge / (float)CorruptInvertTicks);
				}

				// The wave eats the crater as it passes, and pulls what it hit back inward.
				TileCarver.CarveCircle(Projectile.Center, MathHelper.Min(WaveRadius, CraterRadius), noItem: true, CraterBudgetPerTick);
				DragEnemiesIn(WaveRadius, PullStrength * 3f * (1f - progress));
			}
			else
			{
				// White-out that drains away, with a brief negative-film snap at the start.
				SpellDistortionSystem.SetBrightness(MathHelper.Lerp(0.9f, 0f, settle));

				if (blastAge < InvertTicks)
				{
					SpellDistortionSystem.SetInvert(1f - blastAge / (float)InvertTicks);
				}
			}

			SpellDistortionSystem.Add(Projectile.Center, BlastReach, 110f, DistortionKind.Shockwave, progress, Hot, 0.45f);
			SpellDistortionSystem.Add(Projectile.Center, BlastReach * 0.5f, 9f * (1f - progress), DistortionKind.Heat, 0f, Hot, 0.2f * (1f - progress));

			EraseHostileShots();
			RingDust();

			Vector3 light = Corrupted ? new Vector3(1.4f, 0.6f, 0.25f) : new Vector3(1f, 1.4f, 1.7f);
			Lighting.AddLight(Projectile.Center, light * (1f - progress));
		}

		// Enemies that resist knockback stay put, like the gravity wells.
		private void DragEnemiesIn(float reach, float strength)
		{
			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f || npc.dontTakeDamage)
				{
					continue;
				}

				float distance = Vector2.Distance(npc.Center, Projectile.Center);

				if (distance > reach || distance < 12f)
				{
					continue;
				}

				Vector2 inward = (Projectile.Center - npc.Center) / distance;
				npc.velocity += inward * strength * (1f - distance / reach) * npc.knockBackResist;
			}
		}

		private void InwardStreams(float reach, int count, float speed)
		{
			for (int i = 0; i < count; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(reach, reach) * Main.rand.NextFloat(0.35f, 1f);
				Vector2 velocity = (Projectile.Center - spawn).SafeNormalize(Vector2.Zero).RotatedBy(0.5f) * speed;
				int type = Main.rand.NextBool(3) ? DustID.IceTorch : DustID.WhiteTorch;

				Dust dust = Dust.NewDustPerfect(spawn, type, velocity, 0, Color.White, Main.rand.NextFloat(1.1f, 1.9f));
				dust.noGravity = true;
				dust.fadeIn = 1.2f;
			}
		}

		// The wave wipes out enemy fire as it passes.
		private void EraseHostileShots()
		{
			float radius = WaveRadius;

			foreach (Projectile shot in Main.ActiveProjectiles)
			{
				if (!shot.hostile || shot.friendly || Vector2.Distance(shot.Center, Projectile.Center) > radius)
				{
					continue;
				}

				Dust.NewDustPerfect(shot.Center, DustID.WhiteTorch, Main.rand.NextVector2Circular(3f, 3f), 0, Color.White, 1.5f).noGravity = true;
				shot.Kill();
			}
		}

		private void RingDust()
		{
			float radius = WaveRadius;
			int count = (int)MathHelper.Lerp(40f, 10f, BlastProgress);

			for (int i = 0; i < count; i++)
			{
				Vector2 direction = Main.rand.NextVector2Unit();
				int type = BlastDust(Main.rand.Next(2));

				Dust dust = Dust.NewDustPerfect(Projectile.Center + direction * radius, type, direction * 6f, 0, Color.White, 1.8f * (1f - BlastProgress) + 0.6f);
				dust.noGravity = true;
			}
		}

		private void Shake(float strength)
		{
			if (Main.dedServ || strength <= 0f || Age % 6 != 0)
			{
				return;
			}

			Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), strength, 12f, 8, 1600f));
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Roaming)
			{
				return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(RoamHitDiameter)));
			}

			if (!Blasting)
			{
				return false;
			}

			// Anything the wave front has already swept over is hit.
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.Distance(closest, Projectile.Center) <= WaveRadius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			// The corrupted wave knocks its victims toward the crater instead of away.
			bool leftOfCenter = target.Center.X < Projectile.Center.X;
			modifiers.HitDirectionOverride = leftOfCenter != Corrupted ? -1 : 1;

			// Ramming is meant to harass; the detonation is the real payoff.
			if (Roaming)
			{
				modifiers.SourceDamage *= RoamDamageRatio;
				modifiers.Knockback *= 0.4f;
			}
		}

		public override void OnKill(int timeLeft)
		{
			ReleaseLens();
		}

		// Everything below is drawn from generated shapes; no sprite sheets are involved.
		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;

			if (Blasting)
			{
				DrawBlast(center);
				return false;
			}

			if (Imploding)
			{
				// The star falls into the black hole it is becoming.
				float horizon = CollapseHoleRadius;
				BlackHoleRenderer.DrawBehind(center, horizon, Age, Hot, Cool, ImplodeProgress);
				DrawStar(center);
				BlackHoleRenderer.DrawCore(center, horizon, Age, Hot, Core, ImplodeProgress);
				BlackHoleRenderer.DrawFront(center, horizon, Age, Hot, Cool, ImplodeProgress);
				return false;
			}

			DrawStar(center);
			return false;
		}

		private static Color Glow(Color color) => ProceduralTextures.Additive(color);

		private void DrawStar(Vector2 center)
		{
			float size = StarSize;
			float time = Age * 0.05f;
			float flicker = 0.9f + 0.1f * (float)Math.Sin(Age * 0.45f);

			if (Roaming && trail != null)
			{
				DrawTrail(size);
			}

			// Corona: a wide magenta haze around a tighter cyan one.
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Cool) * 0.4f, size * 4.4f * flicker);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Hot) * 0.7f, size * 2.4f * flicker);

			DrawOrbitRings(center, size, time);

			// The body is opaque and coloured at the rim, with a white-hot glow over its
			// centre, which reads as a sphere rather than a flat disc. The corrupted
			// collapse turns it black.
			ProceduralTextures.Draw(ProceduralTextures.Disc, center, Hot, size);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Corrupted ? Color.Black : Glow(CoreColor), size * 1.05f);

			if (!Corrupted)
			{
				CosmicFill.Begin();
				CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White, size * 1.15f);
				CosmicFill.End();
			}

			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(Core) * 0.8f, size * 1.1f);

			DrawFlares(center, size, time);
		}

		// Fading copies of the star along the path it just flew.
		private void DrawTrail(float size)
		{
			for (int i = TrailLength - 1; i > 0; i--)
			{
				float fade = 1f - i / (float)TrailLength;
				Vector2 position = trail[i] - Main.screenPosition;

				ProceduralTextures.Draw(ProceduralTextures.Glow, position, Glow(Hot) * (0.45f * fade), size * 2f * fade);
				ProceduralTextures.Draw(ProceduralTextures.Glow, position, Glow(Cool) * (0.25f * fade), size * 3f * fade);
			}
		}

		// Three tilted rings turning at different speeds, like a star's magnetic loops.
		private void DrawOrbitRings(Vector2 center, float size, float time)
		{
			for (int i = 0; i < 3; i++)
			{
				float rotation = time * (0.5f + 0.3f * i) + MathHelper.TwoPi * i / 3f;
				Color color = i == 1 ? Cool : Hot;
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, Glow(color) * 0.55f, size * (1.7f + 0.2f * i), 0.3f, rotation);
			}
		}

		// A four-point flare with a fainter diagonal cross, spinning faster as the star tightens.
		private void DrawFlares(Vector2 center, float size, float time)
		{
			float spin = time * (Imploding ? 6f : 1.2f);
			float length = size * (Imploding ? 5f : 3.2f);
			float thickness = size * 0.12f;

			for (int i = 0; i < 2; i++)
			{
				float angle = spin + MathHelper.PiOver2 * i;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(Color.White) * 0.9f, length, thickness, angle);
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(Cool) * 0.5f, length * 0.6f, thickness * 0.8f, angle + MathHelper.PiOver4);
			}
		}

		private void DrawBlast(Vector2 center)
		{
			float progress = BlastProgress;
			float fade = 1f - progress;
			float radius = WaveRadius;

			// The blast shell, crisp at its front, with a thin bright edge riding on it.
			ProceduralTextures.Draw(ProceduralTextures.Shell, center, Glow(Hot) * (0.75f * fade), radius * 2f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(Corrupted ? Hot : CoreColor) * (0.9f * fade), radius * 2f);

			// A glowing remnant nebula spreading behind the front.
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(Cool) * (0.45f * fade), radius * 1.3f);

			// Rays shooting out from the centre, fading as the shell outruns them.
			for (int i = 0; i < 4; i++)
			{
				float angle = MathHelper.PiOver4 * i + 0.2f;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Glow(i % 2 == 0 ? CoreColor : Hot) * (0.8f * fade * fade), radius * 1.6f, 40f * fade + 6f, angle);
			}

			if (Corrupted)
			{
				// The corrupted remnant is a void that swallows the centre and then closes.
				float voidSize = MathHelper.Lerp(CollapseHorizon * 2f, 420f, (float)Math.Sqrt(progress)) * fade;
				ProceduralTextures.Draw(ProceduralTextures.Disc, center, Color.Black * fade, voidSize);
				ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(Hot) * fade, voidSize * 1.06f);
				return;
			}

			// The remnant is a cloud of the cultist's night sky, spreading behind the shell and
			// thinning as it goes.
			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White * (0.85f * fade), radius * 1.7f);
			CosmicFill.Shape(ProceduralTextures.Shell, center, Color.White * (0.6f * fade), radius * 2f);
			CosmicFill.End();

			// The white-hot flash at the heart of the explosion.
			float flash = MathHelper.Lerp(700f, 160f, progress);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(CoreColor) * (fade * fade), flash);
			ProceduralTextures.Draw(ProceduralTextures.Disc, center, Glow(CoreColor) * (fade * fade * fade), flash * 0.18f);
		}

		// The collapse borrows the black hole's lens filter, unless a black hole already
		// holds it.
		private void DriveLens(float horizon, float swirl, float opacity)
		{
			if (Main.dedServ || (!drivingLens && BlackHole.DistortionOwned))
			{
				return;
			}

			Filter filter = Filters.Scene[BlackHole.DistortionFilter];

			if (filter == null)
			{
				return;
			}

			if (!filter.IsActive())
			{
				Filters.Scene.Activate(BlackHole.DistortionFilter, Projectile.Center);
			}

			drivingLens = true;
			BlackHole.DistortionOwned = true;

			filter.GetShader()
				.UseIntensity(horizon)
				.UseProgress(0f)
				.UseDirection(new Vector2(swirl, LensElevation))
				.UseOpacity(opacity)
				.UseTargetPosition(Projectile.Center);
		}

		private void ReleaseLens()
		{
			if (!drivingLens)
			{
				return;
			}

			drivingLens = false;
			BlackHole.DistortionOwned = false;

			if (!Main.dedServ)
			{
				Filters.Scene.Deactivate(BlackHole.DistortionFilter);
			}
		}
	}
}
