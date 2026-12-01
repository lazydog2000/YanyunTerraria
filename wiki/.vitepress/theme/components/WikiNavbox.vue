<script setup lang="ts">
import { computed } from 'vue'
import { withBase } from 'vitepress'

const props = defineProps<{
  lang?: 'zh' | 'en'
}>()

const isEn = computed(() => props.lang === 'en')

const title = computed(() =>
  isEn.value ? 'Yanyun Journal Mod · Compendium Navigation' : '燕云江湖模组 · 百科总导航'
)

const rows = computed(() =>
  isEn.value
    ? [
        {
          group: 'Items',
          links: [
            { text: 'Item index', href: '/en/items/' },
            { text: 'Weapons', href: '/en/items/category/weapons/' },
            { text: 'Accessories', href: '/en/items/category/accessories/' },
            { text: 'Consumables', href: '/en/items/category/consumables/' },
            { text: 'Crafting materials', href: '/en/items/category/materials/' },
            { text: 'Miscellaneous', href: '/en/items/category/misc/' }
          ]
        },
        {
          group: 'Getting Started',
          links: [
            { text: 'Controls & Rules', href: '/en/guide/getting-started' },
            { text: 'Forging & Tuning', href: '/en/weapons/' }
          ]
        },
        {
          group: 'Martial schools',
          links: [
            { text: 'School index', href: '/en/weapons/schools' },
            { text: 'Zun', href: '/en/weapons/classic-schools#zun' },
            { text: 'Dust', href: '/en/weapons/classic-schools#dust' },
            { text: 'Lin', href: '/en/weapons/classic-schools#lin' },
            { text: 'Yu', href: '/en/weapons/classic-schools#yu' },
            { text: 'Yi', href: '/en/weapons/classic-schools#yi' },
            { text: 'Hong', href: '/en/weapons/classic-schools#hong' },
            { text: 'Shadow', href: '/en/weapons/paired-schools#shadow' },
            { text: 'Thunder', href: '/en/weapons/paired-schools#thunder' },
            { text: 'Might', href: '/en/weapons/paired-schools#might' },
            { text: 'Balance', href: '/en/weapons/paired-schools#balance' },
            { text: 'Gale', href: '/en/weapons/paired-schools#gale' },
            { text: 'Kite', href: '/en/weapons/paired-schools#kite' }
          ]
        },
        {
          group: 'Progression',
          links: [
            { text: 'Inner Ways', href: '/en/systems/inner-ways-and-wind-sense#inner-ways' },
            { text: 'Wind Sense', href: '/en/systems/inner-ways-and-wind-sense#wind-sense' },
            { text: 'Combat Mystics', href: '/en/systems/mystics-and-medicine#combat-mystics' },
            { text: 'Exploration Mystics', href: '/en/systems/mystics-and-medicine#exploration-mystics' },
            { text: 'Medicine Boxes', href: '/en/systems/mystics-and-medicine#medicine-boxes' },
            { text: 'Movement Pendants', href: '/en/systems/accessories' }
          ]
        },
        {
          group: 'Wardens',
          links: [
            { text: 'Curtainfall', href: '/en/bosses/wardens#_1-curtainfall-forest' },
            { text: 'Shaleblade', href: '/en/bosses/wardens#_2-shaleblade-rampart-warden-dungeon-sandy-wasteland' },
            { text: 'Rime Arbiter', href: '/en/bosses/wardens#_3-rime-arbiter-·-cen-bai-snow-night-forest' },
            { text: 'Shaleveil Warden', href: '/en/bosses/wardens#_4-shaleveil-warden-desert-outside-jungle-temple' },
            { text: 'Breakwater Helmsmith', href: '/en/bosses/wardens#_5-breakwater-helmsmith-ocean-beach' },
            { text: 'Bloodied Trials', href: '/en/bosses/wardens#bloodied-trials' }
          ]
        }
      ]
    : [
        {
          group: '物品',
          links: [
            { text: '物品总览', href: '/items/' },
            { text: '武器', href: '/items/category/weapons/' },
            { text: '配饰', href: '/items/category/accessories/' },
            { text: '消耗品', href: '/items/category/consumables/' },
            { text: '制作材料', href: '/items/category/materials/' },
            { text: '杂项', href: '/items/category/misc/' }
          ]
        },
        {
          group: '基础与锻造',
          links: [
            { text: '键位与进度', href: '/guide/getting-started' },
            { text: '江湖手札与调律', href: '/weapons/' }
          ]
        },
        {
          group: '武学流派',
          links: [
            { text: '流派目录', href: '/weapons/schools' },
            { text: '樽系', href: '/weapons/classic-schools#樽系-近战连击与饮酒强化' },
            { text: '尘系', href: '/weapons/classic-schools#尘系-伞镖共鸣与聚怪' },
            { text: '霖系', href: '/weapons/classic-schools#霖系-团队治疗与护体' },
            { text: '玉系', href: '/weapons/classic-schools#玉系-滞骨浮空与繁花弹幕' },
            { text: '翊系', href: '/weapons/classic-schools#翊系-团队增益与御风飞鼓' },
            { text: '虹系', href: '/weapons/classic-schools#虹系-蓄力剑气与流云枪势' },
            { text: '鸣金·影', href: '/weapons/paired-schools#鸣金·影' },
            { text: '鸣金·霆', href: '/weapons/paired-schools#鸣金·霆' },
            { text: '裂石·威', href: '/weapons/paired-schools#裂石·威' },
            { text: '裂石·钧', href: '/weapons/paired-schools#裂石·钧' },
            { text: '破竹·风', href: '/weapons/paired-schools#破竹·风' },
            { text: '破竹·鸢', href: '/weapons/paired-schools#破竹·鸢' }
          ]
        },
        {
          group: '养成与奇术',
          links: [
            { text: '十三本心法', href: '/systems/inner-ways-and-wind-sense#心法系统' },
            { text: '听风辨位', href: '/systems/inner-ways-and-wind-sense#听风辨位' },
            { text: '战斗奇术', href: '/systems/mystics-and-medicine#战斗奇术' },
            { text: '探索奇术', href: '/systems/mystics-and-medicine#探索奇术' },
            { text: '江湖药匣', href: '/systems/mystics-and-medicine#江湖药匣' },
            { text: '身法佩饰', href: '/systems/accessories' }
          ]
        },
        {
          group: '界碑与镇守',
          links: [
            { text: '皮影·幕落', href: '/bosses/wardens#_1-皮影·幕落-森林' },
            { text: '断垣守·砾钺', href: '/bosses/wardens#_2-断垣守·砾钺-地牢外-沙质荒原' },
            { text: '霜衡使·岑白', href: '/bosses/wardens#_3-霜衡使·岑白-雪原-夜间森林' },
            { text: '碎砾巡使', href: '/bosses/wardens#_4-碎砾巡使-沙漠-神庙外' },
            { text: '断潮舵匠', href: '/bosses/wardens#_5-断潮舵匠-海滩' },
            { text: '浴血试剑', href: '/bosses/wardens#浴血试剑' }
          ]
        }
      ]
)
</script>

<template>
  <nav class="yy-navbox" :aria-label="isEn ? 'Wiki navigation' : '百科导航'">
    <div class="yy-navbox-header">{{ title }}</div>
    <div v-for="row in rows" :key="row.group" class="yy-navbox-row">
      <div class="yy-navbox-group">{{ row.group }}</div>
      <div class="yy-navbox-items">
        <template v-for="(item, idx) in row.links" :key="item.href">
          <a :href="withBase(item.href)">{{ item.text }}</a>
          <span v-if="idx < row.links.length - 1" aria-hidden="true" style="opacity: 0.4">·</span>
        </template>
      </div>
    </div>
  </nav>
</template>
