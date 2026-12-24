# Урок 3. Агрегаты и `GROUP BY`

Время: ~45 минут. Схема и запуск: [README](../README.md).

## C# → SQL

| LINQ | SQL |
|---|---|
| `.Count()` | `count(*)` |
| `.Count(x => x.IsVip)` | `count(*) FILTER (WHERE is_vip)` |
| `.Sum(x => x.Total)`, `.Average`, `.Min`, `.Max` | `sum(total)`, `avg(total)`, `min`, `max` |
| `.GroupBy(x => x.Status).Select(g => new { g.Key, N = g.Count() })` | `SELECT status, count(*) FROM orders GROUP BY status` |
| `.GroupBy(...).Where(g => g.Count() > 10)` | `... GROUP BY ... HAVING count(*) > 10` |
| `string.Join(", ", names)` | `string_agg(name, ', ')` |
| `.ToList()` внутри группы | `array_agg(x)`, `jsonb_agg(x)` |
| `.Any()`, `.All()` | `bool_or(cond)`, `bool_and(cond)` |
| `.Distinct().Count()` | `count(DISTINCT x)` |

## Главное

**Агрегат сворачивает группу строк в одно значение.** Без `GROUP BY` вся таблица — одна группа (результат ровно одна строка, даже если таблица пуста: `count(*)` = 0, а `sum` = `NULL`).

**Правило `GROUP BY`:** каждая колонка в `SELECT`, не обёрнутая в агрегат, должна быть в `GROUP BY` (или функционально зависеть от первичного ключа, который в нём есть). Иначе ошибка `must appear in the GROUP BY clause`.

**`WHERE` против `HAVING`.** `WHERE` фильтрует **строки до** группировки (и работает с индексами); `HAVING` фильтрует **группы после** агрегации. Условие без агрегата пиши в `WHERE`: так отбрасывается больше раньше.

**`count(*)` против `count(x)` против `count(DISTINCT x)`:** все строки / строки с не-`NULL` в `x` / различные не-`NULL` значения. `sum`/`avg` по пустому набору или набору из одних `NULL` дают `NULL`, поэтому `COALESCE(sum(x), 0)`. `avg` по `integer` возвращает `numeric` (без усечения).

**`FILTER (WHERE ...)`** — условная агрегация в одном проходе (замена `SUM(CASE WHEN ... THEN 1 ELSE 0 END)`): `count(*) FILTER (WHERE status = 'paid')`. Так делают «сводные» отчёты: несколько метрик за один скан таблицы.

**Группировка по выражению** допустима: `GROUP BY date_trunc('month', created_at)`; в `ORDER BY` и `GROUP BY` можно ссылаться на псевдоним или номер колонки (`GROUP BY 1` — удобно в `psql`, в коде лучше имена).

**Порядок строк** после `GROUP BY` не определён: добавляй `ORDER BY`.

**`ROLLUP` / `CUBE` / `GROUPING SETS`** добавляют итоговые строки (`NULL` в колонке означает «итого»).

## Примеры

Количество заказов по статусам и общая сумма:

```sql
SELECT status,
       count(*)                        AS orders,
       round(avg(total_amount), 2)     AS avg_total,
       sum(total_amount)               AS revenue
FROM orders
GROUP BY status
ORDER BY status;
```

Результат:

```text
  status   | orders | avg_total |   revenue
-----------+--------+-----------+--------------
 cancelled | 124941 |   1887.63 | 235842803.90
 delivered | 500263 |   1889.15 | 945071855.52
 new       | 125109 |   1884.28 | 235740361.28
 paid      | 124792 |   1889.34 | 235774473.04
 shipped   | 124895 |   1887.61 | 235753667.77
(5 rows)
```

`HAVING`: страны с более чем 10 000 клиентов.

```sql
SELECT country_code, count(*) AS customers
FROM customers
GROUP BY country_code
HAVING count(*) > 10000
ORDER BY customers DESC;
```

Результат:

```text
 country_code | customers
--------------+-----------
 US           |     28763
 DE           |     11790
(2 rows)
```

Несколько метрик за один проход (`FILTER`) и список значений:

```sql
SELECT count(*)                                   AS orders,
       count(*) FILTER (WHERE status = 'paid')     AS paid,
       count(*) FILTER (WHERE status = 'cancelled') AS cancelled,
       round(100.0 * count(*) FILTER (WHERE status = 'cancelled') / count(*), 1) AS cancelled_pct
FROM orders;
```

Результат:

```text
 orders  |  paid  | cancelled | cancelled_pct
---------+--------+-----------+---------------
 1000000 | 124792 |    124941 |          12.5
(1 row)
```

```sql
SELECT customer_id,
       count(*)                     AS orders,
       string_agg(status, ',' ORDER BY id) AS statuses,
       array_agg(id ORDER BY id)    AS ids
FROM orders
WHERE customer_id IN (42, 43)
GROUP BY customer_id
ORDER BY customer_id;
```

Результат:

```text
 customer_id | orders |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    statuses                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                ids
-------------+--------+--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------+-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
          42 |    429 | delivered,shipped,shipped,delivered,delivered,delivered,delivered,paid,cancelled,delivered,delivered,delivered,delivered,shipped,delivered,delivered,delivered,delivered,new,paid,shipped,new,delivered,delivered,delivered,shipped,delivered,delivered,delivered,delivered,delivered,paid,delivered,delivered,delivered,delivered,paid,cancelled,paid,delivered,delivered,delivered,delivered,delivered,delivered,shipped,delivered,paid,delivered,delivered,delivered,delivered,shipped,delivered,shipped,delivered,cancelled,paid,delivered,delivered,delivered,new,cancelled,delivered,new,cancelled,delivered,delivered,new,new,cancelled,delivered,shipped,new,delivered,new,delivered,shipped,new,new,cancelled,paid,paid,delivered,cancelled,delivered,delivered,shipped,delivered,delivered,delivered,shipped,shipped,cancelled,shipped,delivered,delivered,shipped,paid,delivered,shipped,paid,delivered,delivered,delivered,new,cancelled,cancelled,delivered,new,delivered,delivered,delivered,paid,cancelled,new,shipped,delivered,paid,cancelled,delivered,delivered,delivered,delivered,shipped,delivered,new,cancelled,shipped,delivered,new,delivered,shipped,delivered,paid,paid,delivered,cancelled,paid,paid,new,paid,shipped,paid,delivered,delivered,delivered,delivered,delivered,delivered,delivered,paid,delivered,delivered,delivered,paid,new,new,cancelled,delivered,delivered,delivered,new,delivered,delivered,paid,paid,delivered,cancelled,delivered,delivered,delivered,delivered,paid,cancelled,delivered,delivered,shipped,cancelled,cancelled,shipped,shipped,cancelled,delivered,delivered,paid,shipped,new,delivered,delivered,paid,cancelled,delivered,new,delivered,delivered,delivered,delivered,delivered,delivered,delivered,delivered,delivered,cancelled,cancelled,shipped,delivered,delivered,delivered,delivered,delivered,new,cancelled,delivered,delivered,cancelled,paid,paid,delivered,delivered,delivered,cancelled,delivered,cancelled,delivered,delivered,delivered,paid,shipped,delivered,delivered,delivered,shipped,delivered,delivered,paid,paid,delivered,delivered,new,delivered,delivered,paid,paid,new,cancelled,delivered,cancelled,delivered,cancelled,paid,new,delivered,new,delivered,delivered,delivered,delivered,delivered,shipped,delivered,shipped,delivered,delivered,paid,delivered,delivered,cancelled,delivered,new,delivered,shipped,new,delivered,delivered,shipped,delivered,delivered,paid,paid,cancelled,delivered,delivered,paid,paid,new,shipped,delivered,delivered,cancelled,cancelled,delivered,paid,shipped,delivered,paid,delivered,delivered,shipped,delivered,new,delivered,new,shipped,delivered,cancelled,cancelled,delivered,paid,paid,paid,delivered,paid,delivered,cancelled,paid,delivered,delivered,cancelled,delivered,delivered,cancelled,paid,new,delivered,delivered,new,shipped,delivered,cancelled,delivered,delivered,delivered,delivered,paid,delivered,delivered,paid,delivered,cancelled,new,delivered,paid,delivered,paid,delivered,shipped,shipped,delivered,cancelled,cancelled,shipped,cancelled,delivered,delivered,new,cancelled,shipped,delivered,paid,paid,delivered,new,paid,paid,delivered,shipped,delivered,new,cancelled,delivered,delivered,delivered,shipped,delivered,shipped,delivered,delivered,cancelled,delivered,paid,new,new,cancelled,cancelled,new,delivered,shipped,paid,new,delivered,delivered,delivered,new,delivered,delivered,delivered,paid,delivered,delivered,delivered,delivered,delivered,shipped,delivered,paid,delivered,cancelled,shipped,delivered,delivered,delivered,cancelled,cancelled,cancelled,paid,delivered,new,delivered,delivered,paid,delivered,delivered,shipped,delivered,delivered,delivered,delivered,delivered | {304,812,1032,1594,4291,4551,5643,7336,7413,9457,14444,16609,18638,24764,25301,25985,28724,31480,31614,37912,40336,41988,44117,45752,46038,47789,49150,52499,61463,64996,65132,65415,65958,67662,68372,69417,73320,73514,75987,85759,88931,89356,91197,91522,91850,94774,99142,100683,101744,105490,107238,110161,118641,118714,121484,121582,125517,127860,129216,133370,136951,138744,139440,149050,149121,150875,154232,155021,159316,159480,159886,168123,168162,168624,172534,175205,178919,180562,180920,185411,187171,187622,188951,192503,193235,197382,197755,198391,198399,209438,214322,218315,219519,220686,222947,223553,224323,224582,225691,229956,230507,235621,237692,243124,246270,247118,247383,249676,249817,253843,254181,254985,261919,265560,270287,271331,271337,274040,274245,274853,275395,280042,284421,285741,286764,286772,286928,290084,290795,296246,297548,297647,302028,302181,307778,308798,309693,311047,312012,316535,322774,324077,329262,331696,331778,332257,332983,334146,339511,359503,366035,368681,370357,372910,382688,382741,389774,393921,397169,398577,399306,399424,404077,404397,404849,410947,411338,411981,414280,415087,417764,419444,420638,425038,425355,426796,429160,435477,435576,437271,437730,440074,440676,441992,443142,445145,454503,455041,457606,458394,459110,462854,465795,469125,473009,474786,474926,476250,477245,478665,485915,487943,492884,494206,495367,495530,496815,498821,499559,500365,508358,511075,512226,513307,516381,520634,529157,530031,533788,533932,534146,534476,536858,539184,539792,540521,541545,542952,543040,546952,550330,559130,559616,560017,569988,575060,576406,576810,580086,580501,580922,581872,582156,585006,588506,588758,590568,591861,596098,597933,600475,602367,603983,605238,607369,608247,610485,612092,612368,617075,625988,632509,635908,636517,637953,638258,642020,642060,644586,645695,646854,650233,650638,654249,657660,658625,659026,659350,660900,661964,668659,673632,674318,674699,675982,677688,682063,682982,683086,683877,684735,689873,690086,691831,694445,698059,701723,707261,707421,707819,712565,712904,714897,720176,720643,724807,726925,727960,728232,731304,733643,739536,743959,747251,747711,747850,751761,751765,754161,755269,756296,757285,757355,759808,760452,765417,769043,769984,773006,776712,776887,777626,778405,784882,787548,788617,790052,790426,792828,798438,799911,805856,807268,809658,813345,814384,814794,816680,818613,819258,820860,822778,825984,826315,829565,832919,833312,835701,836655,838749,846686,847474,850410,850619,851204,852439,856942,857619,857919,862377,862994,865211,865554,865935,866730,867501,873946,875899,877362,878521,878996,881183,881591,885403,886058,886174,890218,891648,895565,897992,901053,908978,909317,909404,911397,921019,921287,924628,930107,930336,933496,937184,938612,938989,943573,944239,945564,946592,947366,948653,950937,953324,955523,956849,959069,961269,966948,967189,968641,977665,977739,982086,988258,988727,990171,996936,998001,999406,999866}
          43 |    425 | delivered,shipped,shipped,delivered,delivered,paid,delivered,new,shipped,delivered,delivered,shipped,delivered,paid,new,delivered,delivered,shipped,cancelled,shipped,new,cancelled,delivered,shipped,delivered,new,cancelled,shipped,shipped,new,paid,delivered,delivered,delivered,delivered,new,delivered,cancelled,delivered,delivered,new,new,shipped,shipped,delivered,delivered,delivered,delivered,cancelled,new,delivered,paid,delivered,cancelled,delivered,delivered,delivered,paid,shipped,delivered,cancelled,paid,cancelled,delivered,delivered,delivered,paid,delivered,shipped,shipped,shipped,delivered,new,delivered,paid,delivered,paid,cancelled,delivered,delivered,delivered,shipped,shipped,delivered,paid,cancelled,new,delivered,shipped,delivered,delivered,shipped,cancelled,paid,shipped,paid,shipped,new,delivered,shipped,delivered,new,paid,delivered,cancelled,paid,delivered,delivered,delivered,delivered,paid,cancelled,delivered,delivered,shipped,new,cancelled,cancelled,shipped,cancelled,delivered,cancelled,paid,delivered,shipped,delivered,shipped,cancelled,new,delivered,delivered,cancelled,delivered,delivered,paid,delivered,delivered,delivered,delivered,cancelled,delivered,paid,delivered,delivered,cancelled,cancelled,delivered,delivered,shipped,delivered,new,delivered,paid,delivered,delivered,shipped,delivered,new,delivered,paid,cancelled,delivered,delivered,delivered,paid,cancelled,shipped,paid,delivered,shipped,delivered,delivered,delivered,delivered,delivered,cancelled,delivered,delivered,paid,delivered,delivered,delivered,paid,delivered,new,delivered,delivered,new,delivered,delivered,delivered,delivered,delivered,delivered,new,delivered,delivered,shipped,cancelled,paid,cancelled,delivered,delivered,shipped,cancelled,new,shipped,cancelled,paid,delivered,delivered,delivered,cancelled,paid,delivered,delivered,shipped,delivered,delivered,delivered,shipped,delivered,delivered,delivered,new,paid,delivered,delivered,cancelled,paid,delivered,paid,paid,delivered,delivered,new,shipped,new,shipped,delivered,shipped,delivered,paid,shipped,delivered,paid,paid,paid,shipped,delivered,cancelled,delivered,delivered,new,cancelled,delivered,new,delivered,delivered,delivered,delivered,paid,new,delivered,shipped,delivered,cancelled,cancelled,delivered,shipped,cancelled,delivered,new,cancelled,paid,delivered,delivered,paid,shipped,delivered,new,shipped,new,delivered,shipped,cancelled,delivered,delivered,delivered,delivered,cancelled,shipped,delivered,paid,paid,delivered,delivered,shipped,delivered,delivered,paid,delivered,new,cancelled,cancelled,delivered,delivered,new,delivered,shipped,new,shipped,paid,delivered,paid,delivered,delivered,delivered,delivered,delivered,shipped,new,new,delivered,delivered,new,delivered,delivered,delivered,paid,new,shipped,new,delivered,cancelled,shipped,delivered,delivered,paid,delivered,shipped,delivered,cancelled,shipped,cancelled,delivered,cancelled,delivered,cancelled,cancelled,paid,delivered,delivered,new,delivered,delivered,delivered,delivered,cancelled,delivered,paid,new,new,paid,paid,delivered,new,new,delivered,new,delivered,shipped,delivered,new,delivered,cancelled,shipped,delivered,paid,delivered,shipped,cancelled,cancelled,cancelled,delivered,delivered,new,shipped,delivered,shipped,cancelled,cancelled,delivered,delivered,cancelled,cancelled,delivered,delivered,delivered,delivered,delivered,new,new,delivered,new,delivered,paid,delivered,cancelled,new,paid,delivered,shipped,shipped,cancelled,delivered,delivered,paid,shipped,cancelled,delivered,delivered,cancelled,delivered,paid                                                                            | {605,678,967,8771,13006,14119,14693,22984,23366,23734,30453,33373,39032,40306,56494,63604,68879,70208,72151,72382,72493,73328,73562,74551,77299,78716,83935,86233,87542,93348,96405,97621,98434,98451,101371,101494,103024,103282,103597,107374,107921,111101,111425,112786,119329,120071,122905,123566,124473,129521,135636,136753,137039,144268,144998,145290,146346,148077,151399,152870,156864,157016,157187,161274,162084,163020,164775,165974,166412,179492,180973,183239,183980,184723,184752,185869,186659,187278,192200,193321,199005,199125,202123,203301,203799,204782,207519,213410,214486,217847,228285,231336,232480,233153,233180,236566,238275,240550,241191,243040,243824,245449,246468,246675,247178,254970,256549,257397,261066,263362,269186,272199,275706,275928,277698,278710,279645,282591,284438,287783,287924,292341,303739,304256,308119,310230,310308,317415,320646,322638,326353,329683,330471,333480,333933,336246,336466,338909,345751,348030,348455,350141,352347,352619,356595,359034,360579,360605,361656,362466,362527,362914,363478,367940,369008,371147,373438,376466,380060,381059,383535,385314,386872,390186,390798,393893,401255,402374,403684,408493,415185,416674,417109,418122,420989,421983,425840,428891,432143,432359,439209,441310,446716,447230,449228,456148,458227,458369,458988,459154,461429,462441,463704,466503,468807,472362,473155,476524,478437,478999,480593,481885,483950,484847,485735,485988,488829,491721,493350,495759,497454,497893,504007,505144,507339,508194,512635,513444,515351,516541,519188,519294,520312,520706,521822,523570,527009,528827,536130,536255,540483,540896,543505,543980,545423,548176,548760,550203,554418,556015,560842,563464,567338,567862,570495,572173,574301,574666,574881,586162,588318,588856,590348,590805,592970,595772,600233,604075,605719,605758,606854,608388,610299,611988,613241,614455,615329,617007,618072,619097,624799,625556,625837,626476,627281,635670,635911,641016,652916,652919,652978,653746,654455,655221,655568,661625,663397,667309,668455,669391,671359,673774,678624,681445,682653,683451,694948,703587,706471,714066,714322,719411,720399,721465,722863,723481,729305,733335,740682,744406,745082,745138,746475,747813,749993,750099,754565,758880,761780,766286,766345,766975,771684,776009,776479,776862,777883,778388,778402,779040,784263,785628,785832,789546,790860,800331,801731,803211,805797,806367,809932,812904,814054,818898,819336,819621,826793,831754,832478,832853,835064,836670,837302,839304,840028,840810,842201,843930,848807,849411,851907,852745,853168,853277,858571,861153,862338,876892,877031,877952,879551,882041,883021,883354,884573,885982,887267,888897,894162,894253,895496,896177,899259,899537,902300,905130,906610,908051,909945,910593,915059,915803,916515,921778,927244,927451,931151,932882,939969,941362,945414,946955,947373,950445,954360,956350,957171,961521,964252,964392,964425,965213,965742,966703,968522,974201,977662,983863,985849,991099,991942,993733,994317,997503,998402}
(2 rows)
```

Агрегат без строк:

```sql
SELECT count(*) AS cnt, sum(total_amount) AS total, max(total_amount) AS top
FROM orders
WHERE status = 'no_such_status';
```

Результат:

```text
 cnt | total | top
-----+-------+-----
   0 |       |
(1 row)
```

Ошибка группировки:

```sql
SELECT status, customer_id, count(*) FROM orders GROUP BY status;
```

Результат:

```text
ERROR:  column "orders.customer_id" must appear in the GROUP BY clause or be used in an aggregate function
LINE 1: SELECT status, customer_id, count(*) FROM orders GROUP BY st...
                       ^
```

Итоги через `ROLLUP`:

```sql
SELECT status, count(*) AS orders
FROM orders
GROUP BY ROLLUP (status)
ORDER BY status NULLS LAST;
```

Результат:

```text
  status   | orders
-----------+---------
 cancelled |  124941
 delivered |  500263
 new       |  125109
 paid      |  124792
 shipped   |  124895
           | 1000000
(6 rows)
```

## Упражнения

### 1. Сводка по клиентам
Выведи по странам: код, число клиентов, число VIP, процент VIP (1 знак). Только страны, где клиентов больше 5000, по убыванию числа клиентов.

<details><summary>Решение</summary>

```sql
SELECT country_code,
       count(*)                                         AS customers,
       count(*) FILTER (WHERE is_vip)                   AS vip,
       round(100.0 * count(*) FILTER (WHERE is_vip) / count(*), 1) AS vip_pct
FROM customers
GROUP BY country_code
HAVING count(*) > 5000
ORDER BY customers DESC, country_code;
```

Результат:

```text
 country_code | customers | vip  | vip_pct
--------------+-----------+------+---------
 US           |     28763 | 1443 |     5.0
 DE           |     11790 |  607 |     5.1
 FR           |      9096 |  438 |     4.8
 GB           |      7806 |  392 |     5.0
 PL           |      6678 |  316 |     4.7
 ES           |      6258 |  317 |     5.1
 IT           |      5682 |  294 |     5.2
 NL           |      5297 |  256 |     4.8
(8 rows)
```
</details>

### 2. Выручка по месяцам 2025 года
Для заказов со статусами `paid`, `shipped`, `delivered` за 2025 год выведи по месяцам: месяц (первое число), число заказов и выручку. Отсортируй по месяцу.

<details><summary>Решение</summary>

```sql
SELECT date_trunc('month', created_at)::date AS month,
       count(*)                              AS orders,
       sum(total_amount)                     AS revenue
FROM orders
WHERE status IN ('paid', 'shipped', 'delivered')
  AND created_at >= '2025-01-01' AND created_at < '2026-01-01'
GROUP BY 1
ORDER BY 1;
```

Результат:

```text
   month    | orders |   revenue
------------+--------+-------------
 2025-01-01 |  21125 | 39996085.68
 2025-02-01 |  19028 | 35964095.54
 2025-03-01 |  21449 | 40402156.13
 2025-04-01 |  20575 | 39003373.54
 2025-05-01 |  21282 | 40077157.25
 2025-06-01 |  20748 | 38891100.89
 2025-07-01 |  21139 | 39964375.97
 2025-08-01 |  21423 | 40251588.04
 2025-09-01 |  20570 | 39361417.86
 2025-10-01 |  21226 | 39874556.50
 2025-11-01 |  20770 | 39183780.16
 2025-12-01 |  20558 | 38909823.48
(12 rows)
```

Условие по дате идёт в `WHERE` (до группировки), а не в `HAVING`. `GROUP BY 1` — группировка по первой колонке `SELECT`.
</details>

### 3. Самые активные клиенты
Найди клиентов, у которых больше 25 заказов; выведи `customer_id` и число заказов (по убыванию, затем по `customer_id`), не более 5 строк. Сколько таких клиентов всего?

<details><summary>Решение</summary>

```sql
SELECT customer_id, count(*) AS orders
FROM orders
GROUP BY customer_id
HAVING count(*) > 25
ORDER BY orders DESC, customer_id
LIMIT 5;
```

Результат:

```text
 customer_id | orders
-------------+--------
           1 |  10129
           2 |   3160
           3 |   2325
           4 |   1889
           5 |   1638
(5 rows)
```

```sql
SELECT count(*) AS heavy_customers
FROM (SELECT customer_id FROM orders GROUP BY customer_id HAVING count(*) > 25) t;
```

Результат:

```text
 heavy_customers
-----------------
            4798
(1 row)
```

Условие на агрегат возможно только в `HAVING`. Подсчёт групп делается подзапросом (`count(*)` над результатом группировки).
</details>

### 4. Разные виды счётчика
Для таблицы `payments`: всего строк, строк с известным методом, число различных методов, число различных заказов с платежом. Затем выручку по методам для успешных (`status = 'ok'`) платежей.

<details><summary>Решение</summary>

```sql
SELECT count(*)                  AS payments,
       count(method)             AS with_method,
       count(DISTINCT method)    AS methods,
       count(DISTINCT order_id)  AS orders_paid
FROM payments;
```

Результат:

```text
 payments | with_method | methods | orders_paid
----------+-------------+---------+-------------
   857325 |      857325 |       4 |      857325
(1 row)
```

```sql
SELECT method, count(*) AS payments, sum(amount) AS amount
FROM payments
WHERE status = 'ok'
GROUP BY method
ORDER BY amount DESC;
```

Результат:

```text
  method  | payments |    amount
----------+----------+--------------
 card     |   356174 | 672811529.16
 crypto   |   119201 | 225735185.82
 paypal   |   119094 | 225219248.08
 transfer |   118490 | 223645114.44
(4 rows)
```

Здесь у каждого заказа ровно один платёж, поэтому `payments` и `orders_paid` совпадают; в реальных системах у заказа бывает несколько попыток оплаты, и тогда числа различаются. `count(DISTINCT ...)` считает уникальные значения, а `count(method)` пропускает `NULL`.
</details>

### 5. Условная сводка в одну строку
Одним запросом: число товаров, число активных, число неактивных, средняя цена активных, максимальная цена неактивных. (Подсказка: `FILTER`.)

<details><summary>Решение</summary>

```sql
SELECT count(*)                                  AS products,
       count(*) FILTER (WHERE active)            AS active,
       count(*) FILTER (WHERE NOT active)        AS inactive,
       round(avg(price) FILTER (WHERE active), 2) AS avg_active_price,
       max(price) FILTER (WHERE NOT active)      AS max_inactive_price
FROM products;
```

Результат:

```text
 products | active | inactive | avg_active_price | max_inactive_price
----------+--------+----------+------------------+--------------------
    10000 |   8945 |     1055 |           249.96 |             998.04
(1 row)
```

Альтернатива без `FILTER` — `CASE` внутри агрегата: `avg(CASE WHEN active THEN price END)` (`NULL` пропускается).
</details>

### 6. Итоги с подытогами
Выведи число заказов по паре (`status`, год создания) и добавь подытоги по статусу и общий итог (`ROLLUP`). Для читаемости замени `NULL` итоговых строк на `'ALL'`.

<details><summary>Решение</summary>

```sql
SELECT COALESCE(status, 'ALL')                         AS status,
       COALESCE(extract(year FROM created_at)::text, 'ALL') AS year,
       count(*)                                         AS orders
FROM orders
WHERE status IN ('paid', 'new')
GROUP BY ROLLUP (status, extract(year FROM created_at))
ORDER BY status, year;
```

Результат:

```text
 status | year | orders
--------+------+--------
 ALL    | ALL  | 249901
 new    | 2023 |  41844
 new    | 2024 |  42048
 new    | 2025 |  41217
 new    | ALL  | 125109
 paid   | 2023 |  41602
 paid   | 2024 |  41662
 paid   | 2025 |  41528
 paid   | ALL  | 124792
(9 rows)
```

Строка `ALL / ALL` — общий итог, `paid / ALL` — подытог по статусу. Если в данных бывает настоящий `NULL`, отличай итоговые строки функцией `GROUPING(col)`.
</details>
