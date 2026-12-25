// Корзина в Redis: добавление, чтение, удаление. Каждый VU - свой покупатель.
import http from 'k6/http';
import { check } from 'k6';
import { BASE, adminToken, authHeaders, ensureProducts, pick, registerUser } from './lib.js';

export const options = {
  scenarios: {
    basket: {
      executor: 'ramping-vus', startVUs: 5,
      stages: [{ duration: '10s', target: 40 }, { duration: '20s', target: 80 }, { duration: '5s', target: 0 }],
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{name:PUT item}': ['p(95)<150'],
    'http_req_duration{name:GET basket}': ['p(95)<150'],
  },
};

export function setup() {
  return { ids: ensureProducts(adminToken()) };
}

let token;

export default function (data) {
  token = token || registerUser('basket');
  const params = authHeaders(token);
  for (let i = 0; i < 3; i++) {
    const put = http.put(`${BASE}/basket/items/${pick(data.ids)}`, JSON.stringify({ quantity: 1 + (i % 3) }), { ...params, tags: { name: 'PUT item' } });
    check(put, { 'добавили': (x) => x.status === 204 });
  }
  const get = http.get(`${BASE}/basket`, { ...params, tags: { name: 'GET basket' } });
  check(get, { 'корзина не пуста': (x) => x.status === 200 && x.json('lines').length > 0 });
  http.del(`${BASE}/basket`, null, { ...params, tags: { name: 'DELETE basket' } });
}
