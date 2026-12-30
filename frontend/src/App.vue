<script setup>
import { computed, onMounted, ref } from 'vue'
import { fetchCheapest, fetchTodayPrices } from './api/prices.js'
import PriceTable from './components/PriceTable.vue'
import RecommendationCard from './components/RecommendationCard.vue'

const AREAS = ['DK1', 'DK2']

const area = ref('DK1')
const hours = ref(3)
const prices = ref([])
const cheapest = ref(null)
const loading = ref(false)
const error = ref('')

const hasData = computed(() => prices.value.length > 0)

const averagePrice = computed(() => {
  if (!prices.value.length) return null
  const total = prices.value.reduce((sum, p) => sum + p.priceDkkPerKwh, 0)
  return total / prices.value.length
})

async function load() {
  loading.value = true
  error.value = ''
  try {
    const [todayPrices, cheapestResult] = await Promise.all([
      fetchTodayPrices(area.value),
      fetchCheapest(area.value, hours.value),
    ])
    prices.value = todayPrices
    cheapest.value = cheapestResult
  } catch (err) {
    error.value = err.message ?? 'Something went wrong while loading prices.'
    prices.value = []
    cheapest.value = null
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <main class="app">
    <header class="app__header">
      <h1>Danish Power Price Optimizer</h1>
      <p class="subtitle">
        Live electricity spot prices from Energi Data Service. Find the cheapest
        hours to run your appliances.
      </p>
    </header>

    <section class="controls">
      <div class="control">
        <label for="area">Price area</label>
        <select id="area" v-model="area" @change="load">
          <option v-for="option in AREAS" :key="option" :value="option">{{ option }}</option>
        </select>
      </div>
      <div class="control">
        <label for="hours">Cheapest hours</label>
        <input id="hours" v-model.number="hours" type="number" min="1" max="24" @change="load" />
      </div>
      <button class="refresh" :disabled="loading" @click="load">
        {{ loading ? 'Loading...' : 'Refresh' }}
      </button>
    </section>

    <p v-if="error" class="error">{{ error }}</p>

    <RecommendationCard v-if="cheapest" :result="cheapest" />

    <section v-if="hasData" class="prices">
      <div class="prices__header">
        <h2>Today in {{ area }}</h2>
        <span v-if="averagePrice !== null" class="average">
          Average {{ averagePrice.toFixed(3) }} DKK/kWh
        </span>
      </div>
      <PriceTable :prices="prices" :cheapest-hours="cheapest?.cheapestHours ?? []" />
    </section>

    <p v-else-if="!loading && !error" class="empty">No price data available for today yet.</p>

    <footer class="app__footer">
      Data: Energi Data Service (DayAheadPrices). Hourly averages of 15-minute prices, converted from DKK/MWh to DKK/kWh.
    </footer>
  </main>
</template>

<style scoped>
.app {
  max-width: 820px;
  margin: 0 auto;
  padding: 2rem 1.25rem 3rem;
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}
.app__header h1 {
  margin: 0 0 0.35rem;
  font-size: 1.8rem;
}
.subtitle {
  margin: 0;
  color: var(--muted);
  line-height: 1.5;
}
.controls {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  gap: 1rem;
}
.control {
  display: flex;
  flex-direction: column;
  gap: 0.3rem;
}
.control label {
  font-size: 0.75rem;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  color: var(--muted);
}
.control select,
.control input {
  padding: 0.45rem 0.6rem;
  border-radius: 8px;
  border: 1px solid var(--border);
  background: var(--surface);
  color: inherit;
  font-size: 0.95rem;
}
.refresh {
  padding: 0.5rem 1.1rem;
  border-radius: 8px;
  border: none;
  background: var(--accent);
  color: white;
  font-weight: 600;
  cursor: pointer;
}
.refresh:disabled {
  opacity: 0.6;
  cursor: progress;
}
.prices__header {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  margin-bottom: 0.5rem;
}
.prices__header h2 {
  margin: 0;
  font-size: 1.2rem;
}
.average {
  color: var(--muted);
  font-size: 0.9rem;
}
.error {
  color: #dc2626;
  background: #dc26261a;
  border: 1px solid #dc262655;
  padding: 0.6rem 0.9rem;
  border-radius: 8px;
  margin: 0;
}
.empty {
  color: var(--muted);
}
.app__footer {
  margin-top: 1rem;
  font-size: 0.8rem;
  color: var(--muted);
  border-top: 1px solid var(--border);
  padding-top: 1rem;
}
</style>
