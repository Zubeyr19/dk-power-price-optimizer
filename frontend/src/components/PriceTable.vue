<script setup>
import { computed } from 'vue'

const props = defineProps({
  prices: { type: Array, default: () => [] },
  cheapestHours: { type: Array, default: () => [] },
})

const cheapestKeys = computed(() => new Set(props.cheapestHours.map((h) => h.hourUtc)))

const maxPrice = computed(() =>
  props.prices.reduce((max, p) => Math.max(max, p.priceDkkPerKwh), 0),
)

function formatHour(iso) {
  return new Date(iso).toLocaleTimeString('da-DK', { hour: '2-digit', minute: '2-digit' })
}

function barWidth(value) {
  if (maxPrice.value <= 0) return '0%'
  return `${Math.round((value / maxPrice.value) * 100)}%`
}

function isCheapest(price) {
  return cheapestKeys.value.has(price.hourUtc)
}
</script>

<template>
  <table class="price-table">
    <thead>
      <tr>
        <th>Hour (DK)</th>
        <th>Price (DKK/kWh)</th>
        <th class="price-table__chart">Relative</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="price in prices" :key="price.hourUtc" :class="{ cheapest: isCheapest(price) }">
        <td>{{ formatHour(price.hourDk) }}</td>
        <td class="price-table__value">
          {{ price.priceDkkPerKwh.toFixed(3) }}
          <span v-if="isCheapest(price)" class="tag">cheap</span>
        </td>
        <td class="price-table__chart">
          <div class="bar" :style="{ width: barWidth(price.priceDkkPerKwh) }"></div>
        </td>
      </tr>
    </tbody>
  </table>
</template>

<style scoped>
.price-table {
  width: 100%;
  border-collapse: collapse;
  font-variant-numeric: tabular-nums;
}
.price-table th,
.price-table td {
  text-align: left;
  padding: 0.5rem 0.75rem;
  border-bottom: 1px solid var(--border);
}
.price-table th {
  font-size: 0.75rem;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  color: var(--muted);
}
.price-table__value {
  font-weight: 600;
}
.price-table__chart {
  width: 40%;
}
tr.cheapest td {
  background: var(--accent-soft);
}
.tag {
  margin-left: 0.4rem;
  font-size: 0.7rem;
  font-weight: 700;
  text-transform: uppercase;
  color: var(--accent-strong);
}
.bar {
  height: 10px;
  border-radius: 5px;
  background: var(--accent);
  min-width: 2px;
}
tr.cheapest .bar {
  background: var(--accent-strong);
}
</style>
