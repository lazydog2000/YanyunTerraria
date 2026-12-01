import type { LocalizedText } from './items'

const tuningCacheReward = {
  zh: '打开潮炉调律匣可获得一枚。',
  en: 'Opening a Tidefire Tuning Cache yields one.'
}

export const itemObtaining: Partial<Record<string, LocalizedText>> = {
  GildedShale: { zh: '击败碎砾巡使获得，每次 3–5 个。', en: 'Drops from the Shaleveil Warden, 3–5 per victory.' },
  RampartForgedIron: { zh: '击败断垣守·砾钺获得，每次 4–6 个。', en: 'Drops from Shaleblade, 4–6 per victory.' },
  RimewovenRemnant: { zh: '击败霜衡使·岑白获得，每次 2–4 个。', en: 'Drops from the Rime Arbiter, 2–4 per victory.' },
  ShadowPuppetThread: { zh: '击败皮影·幕落获得，每次 4–6 个。', en: 'Drops from Curtainfall, 4–6 per victory.' },
  TidefireCore: {
    zh: '击败月亮领主后，可在海滩挑战断潮舵匠。首胜获得 7–9 个，之后每次获胜获得 3–5 个。',
    en: 'After Moon Lord, challenge the Breakwater Helmsmith at the beach. The first victory drops 7–9, and later victories drop 3–5.'
  },
  ShadowPuppetTrainingNotes: {
    zh: '击败皮影·幕落获得一份，世界首胜额外获得两份。',
    en: 'Curtainfall drops one, with two additional notes on the world’s first victory.'
  },
  InnerWayNotes: {
    zh: '击败断垣守·砾钺获得一份，世界首胜额外获得两份。',
    en: 'Shaleblade drops one, with two additional notes on the world’s first victory.'
  },
  ChangshengWuxiang: { zh: '世界首次击败皮影·幕落时获得。', en: 'Awarded for the world’s first victory over Curtainfall.' },
  MinghuiTongchen: { zh: '世界首次击败断垣守·砾钺时获得。', en: 'Awarded for the world’s first victory over Shaleblade.' },
  YishuiGe: { zh: '世界首次击败霜衡使·岑白时获得。', en: 'Awarded for the world’s first victory over the Rime Arbiter.' },
  SishiWuchang: { zh: '世界首次击败霜衡使·岑白时获得。', en: 'Awarded for the world’s first victory over the Rime Arbiter.' },
  GuiyanJing: { zh: '世界首次击败碎砾巡使时获得。', en: 'Awarded for the world’s first victory over the Shaleveil Warden.' },
  EdgeTuningStone: tuningCacheReward,
  FocusTuningStone: tuningCacheReward,
  PressureTuningStone: tuningCacheReward,
  RecoveryTuningStone: tuningCacheReward
}
