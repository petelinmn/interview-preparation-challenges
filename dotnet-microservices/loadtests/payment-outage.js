// Падение платёжного шлюза посреди нагрузки: заказы должны завершаться (отказом), а не зависать;
// резервы остатков - возвращаться. После теста запусти scripts/check-invariants.sh.
import { sleep } from 'k6';
import { adminToken, createUsers, ensureProducts, resetChaos, setChaos } from './lib.js';
import { placeOrder } from './checkout.js';

export const options = {
  scenarios: {
    checkout: {
      executor: 'constant-arrival-rate', rate: 15, timeUnit: '1s', duration: '60s', preAllocatedVUs: 50, maxVUs: 300,
    },
    // Отдельный «сценарий» включает аварию через 15 с и снимает через 30 с.
    outage: { executor: 'shared-iterations', vus: 1, iterations: 1, exec: 'outage' },
  },
  thresholds: {
    http_req_failed: ['rate<0.05'],
    orders_reached_final: ['rate>0.999'],
  },
};

export function setup() {
  resetChaos();
  return { ids: ensureProducts(adminToken()), tokens: createUsers(400) };
}

export default function (data) {
  placeOrder(data);
}

export function outage() {
  sleep(15);
  setChaos({ latencyMs: 50, jitterMs: 0, failureRate: 1.0, timeoutRate: 0, timeoutMs: 30000 });
  sleep(30);
  resetChaos();
}

export function teardown() {
  resetChaos();
}
