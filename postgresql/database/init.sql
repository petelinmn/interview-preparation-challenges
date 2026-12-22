-- Practice database "shop": e-commerce schema for JOINs, window functions, EXPLAIN.
-- Only primary keys exist on purpose: no secondary indexes, no FK indexes.
-- Run:  psql -d shop -f init.sql   (takes ~3-5 min)

\set ON_ERROR_STOP on
SELECT setseed(0.42);   -- reproducible data

DROP TABLE IF EXISTS reviews, payments, order_items, orders, products,
                     categories, customers, countries, employees CASCADE;

-- ---------- schema ----------
CREATE TABLE countries (
    code   char(2) PRIMARY KEY,
    name   text NOT NULL
);

CREATE TABLE customers (
    id           integer PRIMARY KEY,
    email        text NOT NULL,
    full_name    text NOT NULL,
    country_code char(2) NOT NULL REFERENCES countries(code),
    city         text NOT NULL,
    is_vip       boolean NOT NULL,
    referred_by  integer REFERENCES customers(id),   -- self-reference
    created_at   timestamptz NOT NULL
);

CREATE TABLE categories (
    id        integer PRIMARY KEY,
    parent_id integer REFERENCES categories(id),     -- tree for recursive CTE
    name      text NOT NULL
);

CREATE TABLE products (
    id          integer PRIMARY KEY,
    category_id integer NOT NULL REFERENCES categories(id),
    sku         text NOT NULL,
    name        text NOT NULL,
    price       numeric(10,2) NOT NULL,
    active      boolean NOT NULL,
    attrs       jsonb NOT NULL,
    created_at  timestamptz NOT NULL
);

CREATE TABLE orders (
    id           integer PRIMARY KEY,
    customer_id  integer NOT NULL REFERENCES customers(id),
    status       text NOT NULL,        -- new | paid | shipped | delivered | cancelled
    created_at   timestamptz NOT NULL,
    shipped_at   timestamptz,
    total_amount numeric(12,2) NOT NULL DEFAULT 0
);

CREATE TABLE order_items (
    id         integer PRIMARY KEY,
    order_id   integer NOT NULL REFERENCES orders(id),
    product_id integer NOT NULL REFERENCES products(id),
    quantity   integer NOT NULL,
    unit_price numeric(10,2) NOT NULL
);

CREATE TABLE payments (
    id       integer PRIMARY KEY,
    order_id integer NOT NULL REFERENCES orders(id),
    method   text NOT NULL,            -- card | paypal | transfer | crypto
    amount   numeric(12,2) NOT NULL,
    status   text NOT NULL,            -- ok | failed | refunded
    paid_at  timestamptz NOT NULL
);

CREATE TABLE reviews (
    id          integer PRIMARY KEY,
    product_id  integer NOT NULL REFERENCES products(id),
    customer_id integer NOT NULL REFERENCES customers(id),
    rating      smallint NOT NULL,
    body        text NOT NULL,
    created_at  timestamptz NOT NULL
);

CREATE TABLE employees (
    id         integer PRIMARY KEY,
    manager_id integer REFERENCES employees(id),     -- org tree
    full_name  text NOT NULL,
    department text NOT NULL,
    salary     numeric(10,2) NOT NULL,
    hired_at   date NOT NULL
);

-- ---------- data ----------
INSERT INTO countries VALUES
 ('US','United States'),('DE','Germany'),('FR','France'),('GB','United Kingdom'),
 ('PL','Poland'),('ES','Spain'),('IT','Italy'),('NL','Netherlands'),
 ('SE','Sweden'),('JP','Japan'),('BR','Brazil'),('CA','Canada');

-- 100k customers; countries skewed toward the first ones
INSERT INTO customers
SELECT g,
       'user' || g || '@example.com',
       'Customer ' || g,
       (ARRAY['US','DE','FR','GB','PL','ES','IT','NL','SE','JP','BR','CA'])[1 + floor(power(random(), 2) * 12)::int],
       'City ' || (1 + floor(random() * 300))::int,
       random() < 0.05,
       CASE WHEN g > 1000 AND random() < 0.2 THEN (1 + floor(random() * (g - 1)))::int END,
       timestamptz '2022-01-01' + random() * interval '1000 days'
FROM generate_series(1, 100000) g;

-- 3-level category tree: 8 roots, 4 children each, 2 grandchildren each = 104
INSERT INTO categories
SELECT g, NULL, 'Root ' || g FROM generate_series(1, 8) g;
INSERT INTO categories
SELECT 100 + g, 1 + (g - 1) / 4, 'Sub ' || g FROM generate_series(1, 32) g;
INSERT INTO categories
SELECT 200 + g, 100 + 1 + (g - 1) / 2, 'Leaf ' || g FROM generate_series(1, 64) g;

-- 10k products in leaf categories
INSERT INTO products
SELECT g,
       201 + floor(random() * 64)::int,
       'SKU-' || lpad(g::text, 6, '0'),
       'Product ' || g,
       round((5 + power(random(), 3) * 995)::numeric, 2),
       random() > 0.1,
       jsonb_build_object('color', (ARRAY['red','green','blue','black','white'])[1 + floor(random()*5)::int],
                          'weight_g', (50 + floor(random()*5000))::int,
                          'tags', to_jsonb((ARRAY['new','sale','eco','premium','gift'])[1 + floor(random()*5)::int])),
       timestamptz '2021-06-01' + random() * interval '600 days'
FROM generate_series(1, 10000) g;

-- 1M orders; a few heavy customers (skew), statuses skewed
INSERT INTO orders (id, customer_id, status, created_at)
SELECT g,
       1 + floor(power(random(), 2.5) * 100000)::int,
       (ARRAY['delivered','delivered','delivered','delivered','shipped','paid','new','cancelled'])[1 + floor(random()*8)::int],
       timestamptz '2023-01-01' + random() * interval '1095 days'
FROM generate_series(1, 1000000) g;

UPDATE orders SET shipped_at = created_at + random() * interval '5 days'
 WHERE status IN ('shipped','delivered');

-- ~3M items: 1..5 per order, popular products skewed
INSERT INTO order_items
SELECT row_number() OVER (), o.id,
       1 + floor(power(random(), 2) * 10000)::int,
       1 + floor(random() * 4)::int,
       0
-- the count must depend on o.id, else the planner evaluates random() once
FROM orders o, LATERAL generate_series(1, 1 + abs(hashint4(o.id)) % 5) k;

UPDATE order_items i SET unit_price = p.price FROM products p WHERE p.id = i.product_id;

UPDATE orders o SET total_amount = s.total
  FROM (SELECT order_id, sum(quantity * unit_price) total FROM order_items GROUP BY order_id) s
 WHERE s.order_id = o.id;

-- payments: not for 'new' orders and not for ~2% of others (anti-join exercises)
INSERT INTO payments
SELECT row_number() OVER (), o.id,
       (ARRAY['card','card','card','paypal','transfer','crypto'])[1 + floor(random()*6)::int],
       o.total_amount,
       CASE WHEN o.status = 'cancelled' THEN 'refunded'
            WHEN random() < 0.03 THEN 'failed' ELSE 'ok' END,
       o.created_at + random() * interval '2 hours'
FROM orders o
WHERE o.status <> 'new' AND random() > 0.02;

-- 500k reviews
INSERT INTO reviews
SELECT g,
       1 + floor(power(random(), 2) * 10000)::int,
       1 + floor(random() * 100000)::int,
       1 + floor(power(random(), 0.6) * 5)::int,
       'Review text ' || g,
       timestamptz '2023-01-01' + random() * interval '1095 days'
FROM generate_series(1, 500000) g;

-- 300 employees, org tree: 1 CEO, others report to a lower id
INSERT INTO employees
SELECT g,
       CASE WHEN g = 1 THEN NULL ELSE 1 + floor(random() * (g - 1))::int END,
       'Employee ' || g,
       (ARRAY['Engineering','Sales','Support','Finance','HR'])[1 + floor(random()*5)::int],
       round((30000 + random() * 120000)::numeric, 2),
       date '2015-01-01' + floor(random() * 3500)::int
FROM generate_series(1, 300) g;

VACUUM ANALYZE;

SELECT relname AS "table", reltuples::bigint AS approx_rows,
       pg_size_pretty(pg_total_relation_size(oid)) AS size
FROM pg_class WHERE relkind = 'r' AND relnamespace = 'public'::regnamespace
ORDER BY pg_total_relation_size(oid) DESC;
