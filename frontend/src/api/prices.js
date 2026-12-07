// Thin client for the Danish Power Price Optimizer API.
// The base URL defaults to same-origin (dev uses the Vite proxy); override it
// at build time with VITE_API_BASE for a deployed backend on another host.
const API_BASE = import.meta.env.VITE_API_BASE ?? ''

async function getJson(path) {
  const response = await fetch(`${API_BASE}${path}`)
  if (!response.ok) {
    let detail = ''
    try {
      const body = await response.json()
      detail = body?.error ? `: ${body.error}` : ''
    } catch {
      // Non-JSON error body; ignore.
    }
    throw new Error(`Request failed (${response.status})${detail}`)
  }
  return response.json()
}

export function fetchTodayPrices(area) {
  return getJson(`/api/prices?area=${encodeURIComponent(area)}`)
}

export function fetchCheapest(area, hours) {
  return getJson(`/api/cheapest?area=${encodeURIComponent(area)}&hours=${hours}`)
}
