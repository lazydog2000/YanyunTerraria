# Mystic Arts, Jingyuan & Medicine Boxes

## Combat Mystics

<WikiInfobox
  title="Combat Mystics"
  subtitle="Jingyuan Skills"
  icon="CombatMysticScroll"
  :rows="[
    { label: 'Hotkeys', value: '<code>U</code> Cast · <code>I</code> Switch · <code>Shift+I</code> Swap' },
    { label: 'Slots', value: '1 Starter · 2nd after Wall of Flesh' },
    { label: 'Refinement', value: 'Read a 2nd scroll at Rank 2 world stage' }
  ]"
/>

Use a scroll once to learn Rank 1; use a second copy after reaching the Rank 2 world stage to refine it. Slot 1 is open from the start; Slot 2 unlocks after <VanillaLink en page="Wall_of_Flesh">Wall of Flesh</VanillaLink>. Press **U** to cast, **I** to switch slots, and **Shift + I** near a lit [Boundary Stone](/en/bosses/wardens#boundary-stones) to swap skills.

<div class="yy-clearfix"></div>

| Mystic Art | Rank 1 / Rank 2 Stage | Jingyuan | Effect & Refinement |
| --- | --- | ---: | --- |
| **Toad Leap** | Evil Boss / <VanillaLink en page="Skeletron" /> | 25 | Leap toward cursor and slam for posture damage (Rank 2: wider AoE, **26 → 34** posture). |
| **Void Finger** | <VanillaLink en page="Skeletron" /> / <VanillaLink en page="Wall_of_Flesh">Wall of Flesh</VanillaLink> | 25 | Blink behind nearby enemy for armor-piercing posture strike (Rank 2: **28 → 42** pen, **20 → 27** posture). |
| **Wine Flame** | Skeletron / Wall of Flesh | 30 | Breathe fire and inflict 4s Wine Flame (Rank 2: longer range, **5s** burn). |
| **Drunken Moon** | First Mech / Three Mechs | 25 | 3-hit combo (bonus if Tipsy); detonates your Wine Flame (Rank 2: **4th hit** & stronger burst). |
| **Lion's Roar** | <VanillaLink en page="Plantera" /> / <VanillaLink en page="Golem" /> | 35 | Bell drop knockback + 40% DR for 2s (Rank 2: **50% DR** for 2.5s). |
| **Golden Body** | Plantera / Golem | 40 | Absorbs 80 damage & grants KB immunity for 2.5s (Rank 2: **120** absorb, **3s**). |

<WikiRecipeTable :item-ids="['ToadLeapScroll', 'VoidFingerScroll', 'WineFlameScroll', 'DrunkenMoonScroll', 'LionRoarScroll', 'GoldenBodyScroll']" />

## Exploration Mystics

Hold **L** to open the radial wheel, select a skill, then press **K** at your target.

- **[Wind Sense](/en/systems/inner-ways-and-wind-sense#wind-sense)** (Default): Shares cooldown with **G**.
- **Star Grasp** (Post-<VanillaLink en page="Skeletron" />): Costs 10 Jingyuan (2s CD); pulls ground items, flips switches/levers within 24 tiles, or breaks <VanillaLink en page="Granite_Golem">Granite Golem</VanillaLink> defense.
- **Taiji** (Post-Evil Boss): Costs 12 Jingyuan (3s CD); pushes light enemies or deflects skeleton bones/javelins within 6 tiles, or shakes trees/startles <VanillaLink en page="Goldfish" /> & <VanillaLink en page="Pupfish" /> within 12 tiles out of combat.

<WikiRecipeTable :item-ids="['StarGraspManual', 'TaijiManual']" />

## Jingyuan & Permanent Draughts

Characters start with **100 Jingyuan** (+4 per martial basic hit, +20/+25 on perfect parry, +35 on Curtainfall execution, +8 on Medicine Box heal).
| Draught | Effect |
| --- | --- |
| **Juyuan Draught** (Post-Evil Boss) | Raises max Jingyuan to **120**. |
| **Ningshen Draught** (<VanillaLink en page="Hardmode" />, after Juyuan) | Raises max Jingyuan to **140** and boosts parry Jingyuan restore by **25%**. |

<WikiRecipeTable :item-ids="['JuyuanDraught', 'NingshenDraught']" />

## Medicine Boxes

Shares a **30-second** box cooldown per character (independent of <VanillaLink en page="Potion_Sickness">Potion Sickness</VanillaLink>). Rest at a lit [Boundary Stone](/en/bosses/wardens#boundary-stones) while holding a box to refill it.

| Box | Charges & Heal |
| --- | --- |
| **Clay Medicine Box** | 3 × **45 HP** |
| **Dew Medicine Box** | 4 × **75 HP** |
| **Danxia Medicine Box** | 5 × **110 HP** + clears <VanillaLink en page="Bleeding" /> & <VanillaLink en page="On_Fire!">On Fire!</VanillaLink> |
| **Biluo Medicine Box** | 6 × **150 HP** + 15% DR for 3s |
| **Qiankun Golden Box** | 7 × **200 HP** + **25 Jingyuan** |

<WikiRecipeTable :item-ids="['ClayMedicineBox', 'DewMedicineBox', 'DanxiaMedicineBox', 'BiluoMedicineBox', 'GoldenMedicineBox']" />

<WikiNavbox lang="en" />
