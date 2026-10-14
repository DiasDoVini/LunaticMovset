using System;
using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Items;
using LunaticMovset.Content.Elements.Projectiles;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace LunaticMovset.Content.Elements
{
	// The shared frame for the elemental forms: flight, raw input, the twelve spell slots
	// and their cooldowns, poses and the body animation. What each button does comes from
	// the form's ElementKit. Spell power, cooldown, charge and duration scaling are the
	// cultist's, so every form grows with the character the same way.
	public class ElementalFormPlayer : ModPlayer
	{
		public const int BodyFrameCount = 16;

		private const float SprintMultiplier = 1.6f;
		private const float DriftCutoff = 0.35f;
		private const float MovementThreshold = 0.3f;
		private const int DoubleTapWindow = 15;
		private const int TakeoffTicks = 18;
		private const int CooldownHintThreshold = 30;
		private const int CooldownHintInterval = 20;
		private const int LifeStealInterval = 6;
		private const int MaxLifeStealPerHit = 12;
		private const int SelectorTicks = 90;
		private const int SwitchLockout = 20;

		private const int GroundedFrame = 0;
		private const int TakeoffFirstFrame = 1;
		private const int TakeoffLastFrame = 3;
		private const int FloatFirstFrame = 4;
		private const int FloatLastFrame = 6;
		private const int CastFirstFrame = 7;
		private const int CastLastFrame = 9;
		private const int BeamFirstFrame = 10;
		private const int BeamLastFrame = 12;
		private const int SummonFirstFrame = 13;
		private const int SummonLastFrame = 15;

		private readonly int[] cooldowns = new int[SpellSlots.Total];

		// Which slot each button started this press on, so a held spell keeps its stance
		// even if the modifier is let go, and whether each button is down this tick.
		private readonly int[] latched = new int[SpellSlots.Buttons];
		private readonly bool[] buttonDown = new bool[SpellSlots.Buttons];
		private readonly bool[] wasButtonDown = new bool[SpellSlots.Buttons];

		public Element Form { get; private set; }

		public bool Active => Form != Element.None;

		public ElementKit Kit => ElementKits.Get(Form);

		public int BodyFrame { get; private set; }

		public bool HoverLocked { get; private set; }

		// Scratch state for the kits' techniques and charged spells.
		public int MoveTimer;
		public Vector2 MoveDirection;
		public float Charge;
		public int Counter;

		// Bonuses granted by the mages' buffs and passives, rebuilt every tick.
		public float DamageBonus;
		public float CritBonus;
		public int ArmorPenetration;
		public float CooldownScale;
		public float FlightBonus;
		public float DodgeChance;
		public float LifeSteal;
		public int HitDebuff;
		public int HitDebuffTime;
		public bool WeakenOnHit;
		public float ChillBonus;

		// The slot a planetary cultist cast their planet from, so the nebula's gravity well can
		// keep growing while that button stays down, as it does for the lunatic cultist.
		public int PlanetSlot = -1;

		// The slot of the spell being cast right now, so a spell that finds nothing to aim
		// at can give its cooldown back (see NoTarget).
		public int CastingSlot = -1;

		public bool PlanetHeld => Active && PlanetSlot >= 0 && SlotHeld(PlanetSlot);

		// How solid the body is drawn: phasing and stealth make the mage see-through.
		public float BodyAlpha = 1f;

		// A character out of the form casting from a tome: which slot it is and whether the
		// button is still down (see SpellTome).
		public int TomeSlot = -1;

		public bool TomeHeld;

		// Which flavour of the spell being cast right now (see SpellRef.Variant).
		public int CastVariant;

		// One bit per element whose spells may run: the form itself, and every element a tome
		// is carried for, so borrowed spells are not killed off by ElementProjectile.
		private int borrowed;

		private int castPose;
		private int beamPose;
		private int summonPose;
		private int bodyFrameTimer;
		private int takeoffTimer;
		private bool wasGrounded;
		private int doubleTapTimer;
		private Vector2 lastTapDirection;
		private bool wasLeft;
		private bool wasRight;
		private bool wasUp;
		private bool wasDown;
		private bool wasUltimateKey;
		private bool wasFormKey;
		private bool wasCycleKey;
		private int switchTimer;

		// For each form cycle (see FormCycles): the form its item calls up, and whether that
		// item is carried this tick. Also how long the ring of forms shown on a switch stays.
		public readonly Element[] CycleSelection = (Element[])FormCycles.Defaults.Clone();
		public readonly bool[] CarriesCycle = new bool[FormCycles.Count];
		public int SelectorTimer;
		private int cooldownHintTimer;
		private int lifeStealTimer;

		// Scaling is shared with the cultist.
		public LunaticFormPlayer Power => Player.GetModPlayer<LunaticFormPlayer>();

		public int Damage(int baseDamage) => (int)(Power.ScaledDamage(baseDamage) * (1f + DamageBonus));

		public int Duration(int baseTicks) => Power.ScaledDuration(baseTicks);

		public Vector2 Aim => (Main.MouseWorld - Player.Center).SafeNormalize(new Vector2(Player.direction, 0f));

		// Where spells leave from: a little in front of the mage's hands.
		public Vector2 Hands => Player.Center + Aim * 20f + new Vector2(0f, -6f);

		public bool Ready(int slot) => cooldowns[slot] == 0;

		public int CooldownLeft(int slot) => cooldowns[slot];

		public void StartCooldown(int slot, int baseTicks)
		{
			cooldowns[slot] = Math.Max(1, (int)(Power.ScaledCooldown(baseTicks) * CooldownScale));
		}

		public void ResetUltimate()
		{
			cooldowns[SpellSlots.Ultimate] = 0;
		}

		// True while the button a spell was cast from is still down in that same stance.
		public bool SlotHeld(int slot)
		{
			// Out of the form, a spell is held for as long as the tome casting it is.
			if (!Active)
			{
				return TomeHeld && TomeSlot == slot;
			}

			int button = SpellSlots.ButtonOf(slot);
			return buttonDown[button] && latched[button] == slot;
		}

		public void ShowCooldown(int slot)
		{
			if (cooldowns[slot] < CooldownHintThreshold || cooldownHintTimer > 0)
			{
				return;
			}

			cooldownHintTimer = CooldownHintInterval;
			CombatText.NewText(Player.getRect(), Color.Gray, $"{cooldowns[slot] / 60f:0.0}s");
		}

		// For targeted spells with nothing in reach: says so and refunds the cooldown.
		public void NoTarget()
		{
			if (CastingSlot >= 0)
			{
				cooldowns[CastingSlot] = 0;
			}

			CombatText.NewText(Player.getRect(), Color.Gray, Language.GetTextValue("Mods.LunaticMovset.Mages.NoTarget"));
		}

		public void PoseCast(int ticks) => castPose = Math.Max(castPose, ticks);

		public void PoseBeam(int ticks) => beamPose = Math.Max(beamPose, ticks);

		public void PoseSummon(int ticks) => summonPose = Math.Max(summonPose, ticks);

		public int Spawn<T>(Vector2 position, Vector2 velocity, int damage, float knockback, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile
		{
			var source = Player.GetSource_Misc("LunaticMovsetElemental");
			return Projectile.NewProjectile(source, position, velocity, ModContent.ProjectileType<T>(), damage, knockback, Player.whoAmI, ai0, ai1, ai2);
		}

		public void Buff<T>(int baseTicks) where T : ModBuff
		{
			Player.AddBuff(ModContent.BuffType<T>(), Duration(baseTicks));
		}

		// Heals a share of maximum life, with the usual green number.
		public void Heal(float fraction)
		{
			int amount = Math.Max(1, (int)(Player.statLifeMax2 * fraction));
			Player.Heal(amount);
		}

		public void ToggleForm(Element element)
		{
			if (Form == element)
			{
				EndForm();
				return;
			}

			Form = element;
			Array.Clear(cooldowns);
			MoveTimer = 0;
			Charge = 0f;
			Main.NewText(Language.GetTextValue("Mods.LunaticMovset.Mages.FormTaken", Kit.Name), Kit.Palette.Hot);
			Common.SpellDistortionSystem.AddPulse(Player.Center, 420f, 36f, 30, Kit.Palette.Hot, 0.3f);
		}

		public void EndForm()
		{
			if (!Active)
			{
				return;
			}

			Common.SpellDistortionSystem.AddPulse(Player.Center, 300f, 26f, 24, Kit.Palette.Cool, 0.25f);
			Form = Element.None;
			MoveTimer = 0;
			Charge = 0f;
			HoverLocked = false;
		}

		public override void ResetEffects()
		{
			DamageBonus = 0f;
			CritBonus = 0f;
			ArmorPenetration = 0;
			CooldownScale = 1f;
			FlightBonus = 0f;
			DodgeChance = 0f;
			LifeSteal = 0f;
			HitDebuff = 0;
			HitDebuffTime = 0;
			WeakenOnHit = false;
			ChillBonus = 0f;
			BodyAlpha = 1f;
			Array.Clear(CarriesCycle);
		}

		public override void PreUpdateMovement()
		{
			TickCooldowns();
			UpdateBorrowed();

			if (Player.whoAmI == Main.myPlayer)
			{
				UpdateFormKey();
				UpdateCycleKey();
			}

			if (!Active)
			{
				return;
			}

			Fly();

			if (Player.whoAmI == Main.myPlayer)
			{
				UpdateAbilities();
			}
		}

		// F takes on the form of whichever mask is chosen. The cultist's own handler covers
		// its mask; this one covers the elemental ones.
		private void UpdateFormKey()
		{
			bool keyDown = Main.keyState.IsKeyDown(Keys.F) && !Main.playerInventory && !Main.editSign && !Main.editChest && !Main.drawingPlayerChat;
			bool pressed = keyDown && !wasFormKey;
			wasFormKey = keyDown;

			if (!pressed)
			{
				return;
			}

			Item mask = FormMasks.Chosen(Player);

			if (mask?.ModItem is ElementalMask || mask?.ModItem is FormCycleItem)
			{
				FormMasks.Toggle(Player, mask);
			}
		}

		// Q turns a cycle item (the Omni Maguus, the Celestial Tablet) to its next form, and
		// Shift + Q to the previous one. In a form the change is immediate and stays within
		// that form's cycle; out of one it picks the form F will call up.
		private void UpdateCycleKey()
		{
			bool keyDown = Main.keyState.IsKeyDown(Keys.Q) && !Main.drawingPlayerChat && !Main.editSign && !Main.editChest;
			bool pressed = keyDown && !wasCycleKey;
			wasCycleKey = keyDown;

			if (switchTimer > 0)
			{
				switchTimer--;
			}

			if (SelectorTimer > 0)
			{
				SelectorTimer--;
			}

			// The cultist uses Q for its planets.
			if (!pressed || Power.Transformed || switchTimer > 0)
			{
				return;
			}

			int cycle = ActiveCycle();

			if (cycle < 0)
			{
				return;
			}

			Element[] forms = FormCycles.Lists[cycle];
			Element current = Active ? Form : CycleSelection[cycle];
			int step = LunaticFormPlayer.SecondStanceHeld ? -1 : 1;
			int index = Math.Max(0, Array.IndexOf(forms, current));
			Element next = forms[(index + step + forms.Length) % forms.Length];

			CycleSelection[cycle] = next;
			SelectorTimer = SelectorTicks;
			switchTimer = SwitchLockout;
			ElementKit kit = ElementKits.Get(next);

			if (Active)
			{
				SwitchForm(next);
			}

			CombatText.NewText(Player.getRect(), kit.Palette.Hot, kit.Name, dramatic: Active);
			SoundEngine.PlaySound(SoundID.Item4 with { Pitch = 0.3f, Volume = 0.6f }, Player.Center);
		}

		// The cycle Q turns: the current form's, when its item is carried; otherwise the one
		// whose item F would use; otherwise any carried one.
		private int ActiveCycle()
		{
			if (Active)
			{
				int own = FormCycles.CycleOf(Form);
				return own >= 0 && CarriesCycle[own] ? own : -1;
			}

			if (FormMasks.Chosen(Player)?.ModItem is FormCycleItem chosen && CarriesCycle[chosen.Cycle])
			{
				return chosen.Cycle;
			}

			return Array.IndexOf(CarriesCycle, true);
		}

		// Changes mage mid-form. The ultimate and the movement technique keep their
		// cooldowns, so switching back and forth cannot refresh them.
		private void SwitchForm(Element element)
		{
			int ultimate = cooldowns[SpellSlots.Ultimate];
			int movement = cooldowns[SpellSlots.Movement];

			Form = element;
			Array.Clear(cooldowns);
			cooldowns[SpellSlots.Ultimate] = ultimate;
			cooldowns[SpellSlots.Movement] = movement;
			MoveTimer = 0;
			Charge = 0f;

			ElementPalette palette = Kit.Palette;
			Common.SpellDistortionSystem.AddPulse(Player.Center, 360f, 30f, 24, palette.Hot, 0.3f);
			Burst(40, 8f);
		}

		public override void SaveData(TagCompound tag)
		{
			for (int i = 0; i < FormCycles.Count; i++)
			{
				tag[FormCycles.SaveKeys[i]] = (int)CycleSelection[i];
			}
		}

		public override void LoadData(TagCompound tag)
		{
			for (int i = 0; i < FormCycles.Count; i++)
			{
				if (tag.ContainsKey(FormCycles.SaveKeys[i]))
				{
					Element saved = (Element)tag.GetInt(FormCycles.SaveKeys[i]);
					CycleSelection[i] = Array.IndexOf(FormCycles.Lists[i], saved) >= 0 ? saved : FormCycles.Defaults[i];
				}
			}
		}

		private void Fly()
		{
			Player.gravity = 0f;
			Player.noFallDmg = true;

			Vector2 input = ReadMoveInput();

			if (Kit.UpdateMovement(this, input))
			{
				return;
			}

			float speed = Kit.FlightSpeed * (1f + FlightBonus) * (LunaticFormPlayer.SecondStanceHeld ? SprintMultiplier : 1f);
			float acceleration = Kit.FlightAcceleration;

			if (input != Vector2.Zero)
			{
				Player.velocity = Vector2.Lerp(Player.velocity, input * speed, acceleration);
				return;
			}

			if (HoverLocked)
			{
				Player.velocity = Vector2.Zero;
				return;
			}

			Player.velocity = Vector2.Lerp(Player.velocity, Vector2.Zero, acceleration);

			if (Player.velocity.LengthSquared() < DriftCutoff * DriftCutoff)
			{
				Player.velocity = Vector2.Zero;
			}
		}

		public Vector2 ReadMoveInput()
		{
			Vector2 input = Vector2.Zero;

			if (Player.controlLeft)
			{
				input.X -= 1f;
			}

			if (Player.controlRight)
			{
				input.X += 1f;
			}

			if (Player.controlUp || Player.controlJump)
			{
				input.Y -= 1f;
			}

			if (Player.controlDown)
			{
				input.Y += 1f;
			}

			return input == Vector2.Zero ? input : Vector2.Normalize(input);
		}

		// Ctrl wins over Alt, and Alt over Shift, when several are held.
		private static int CurrentStance()
		{
			if (LunaticFormPlayer.CorruptedStanceHeld)
			{
				return SpellSlots.Ctrl;
			}

			if (LunaticFormPlayer.WardStanceHeld)
			{
				return SpellSlots.Alt;
			}

			return LunaticFormPlayer.SecondStanceHeld ? SpellSlots.Shift : SpellSlots.None;
		}

		// Cooldowns run down in or out of the form, since tomes share them.
		private void TickCooldowns()
		{
			for (int i = 0; i < cooldowns.Length; i++)
			{
				if (cooldowns[i] > 0)
				{
					cooldowns[i]--;
				}
			}

			if (cooldownHintTimer > 0)
			{
				cooldownHintTimer--;
			}
		}

		// Which elements this character may cast right now: the form it wears, and every
		// element it carries a tome for, in the bag or in the null cultist's grimoire.
		private void UpdateBorrowed()
		{
			borrowed = 0;

			foreach (Item item in Player.inventory)
			{
				if (item?.ModItem is Items.SpellTome tome)
				{
					borrowed |= 1 << (int)tome.Spell.Element;
				}
			}

			foreach (Item item in Player.GetModPlayer<NullLoadout>().Slots)
			{
				if (item?.ModItem is Items.SpellTome tome)
				{
					borrowed |= 1 << (int)tome.Spell.Element;
				}
			}
		}

		// Whether a spell of this element may run for this character.
		public bool CastsAs(Element element)
		{
			return Form == element || (borrowed & (1 << (int)element)) != 0;
		}

		private void UpdateAbilities()
		{
			// Clicking while holding a mask is meant to switch forms, not to attack, and
			// the cultist's time wheel owns the mouse while it is open.
			bool blocked = FormMasks.IsFormMask(Player.HeldItem) || Common.TimeWheelSystem.IsOpen;
			buttonDown[SpellSlots.Left] = Player.controlUseItem && !blocked;
			buttonDown[SpellSlots.Middle] = Main.mouseMiddle && !Main.playerInventory && !blocked;
			buttonDown[SpellSlots.Right] = Player.controlUseTile && !blocked;

			ElementKit kit = Kit;
			SpellAction[] spells = kit.Spells;
			int stance = CurrentStance();

			for (int button = 0; button < SpellSlots.Buttons; button++)
			{
				bool down = buttonDown[button];
				bool pressed = down && !wasButtonDown[button];
				wasButtonDown[button] = down;

				if (pressed)
				{
					latched[button] = SpellSlots.Of(stance, button);
				}

				if (down)
				{
					spells[latched[button]]?.Invoke(this, latched[button], pressed, true);
				}
			}

			bool ultimateKey = Main.keyState.IsKeyDown(Keys.R) && !Main.drawingPlayerChat && !Main.editSign && !Main.editChest;
			bool ultimatePressed = ultimateKey && !wasUltimateKey;
			wasUltimateKey = ultimateKey;

			if (ultimatePressed)
			{
				if (Ready(SpellSlots.Ultimate))
				{
					StartCooldown(SpellSlots.Ultimate, kit.UltimateCooldown);
					PoseSummon(40);
					Main.NewText(kit.UltimateShout, kit.Palette.Hot);
					kit.Ultimate(this);
				}
				else
				{
					CombatText.NewText(Player.getRect(), Color.Gray, $"{CooldownLeft(SpellSlots.Ultimate) / 60 + 1}s");
				}
			}

			UpdateDoubleTap(kit);
		}

		private void UpdateDoubleTap(ElementKit kit)
		{
			if (doubleTapTimer > 0)
			{
				doubleTapTimer--;
			}

			Vector2 tap = FreshDirectionTap();

			if (tap == Vector2.Zero)
			{
				return;
			}

			if (tap != lastTapDirection || doubleTapTimer <= 0)
			{
				lastTapDirection = tap;
				doubleTapTimer = DoubleTapWindow;
				return;
			}

			doubleTapTimer = 0;
			lastTapDirection = Vector2.Zero;

			if (LunaticFormPlayer.SecondStanceHeld)
			{
				if (Ready(SpellSlots.Movement))
				{
					StartCooldown(SpellSlots.Movement, kit.MovementCooldown);
					kit.Movement(this, tap);
				}

				return;
			}

			// A plain double tap up pins the hover in place, like the cultist's.
			if (tap.Y < 0f)
			{
				HoverLocked = !HoverLocked;
				string key = HoverLocked ? "Mods.LunaticMovset.Mages.HoverLocked" : "Mods.LunaticMovset.Mages.HoverFree";
				CombatText.NewText(Player.getRect(), Kit.Palette.Hot, Language.GetTextValue(key));
			}
		}

		private Vector2 FreshDirectionTap()
		{
			Vector2 tap = Vector2.Zero;

			if (Player.controlRight && !wasRight)
			{
				tap = Vector2.UnitX;
			}
			else if (Player.controlLeft && !wasLeft)
			{
				tap = -Vector2.UnitX;
			}
			else if (Player.controlUp && !wasUp)
			{
				tap = -Vector2.UnitY;
			}
			else if (Player.controlDown && !wasDown)
			{
				tap = Vector2.UnitY;
			}

			wasRight = Player.controlRight;
			wasLeft = Player.controlLeft;
			wasUp = Player.controlUp;
			wasDown = Player.controlDown;

			return tap;
		}

		public override void PostUpdateMiscEffects()
		{
			if (lifeStealTimer > 0)
			{
				lifeStealTimer--;
			}

			if (!Active)
			{
				return;
			}

			Kit.UpdatePassive(this);
			UpdateBodyFrame();
		}

		// The mages' own spells take their buffs' crit and armour piercing here, since those
		// projectiles are not fired from items.
		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (proj.ModProjectile is not ElementProjectile)
			{
				return;
			}

			modifiers.ArmorPenetration += ArmorPenetration;

			// Frozen and frostbitten enemies shatter more easily.
			if (ChillBonus > 0f && (target.HasBuff(BuffID.Frostburn2) || target.HasBuff<DeepFreeze>()))
			{
				modifiers.FinalDamage *= 1f + ChillBonus;
			}

			if (CritBonus > 0f && Main.rand.NextFloat(100f) < CritBonus)
			{
				modifiers.SetCrit();
			}
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (proj.ModProjectile is not ElementProjectile)
			{
				return;
			}

			if (HitDebuff > 0)
			{
				target.AddBuff(HitDebuff, HitDebuffTime);
			}

			if (WeakenOnHit)
			{
				target.AddBuff(ModContent.BuffType<global::LunaticMovset.Content.Buffs.LunarWeakness>(), 300);
			}

			if (LifeSteal > 0f)
			{
				StealLife(damageDone * LifeSteal);
			}
		}

		// Healing from damage dealt, throttled so rapid fire cannot refill a bar instantly.
		public void StealLife(float amount)
		{
			if (lifeStealTimer > 0 || Player.statLife >= Player.statLifeMax2 || amount <= 0f)
			{
				return;
			}

			lifeStealTimer = LifeStealInterval;
			Player.Heal(Math.Min(MaxLifeStealPerHit, Math.Max(1, (int)amount)));
		}

		public override bool FreeDodge(Player.HurtInfo info)
		{
			if (!Active)
			{
				return false;
			}

			if (Kit.Invulnerable(this))
			{
				return true;
			}

			if (DodgeChance > 0f && Main.rand.NextFloat() < DodgeChance)
			{
				Player.SetImmuneTimeForAllTypes(Player.longInvince ? 80 : 40);
				CombatText.NewText(Player.getRect(), Kit.Palette.Core, Language.GetTextValue("Mods.LunaticMovset.Mages.Dodge"));
				return true;
			}

			return false;
		}

		// The pyromancer's blessing brings the mage back once instead of dying.
		public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
		{
			int phoenix = ModContent.BuffType<PhoenixBlessing>();

			if (!Player.HasBuff(phoenix))
			{
				return true;
			}

			Player.ClearBuff(phoenix);
			Player.statLife = Player.statLifeMax2 / 2;
			Player.HealEffect(Player.statLifeMax2 / 2);
			Player.SetImmuneTimeForAllTypes(120);
			SoundEngine.PlaySound(SoundID.Item119, Player.Center);
			Common.SpellDistortionSystem.AddPulse(Player.Center, 500f, 40f, 30, ElementPalette.Of(Element.Fire).Hot, 0.4f);

			for (int i = 0; i < 60; i++)
			{
				Dust dust = Dust.NewDustPerfect(Player.Center, DustID.Torch, Main.rand.NextVector2Circular(10f, 10f), 0, Color.White, 2.2f);
				dust.noGravity = true;
			}

			return false;
		}

		// Casting points the hands at the cursor, so the mage turns to face it for as long as
		// a cast or beam pose lasts. Done last in the tick, after movement set the facing.
		public override void PostUpdate()
		{
			if (!Active || Player.whoAmI != Main.myPlayer || (castPose <= 0 && beamPose <= 0))
			{
				return;
			}

			int facing = Main.MouseWorld.X >= Player.Center.X ? 1 : -1;

			if (Player.direction != facing)
			{
				Player.ChangeDir(facing);
			}
		}

		public override void SetControls()
		{
			if (Active)
			{
				Player.controlMount = false;
			}
		}

		// In an elemental form the player's items give way to the form's moveset; only the
		// masks stay usable, to switch or leave forms.
		public override bool CanUseItem(Item item)
		{
			return !Active || FormMasks.IsFormMask(item);
		}

		public override void HideDrawLayers(PlayerDrawSet drawInfo)
		{
			if (Active)
			{
				FormDrawing.HideVanillaBody();
			}
		}

		private void UpdateBodyFrame()
		{
			bool grounded = !HoverLocked && Collision.SolidCollision(Player.position + new Vector2(0f, Player.height), Player.width, 4);
			bool moving = Math.Abs(Player.velocity.X) > MovementThreshold;

			if (wasGrounded && !grounded && Player.velocity.Y < 0f)
			{
				takeoffTimer = TakeoffTicks;
			}

			wasGrounded = grounded;

			if (beamPose > 0)
			{
				beamPose--;
				Animate(BeamFirstFrame, BeamLastFrame, 7);
				return;
			}

			if (castPose > 0)
			{
				castPose--;
				Animate(CastFirstFrame, CastLastFrame, 9);
				return;
			}

			if (summonPose > 0)
			{
				summonPose--;
				Animate(SummonFirstFrame, SummonLastFrame, 8);
				return;
			}

			if (grounded && !moving)
			{
				takeoffTimer = 0;
				SetFrame(GroundedFrame);
				return;
			}

			if (takeoffTimer > 0)
			{
				takeoffTimer--;
				Animate(TakeoffFirstFrame, TakeoffLastFrame, 6);
				return;
			}

			Animate(FloatFirstFrame, FloatLastFrame, 12);
		}

		private void SetFrame(int frame)
		{
			BodyFrame = frame;
			bodyFrameTimer = 0;
		}

		private void Animate(int firstFrame, int lastFrame, int ticksPerFrame)
		{
			if (BodyFrame < firstFrame || BodyFrame > lastFrame)
			{
				SetFrame(firstFrame);
				return;
			}

			if (++bodyFrameTimer >= ticksPerFrame)
			{
				bodyFrameTimer = 0;
				BodyFrame = BodyFrame >= lastFrame ? firstFrame : BodyFrame + 1;
			}
		}

		// Plays a short burst of an element's dust, for casts and techniques.
		public void Burst(int dustType, int count, float speed)
		{
			for (int i = 0; i < count; i++)
			{
				Dust dust = Dust.NewDustPerfect(Player.Center, dustType, Main.rand.NextVector2Circular(speed, speed), 0, Color.White, Main.rand.NextFloat(1.1f, 1.8f));
				dust.noGravity = true;
			}
		}

		public void Burst(int count, float speed)
		{
			Burst(ElementProjectile.DustFor(Form), count, speed);
		}

		public void Sound(SoundStyle style)
		{
			SoundEngine.PlaySound(style, Player.Center);
		}
	}
}
