// Оформление заказа целиком: корзина -> заказ -> сага (резерв, оплата) -> финальный статус.
// Главное: ответ API быстрый (заказ принят), а ВСЕ заказы доходят до финального статуса в срок.
import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Rate, Trend } from 'k6/metrics';
import exec from 'k6/execution';
import { BASE, FINAL, adminToken, authHeaders, createUsers, ensureProducts, pick } from './lib.js';

const finished = new Rate('orders_reached_final');
const toFinal = new Trend('order_time_to_final_ms', true);
const confirmed = new Counter('orders_confirmed');
const failed = new Counter('orders_failed');

export const options = {
  scenarios: {
    checkout: {
      executor: 'ramping-arrival-rate', startRate: 5, timeUnit: '1s', preAllocatedVUs: 50, maxVUs: 300,
      stages: [{ duration: '10s', target: 20 }, { duration: '20s', target: Number(__ENV.PEAK_RPS || 30) }, { duration: '5s', target: 5 }],
    },
  },
  thresholds: {
    'http_req_duration{name:POST /orders}': ['p(95)<400'],
    http_req_failed: ['rate<0.01'],
    orders_reached_final: ['rate>0.999'],
    order_time_to_final_ms: ['p(95)<10000'],
  },
};

export function setup() {
  // Пул больше maxVUs: два одновременных заказа не окажутся у одного покупателя.
  return { ids: ensureProducts(adminToken()), tokens: createUsers(Number(__ENV.USERS || 400)) };
}

export function placeOrder(data) {
  const token = data.tokens[exec.scenario.iterationInTest % data.tokens.length];
  const params = authHeaders(token);
  for (let i = 0; i < 2; i++)
    http.put(`${BASE}/basket/items/${pick(data.ids)}`, JSON.stringify({ quantity: 1 }), { ...params, tags: { name: 'PUT item' } });

  const key = `k-${__VU}-${__ITER}-${Date.now()}`;
  const order = http.post(`${BASE}/orders`, null, { ...authHeaders(token, { 'Idempotency-Key': key }), tags: { name: 'POST /orders' } });
  const accepted = check(order, { 'заказ принят (202)': (x) => x.status === 202 });
  if (!accepted) return null;

  const id = order.json('id');
  const started = Date.now();
  // Ждём финального статуса опросом. На настоящем клиенте это делает UI, а на проде - push/webhook.
  for (let i = 0; i < 100; i++) {
    const s = http.get(`${BASE}/orders/${id}`, { ...params, tags: { name: 'GET /orders/{id}' } });
    const status = s.json('status');
    if (FINAL.includes(status)) {
      toFinal.add(Date.now() - started);
      finished.add(true);
      (status === 'Confirmed' ? confirmed : failed).add(1);
      return status;
    }
    sleep(0.2);
  }
  finished.add(false);
  return null;
}

export default function (data) {
  placeOrder(data);
}
