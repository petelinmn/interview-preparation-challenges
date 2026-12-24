import unittest
from datetime import date
from decimal import Decimal

from . import best_product_per_region, monthly_totals, read_sales, revenue_by_region

CSV = """date,region,product,qty,price
2024-01-05,North,Apple,10,1.10
2024-01-20,South,Pear,5,2.00
2024-02-01,North,Pear,2,2.00
2024-02-02,South,"Fig, dried",3,10.00
bad,North,Apple,1,1.00
2024-02-03,North,Apple,x,1.00
2024-02-03,North,Apple,1
2024-02-03, North , Apple ,1, 1.00
"""


class ReadTests(unittest.TestCase):
    def test_reads_valid_rows_and_skips_bad(self):
        sales = read_sales(CSV)
        self.assertEqual(len(sales), 5)
        self.assertEqual(sales[0].date, date(2024, 1, 5))
        self.assertEqual(sales[0].price, Decimal("1.10"))

    def test_quoted_commas_and_trimming(self):
        sales = read_sales(CSV)
        self.assertEqual(sales[3].product, "Fig, dried")
        self.assertEqual((sales[4].region, sales[4].product), ("North", "Apple"))

    def test_header_only_and_empty(self):
        self.assertEqual(read_sales("date,region,product,qty,price\n"), [])
        self.assertEqual(read_sales(""), [])


class ReportTests(unittest.TestCase):
    def setUp(self):
        self.sales = read_sales(CSV)

    def test_revenue_is_exact_decimal_and_sorted(self):
        result = revenue_by_region(self.sales)
        self.assertEqual(result, {"South": Decimal("40.00"), "North": Decimal("16.00")})
        self.assertEqual(list(result), ["South", "North"])
        self.assertIsInstance(result["North"], Decimal)

    def test_best_product(self):
        self.assertEqual(best_product_per_region(self.sales), {"North": "Apple", "South": "Fig, dried"})

    def test_best_product_ties_by_name(self):
        sales = read_sales("date,region,product,qty,price\n2024-01-01,R,B,1,5\n2024-01-01,R,A,1,5\n")
        self.assertEqual(best_product_per_region(sales), {"R": "A"})

    def test_monthly(self):
        self.assertEqual(monthly_totals(self.sales), {"2024-01": Decimal("21.00"), "2024-02": Decimal("35.00")})
        self.assertEqual(list(monthly_totals(self.sales)), ["2024-01", "2024-02"])

    def test_no_float_rounding_errors(self):
        sales = read_sales("date,region,product,qty,price\n2024-01-01,R,A,3,0.10\n")
        self.assertEqual(revenue_by_region(sales)["R"], Decimal("0.30"))

    def test_empty(self):
        self.assertEqual(revenue_by_region([]), {})
        self.assertEqual(monthly_totals([]), {})
