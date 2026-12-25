// Чтение каталога: кэш в Redis против БД. Анонимные запросы, без записи.
import http from 'k6/http';
import { check } from 'k6';
import { BASE, adminToken, ensureProducts, pick } from './lib.js';

export const options = {
  scenarios: {
    browse: {
      executor: 'ramping-vus', startVUs: 5,
      stages: [{ duration: '10s', target: 50 }, { duration: '20s', target: 100 }, { duration: '5s', target: 0 }],
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.005'],
    http_req_duration: ['p(95)<150'],
  },
};

export function setup() {
  return { ids: ensureProducts(adminToken()) };
}

export default function (data) {
  const r = http.get(`${BASE}/products/${pick(data.ids)}`, { tags: { name: 'GET /products/{id}' } });
  check(r, { 'товар найден': (x) => x.status === 200 });
  const list = http.get(`${BASE}/products?take=20`, { tags: { name: 'GET /products' } });
  check(list, { 'список 200': (x) => x.status === 200 });
}
