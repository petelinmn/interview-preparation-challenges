"""Сквозная проверка через Gateway: вход админа -> товар -> поиск -> покупатель -> корзина -> заказ -> финальный статус.
Запуск: py -3.13 scripts/smoke.py [http://127.0.0.1:5000/api]. Код возврата 0 - всё хорошо.
"""
import json
import sys
import time
import urllib.error
import urllib.request

BASE = sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:5000/api"


def call(method, path, body=None, token=None, headers=None):
    req = urllib.request.Request(BASE + path, method=method, data=None if body is None else json.dumps(body).encode())
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    for k, v in (headers or {}).items():
        req.add_header(k, v)
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            raw = r.read()
            return r.status, (json.loads(raw) if raw else None)
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode()


def step(name, ok, detail=""):
    print(("OK    " if ok else "FAIL  ") + name + (f"  ({detail})" if detail else ""))
    if not ok:
        sys.exit(1)


stamp = str(int(time.time()))
_, admin = call("POST", "/auth/login", {"email": "admin@shop.local", "password": "admin-dev-password"})
step("админ вошёл", isinstance(admin, dict), "роли: " + str(admin and admin["roles"]))
word = "смоук" + stamp
status, product = call("POST", "/products", {"sku": "SM-" + stamp, "name": word + " чайник", "description": "сквозная проверка", "price": 12.5, "stock": 5}, admin["accessToken"])
step("товар создан", status == 201)

found = None
for _ in range(60):  # индексация идёт через Kafka -> OpenSearch, ждём
    _, page = call("GET", "/search/products?q=" + urllib.request.quote(word))
    if isinstance(page, dict) and page["total"] == 1:
        found = page
        break
    time.sleep(0.5)
step("товар найден поиском (Kafka -> OpenSearch)", found is not None)

_, user = call("POST", "/auth/register", {"email": f"smoke{stamp}@shop.test", "password": "smoke-pass-1"})
token = user["accessToken"]
step("покупатель зарегистрирован", True)
status, _ = call("PUT", f"/basket/items/{product['id']}", {"quantity": 2}, token)
step("товар в корзине (gRPC в каталог)", status == 204)
status, order = call("POST", "/orders", None, token, {"Idempotency-Key": "smoke-" + stamp})
step("заказ принят", status == 202, "id " + order["id"])

final = None
for _ in range(100):
    _, o = call("GET", "/orders/" + order["id"], None, token)
    if o["status"] in ("Confirmed", "Failed", "Cancelled"):
        final = o["status"]
        break
    time.sleep(0.2)
step("сага дошла до финального статуса", final == "Confirmed", str(final))
_, p = call("GET", "/products/" + product["id"])
step("остаток списан (5 -> 3)", p["available"] == 3, "available=" + str(p["available"]))
status, _ = call("GET", "/orders")
step("без токена заказы недоступны (401)", status == 401)
print("\nВСЁ РАБОТАЕТ")
