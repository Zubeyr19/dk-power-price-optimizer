# Danish Power Price Optimizer

A small full-stack app that pulls live Danish electricity spot prices from the
public [Energi Data Service](https://www.energidataservice.dk/) API, shows the
cheapest hours for a chosen price area (DK1 or DK2), and gives a simple
"run now vs. wait" recommendation plus the N cheapest upcoming hours.

No API key is required: the Energi Data Service datasets are free and open.

## What it does

- Fetches the day-ahead spot prices for a price area (DK1 = western Denmark,
  DK2 = eastern Denmark). The market uses 15-minute periods, which are averaged
  into hourly prices.
- Converts the raw prices (DKK per MWh) into the consumer unit DKK per kWh.
- Highlights the cheapest upcoming hours and tells you whether to start a load
  now or wait for a cheaper window, including the potential saving.
- A clean Vue frontend shows today's prices as a table with a relative-price
  bar and the cheapest hours highlighted.

## Stack

| Layer    | Technology                                             |
| -------- | ------------------------------------------------------ |
| Backend  | C# / ASP.NET Core 8 Web API, typed `HttpClient`        |
| Tests    | xUnit                                                  |
| Frontend | Vue 3 + Vite                                           |
| Data     | Energi Data Service "DayAheadPrices" dataset (no auth) |

### Backend design

- `EnergiDataServicePriceFeed` is a typed `HttpClient` that fetches and parses
  the dataset, converting the query bounds to Danish local time as the API
  expects.
- `CachingPriceSource` keeps the result in memory for 10 minutes. The API rejects
  frequent requests with HTTP 429, so one upstream call covers both price areas
  for today and tomorrow. If a refresh fails, the previous prices are served.
- `IPriceSource` and `IPriceFeed` are the seams; tests inject fakes and never
  touch the network.
- `DayAheadPricesParser` is pure parsing logic (JSON -> normalised hourly prices):
  averaging the 15-minute prices, the MWh-to-kWh conversion and skipping records
  with no DKK price.
- `PriceCalculator` is pure analysis logic: it selects the cheapest upcoming
  hours and produces the run-now-vs-wait recommendation.
- `PriceQueryService` wires the source and calculator together and owns the
  notion of "today" in Danish local time (via an injectable `TimeProvider`).

## API

The backend listens on `http://localhost:5080` by default.

| Endpoint                               | Description                                                   |
| -------------------------------------- | ------------------------------------------------------------- |
| `GET /api/prices?area=DK1`             | Today's hourly prices (DKK/kWh) for the area.                 |
| `GET /api/cheapest?area=DK1&hours=3`   | The N cheapest upcoming hours plus a recommendation.          |
| `GET /swagger`                         | Swagger UI (Development environment).                         |

`area` must be `DK1` or `DK2`; `hours` must be between 1 and 24.

Example `cheapest` response (trimmed):

```json
{
  "priceArea": "DK1",
  "cheapestHours": [
    { "hourDk": "2026-01-15T03:00:00", "priceDkkPerKwh": 0.2516 }
  ],
  "currentHour": { "hourDk": "2026-01-15T06:00:00", "priceDkkPerKwh": 0.8123 },
  "bestHour": { "hourDk": "2026-01-15T03:00:00", "priceDkkPerKwh": 0.2516 },
  "recommendation": "Wait",
  "explanation": "Waiting for 03:00 at 0.252 DKK/kWh saves ...",
  "potentialSavingDkkPerKwh": 0.5607
}
```

## Running it

### Prerequisites

- [.NET SDK 8.0](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/)

### Backend

```bash
dotnet run --project src/DkPowerPriceOptimizer.Api
```

The API starts on `http://localhost:5080`. Open `http://localhost:5080/swagger`
to explore the endpoints.

### Frontend

```bash
cd frontend
npm install
npm run dev
```

Vite serves the app on `http://localhost:5173` and proxies `/api` requests to
the backend on port 5080, so run the backend first.

To build the production bundle:

```bash
cd frontend
npm run build
```

### Tests

```bash
dotnet test
```

The test suite covers the JSON parsing (hourly averaging, unit conversion, null
handling and the repeated hour when daylight saving time ends), the cheapest-hours
and recommendation logic, the request-URL construction, the cache, and the query
service against a fake price source.

## Docker

A `docker-compose.yml` builds and runs both services:

```bash
docker compose up --build
```

- API: `http://localhost:5080`
- Frontend: `http://localhost:8080` (nginx serves the built app and proxies
  `/api` to the backend)

## Project layout

```
.
├── src/DkPowerPriceOptimizer.Api      # ASP.NET Core Web API
│   ├── Controllers                    # REST endpoints
│   ├── Models                         # DTOs and domain models
│   └── Services                       # price feed, cache, parser, calculator
├── tests/DkPowerPriceOptimizer.Tests  # xUnit tests + fixtures + fakes
└── frontend                           # Vue 3 + Vite app
```
