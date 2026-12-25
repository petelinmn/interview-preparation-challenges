// Поиск в OpenSearch. Постоянная интенсивность: растёт задержка, а не число запросов, когда система захлёбывается.
import http from 'k6/http';
import { check, sleep } from 'k6';
import { BASE, adminToken, ensureProducts, pick } from './lib.js';

export const options = {
  scenarios: {
    search: { executor: 'constant-arrival-rate', rate: 100, timeUnit: '1s', duration: '30s', preAllocatedVUs: 50, maxVUs: 200 },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<250'],
    checks: ['rate>0.99'],
  },
};

const QUERIES = ['нагрузочный', 'нагруз', 'нагрузочый', 'товар 1', 'создан'];

export function setup() {
  ensureProducts(adminToken());
  // Индексация идёт через Kafka асинхронно: ждём, пока товары появятся в поиске.
  for (let i = 0; i < 30; i++) {
    if ((http.get(`${BASE}/search/products?q=нагрузочный`).json('total') || 0) > 0) break;
    sleep(1);
  }
  // Прогрев: первые запросы идут по холодному JIT и пустым кэшам и искажают p95.
  for (let i = 0; i < 50; i++) http.get(`${BASE}/search/products?q=${encodeURIComponent(QUERIES[i % QUERIES.length])}`);
}

export default function () {
  const r = http.get(`${BASE}/search/products?q=${encodeURIComponent(pick(QUERIES))}&take=10`, { tags: { name: 'GET /search/products' } });
  check(r, { '200': (x) => x.status === 200, 'есть результаты': (x) => x.json('total') > 0 });
}
