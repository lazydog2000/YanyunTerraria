<script setup lang="ts">
import { computed, ref, useId } from 'vue'

const props = defineProps<{
  isEnglish: boolean
}>()

const dialog = ref<HTMLDialogElement>()
const dialogTitleId = `yy-ack-title-${useId()}`
const people = ['小荷少康', '易亘空']
const buttonLabel = computed(() => props.isEnglish ? 'Acknowledgments' : '鸣谢')
const dialogTitle = computed(() => props.isEnglish ? 'Acknowledgments' : '鸣谢名单')
const closeLabel = computed(() => props.isEnglish ? 'Close' : '关闭')

function openDialog() {
  dialog.value?.showModal()
}
</script>

<template>
  <button
    class="yy-ack-trigger"
    type="button"
    aria-haspopup="dialog"
    @click="openDialog"
  >
    {{ buttonLabel }}
  </button>

  <dialog
    ref="dialog"
    class="yy-ack-dialog"
    :aria-labelledby="dialogTitleId"
  >
    <div class="yy-ack-header">
      <h1 :id="dialogTitleId">{{ dialogTitle }}</h1>
      <form method="dialog">
        <button class="yy-ack-close" type="submit" autofocus>
          {{ closeLabel }}
        </button>
      </form>
    </div>
    <ul class="yy-ack-people" role="list">
      <li v-for="person in people" :key="person">{{ person }}</li>
    </ul>
  </dialog>
</template>

<style scoped>
.yy-ack-trigger,
.yy-ack-close {
  border: 0;
  background: transparent;
  color: var(--yy-link);
  cursor: pointer;
  font: inherit;
  text-decoration: underline;
  text-decoration-color: color-mix(in srgb, currentColor 35%, transparent);
  text-underline-offset: 0.16em;
}

.yy-ack-trigger {
  display: inline-flex;
  min-height: 24px;
  align-items: center;
  margin-inline-start: 0.55rem;
  padding: 0;
}

.yy-ack-trigger:hover,
.yy-ack-close:hover {
  color: var(--yy-link-hover);
  text-decoration-color: currentColor;
}

.yy-ack-trigger:focus-visible,
.yy-ack-close:focus-visible {
  outline: 2px solid var(--vp-c-brand-1);
  outline-offset: 3px;
}

.yy-ack-dialog {
  width: min(28rem, calc(100vw - 2rem));
  max-width: none;
  padding: 0;
  border: 1px solid var(--yy-border);
  border-radius: 8px;
  background: var(--yy-paper);
  color: var(--yy-ink);
  box-shadow: 0 20px 60px rgb(18 24 18 / 24%);
}

.yy-ack-dialog::backdrop {
  overflow: hidden;
  background: rgb(16 22 17 / 45%);
  overscroll-behavior: contain;
}

.yy-ack-dialog:modal {
  overscroll-behavior: contain;
}

.yy-ack-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1rem 1.2rem;
  border-bottom: 1px solid var(--yy-border-soft);
  background: var(--yy-panel);
}

.yy-ack-header h1 {
  margin: 0;
  color: var(--yy-ink);
  font-size: 1.2rem;
  font-weight: 650;
}

.yy-ack-close {
  min-height: 2.5rem;
  padding: 0.4rem 0.55rem;
  border-radius: 4px;
  white-space: nowrap;
}

.yy-ack-people {
  display: grid;
  gap: 0.65rem;
  margin: 0;
  padding: 1.2rem 1.4rem 1.4rem;
  list-style: none;
}

.yy-ack-people li {
  padding: 0.7rem 0.85rem;
  border: 1px solid var(--yy-border-soft);
  border-radius: 4px;
  background: var(--yy-panel);
}
</style>
