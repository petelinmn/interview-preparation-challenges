// Общие функции для сценариев k6. Всё идёт через Gateway, как у настоящего клиента.
import http from 'k6/http';
import { check, fail } from 'k6';

export const BASE = __ENV.BASE_URL || 'http://127.0.0.1:5000/api';
// Мок платёжного шлюза управляется напрямую (в бою такой «ручки» нет, это только для тестов).
export const MOCK = __ENV.MOCK_URL || 'http://127.0.0.1:5008';
export const JSON_HEADERS = { 'Content-Type': 'application/json' };
export const PRODUCTS = Number(__ENV.PRODUCTS || 20);
export const STOCK = Number(__ENV.STOCK || 1000000);

export function authHeaders(token, extra = {}) {
  return { headers: { ...JSON_HEADERS, Authorization: `Bearer ${token}`, ...extra } };
}

export function post(path, body, params = { headers: JSON_HEADERS }, tags = {}) {
  return http.post(`${BASE}${path}`, JSON.stringify(body), { ...params, tags });
}

export function login(email, password) {
  const r = post('/auth/login', { email, password });
  check(r, { 'login 200': (x) => x.status === 200 }) || fail(`login ${email}: ${r.status} ${r.body}`);
  return r.json('accessToken');
}

/** Регистрирует нового покупателя и возвращает токен. email уникален в рамках прогона. */
export function registerUser(tag) {
  const email = `lt-${tag}-${__VU}-${__ITER}-${Date.now()}@load.test`;
  const r = post('/auth/register', { email, password: 'load-test-pwd-1' }, { headers: JSON_HEADERS }, { name: 'register' });
  if (r.status !== 201) fail(`register: ${r.status} ${r.body}`);
  return r.json('accessToken');
}

/**
 * Создаёт тестовые товары (один раз, в setup). Артикул с префиксом LT- отличает их от остальных:
 * по нему проверки после теста находят «наши» товары. Повторный запуск переиспользует уже созданные.
 */
export function ensureProducts(adminToken) {
  const ids = [];
  for (let i = 0; i < PRODUCTS; i++) {
    const sku = `LT-${String(i).padStart(3, '0')}`;
    const r = http.post(`${BASE}/products`, JSON.stringify({
      sku, name: `Нагрузочный товар ${i}`, description: 'создан k6', price: 10 + (i % 7) * 5, stock: STOCK,
    }), authHeaders(adminToken));
    if (r.status === 201) ids.push(r.json('id'));
  }
  // уже существующие находим поиском по каталогу
  if (ids.length < PRODUCTS) {
    const list = http.get(`${BASE}/products?take=100`).json('items') || [];
    for (const p of list) if (p.sku.startsWith('LT-') && !ids.includes(p.id)) ids.push(p.id);
  }
  return ids;
}

export function adminToken() {
  return login(__ENV.ADMIN_EMAIL || 'admin@shop.local', __ENV.ADMIN_PASSWORD || 'admin-dev-password');
}

export function pick(arr) {
  return arr[Math.floor(Math.random() * arr.length)];
}

/** Финальные статусы заказа: дальше они не меняются. */
export const FINAL = ['Confirmed', 'Failed', 'Cancelled'];

export function setChaos(settings) {
  const r = http.put(`${MOCK}/chaos`, JSON.stringify(settings), { headers: JSON_HEADERS });
  check(r, { 'chaos set': (x) => x.status === 200 || x.status === 204 });
}

export function resetChaos() {
  http.del(`${MOCK}/chaos`);
}

/**
 * Заводит пул покупателей заранее (в setup). Хэширование пароля (PBKDF2) намеренно дорогое, поэтому регистрация
 * на каждой итерации измеряла бы не оформление заказа, а процессор Identity.
 */
export function createUsers(count) {
  const tokens = [];
  const stamp = Date.now();
  for (let from = 0; from < count; from += 10) {
    const batch = [];
    for (let i = from; i < Math.min(from + 10, count); i++)
      batch.push(['POST', `${BASE}/auth/register`, JSON.stringify({ email: `lt-pool-${stamp}-${i}@load.test`, password: 'load-test-pwd-1' }), { headers: JSON_HEADERS }]);
    for (const r of http.batch(batch)) {
      if (r.status !== 201) fail(`register: ${r.status} ${r.body}`);
      tokens.push(r.json('accessToken'));
    }
  }
  return tokens;
}
