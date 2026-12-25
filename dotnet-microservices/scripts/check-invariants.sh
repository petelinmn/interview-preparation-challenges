#!/usr/bin/env bash
# Проверки целостности ПОСЛЕ нагрузочного теста: то, что не видно по HTTP-метрикам.
# Предполагает товары с артикулами LT-* (их создают сценарии k6) и контейнер shopms-postgres-1.
# Использование: ./scripts/check-invariants.sh [секунд ожидания, по умолчанию 60]
set -uo pipefail
cd "$(dirname "$0")/.."
WAIT=${1:-60}
export MSYS_NO_PATHCONV=1
PG=${PG_CONTAINER:-shopms-postgres-1}
psql() { docker exec "$PG" psql -U shop -d "$1" -tAc "$2"; }
fail=0
ok()   { echo "OK    $1"; }
bad()  { echo "FAIL  $1"; fail=1; }

echo "Ждём, пока система доработает (до ${WAIT} с): нет незавершённых заказов и пустые очереди..."
for ((i=0; i<WAIT; i++)); do
  open=$(psql ordering "select count(*) from orders where \"Status\" in ('Pending','StockReserved')")
  queued=$(curl -s -u shop:shop_pwd http://127.0.0.1:55673/api/queues | py -3.13 -c "import json,sys; print(sum((q.get('messages') or 0) for q in json.load(sys.stdin) if not q['name'].endswith('.dlq')))" 2>/dev/null || echo 0)
  [[ "$open" == "0" && "$queued" == "0" ]] && break
  sleep 1
done

echo
echo "Заказы по статусам:"; psql ordering "select \"Status\", count(*) from orders group by 1 order by 1"
echo

[[ "$open" == "0" ]] && ok "нет заказов в Pending/StockReserved" || bad "зависших заказов: $open"
[[ "$queued" == "0" ]] && ok "очереди RabbitMQ пусты" || bad "в очередях осталось сообщений: $queued"

dlq=$(curl -s -u shop:shop_pwd http://127.0.0.1:55673/api/queues | py -3.13 -c "import json,sys; print(sum((q.get('messages') or 0) for q in json.load(sys.stdin) if q['name'].endswith('.dlq')))" 2>/dev/null || echo 0)
[[ "$dlq" == "0" ]] && ok "dead-letter очереди пусты" || bad "в dead-letter очередях: $dlq"

reserved=$(psql catalog "select coalesce(sum(\"Reserved\"),0) from products where \"Sku\" like 'LT-%'")
[[ "$reserved" == "0" ]] && ok "резервов остатков не осталось" || bad "остались резервы: $reserved (утечка: компенсации не сработали)"

# Сколько штук должно быть продано: сумма по подтверждённым заказам. Сколько продано на самом деле: начальный остаток минус текущий.
ids=$(psql catalog "select coalesce(string_agg(quote_literal(\"Id\"::text), ','), '') from products where \"Sku\" like 'LT-%'")
[[ -z "$ids" ]] && ids="''"
sold_orders=$(psql ordering "select coalesce(sum(i.\"Quantity\"),0) from order_items i join orders o on o.\"Id\"=i.\"OrderId\" where o.\"Status\"='Confirmed' and i.\"ProductId\"::text in ($ids)")
stock_now=$(psql catalog "select coalesce(sum(\"Stock\"),0) from products where \"Sku\" like 'LT-%'")
count=$(psql catalog "select count(*) from products where \"Sku\" like 'LT-%'")
STOCK=${STOCK:-1000000}
sold_stock=$(( count * STOCK - stock_now ))
[[ "$sold_orders" == "$sold_stock" ]] && ok "проданное по заказам ($sold_orders) = списанное со склада ($sold_stock)" \
  || bad "расхождение: по подтверждённым заказам $sold_orders, со склада списано $sold_stock"

neg=$(psql catalog "select count(*) from products where \"Stock\" < 0 or \"Reserved\" < 0 or \"Reserved\" > \"Stock\"")
[[ "$neg" == "0" ]] && ok "остатки не уходили в минус" || bad "товаров с некорректным остатком: $neg"

dup=$(psql payment "select count(*) from (select \"OrderId\" from payments group by 1 having count(*) > 1) t")
[[ "$dup" == "0" ]] && ok "двойных списаний нет (одна запись оплаты на заказ)" || bad "заказов с несколькими платежами: $dup"

echo
[[ $fail == 0 ]] && echo "ВСЕ ИНВАРИАНТЫ ВЫПОЛНЕНЫ" || echo "ЕСТЬ НАРУШЕНИЯ"
exit $fail
