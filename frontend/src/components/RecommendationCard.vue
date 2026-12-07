<script setup>
import { computed } from 'vue'

const props = defineProps({
  result: { type: Object, default: null },
})

const isRunNow = computed(() => props.result?.recommendation === 'RunNow')

function formatHour(iso) {
  if (!iso) return '--'
  return new Date(iso).toLocaleTimeString('da-DK', {
    hour: '2-digit',
    minute: '2-digit',
  })
}

function formatPrice(value) {
  if (value === null || value === undefined) return '--'
  return value.toFixed(3)
}
</script>

<template>
  <section v-if="result" class="card" :class="isRunNow ? 'card--run' : 'card--wait'">
    <div class="badge">{{ isRunNow ? 'Run now' : 'Wait' }}</div>
    <p class="explanation">{{ result.explanation }}</p>

    <div class="stats">
      <div class="stat">
        <span class="stat__label">Current hour</span>
        <span class="stat__value">
          {{ formatHour(result.currentHour?.hourDk) }}
          &middot; {{ formatPrice(result.currentHour?.priceDkkPerKwh) }} DKK/kWh
        </span>
      </div>
      <div class="stat">
        <span class="stat__label">Cheapest upcoming</span>
        <span class="stat__value">
          {{ formatHour(result.bestHour?.hourDk) }}
          &middot; {{ formatPrice(result.bestHour?.priceDkkPerKwh) }} DKK/kWh
        </span>
      </div>
      <div class="stat">
        <span class="stat__label">Potential saving</span>
        <span class="stat__value">{{ formatPrice(result.potentialSavingDkkPerKwh) }} DKK/kWh</span>
      </div>
    </div>

    <div v-if="result.cheapestHours?.length" class="cheapest">
      <span class="cheapest__label">Cheapest hours ahead:</span>
      <span v-for="hour in result.cheapestHours" :key="hour.hourUtc" class="chip">
        {{ formatHour(hour.hourDk) }} &middot; {{ formatPrice(hour.priceDkkPerKwh) }}
      </span>
    </div>
  </section>
</template>

<style scoped>
.card {
  border-radius: 12px;
  padding: 1.25rem 1.5rem;
  border: 1px solid var(--border);
  background: var(--surface);
}
.card--run {
  border-color: #16a34a;
  box-shadow: 0 0 0 1px #16a34a33;
}
.card--wait {
  border-color: #d97706;
  box-shadow: 0 0 0 1px #d9770633;
}
.badge {
  display: inline-block;
  font-weight: 700;
  font-size: 0.8rem;
  letter-spacing: 0.05em;
  text-transform: uppercase;
  padding: 0.2rem 0.6rem;
  border-radius: 999px;
  margin-bottom: 0.75rem;
}
.card--run .badge {
  background: #16a34a;
  color: white;
}
.card--wait .badge {
  background: #d97706;
  color: white;
}
.explanation {
  margin: 0 0 1rem;
  line-height: 1.5;
}
.stats {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.stat {
  display: flex;
  flex-direction: column;
  gap: 0.2rem;
}
.stat__label {
  font-size: 0.75rem;
  color: var(--muted);
  text-transform: uppercase;
  letter-spacing: 0.04em;
}
.stat__value {
  font-weight: 600;
}
.cheapest {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.4rem;
}
.cheapest__label {
  font-size: 0.85rem;
  color: var(--muted);
}
.chip {
  font-size: 0.8rem;
  padding: 0.2rem 0.55rem;
  border-radius: 999px;
  background: var(--accent-soft);
  color: var(--accent-strong);
  font-weight: 600;
}
</style>
