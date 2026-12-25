// Резкий скачок: x5 за 5 секунд, затем возврат к норме. Смотрим, восстанавливается ли задержка.
import { adminToken, createUsers, ensureProducts } from './lib.js';
import { placeOrder } from './checkout.js';

export const options = {
  scenarios: {
    spike: {
      executor: 'ramping-arrival-rate', startRate: 10, timeUnit: '1s', preAllocatedVUs: 100, maxVUs: 500,
      stages: [
        { duration: '15s', target: 10 }, { duration: '5s', target: 60 }, { duration: '15s', target: 60 },
        { duration: '5s', target: 10 }, { duration: '20s', target: 10 },
      ],
    },
  },
  thresholds: {
    orders_reached_final: ['rate>0.999'],
    http_req_failed: ['rate<0.02'],
  },
};

export function setup() {
  return { ids: ensureProducts(adminToken()), tokens: createUsers(400) };
}

export default function (data) {
  placeOrder(data);
}
