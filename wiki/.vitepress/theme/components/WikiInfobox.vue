<script setup lang="ts">
import { computed } from 'vue'
import { withBase } from 'vitepress'

export type InfoboxRow =
  | { label: string; value: string; slot?: never }
  | { label: string; slot: string; value?: never }

const props = defineProps<{
  title: string
  subtitle?: string
  icon?: string
  rows: InfoboxRow[]
}>()

const spriteSrc = computed(() =>
  props.icon ? withBase(`/sprites/${props.icon}.png`) : ''
)
</script>

<template>
  <aside class="yy-infobox">
    <div class="yy-infobox-title">{{ title }}</div>
    <div v-if="subtitle" class="yy-infobox-subtitle">{{ subtitle }}</div>
    <div v-if="spriteSrc" class="yy-infobox-sprite-wrap">
      <img class="yy-infobox-sprite" :src="spriteSrc" :alt="title" />
    </div>
    <table class="yy-infobox-rows">
      <tbody>
        <tr v-for="row in rows" :key="row.label">
          <td class="yy-infobox-label">{{ row.label }}</td>
          <td v-if="row.slot"><slot :name="row.slot" /></td>
          <td v-else v-html="row.value" />
        </tr>
      </tbody>
    </table>
  </aside>
</template>
