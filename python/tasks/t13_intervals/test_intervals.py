import unittest

from . import free_slots, has_conflict, max_overlap, merge


class MergeTests(unittest.TestCase):
    def test_merges_overlapping_and_touching(self):
        self.assertEqual(merge([(1, 3), (2, 6), (8, 10), (6, 7)]), [(1, 7), (8, 10)])

    def test_unsorted_and_nested(self):
        self.assertEqual(merge([(5, 6), (1, 10), (2, 3)]), [(1, 10)])

    def test_empty_and_single(self):
        self.assertEqual(merge([]), [])
        self.assertEqual(merge([(1, 2)]), [(1, 2)])

    def test_does_not_mutate_input(self):
        data = [(5, 6), (1, 2)]
        merge(data)
        self.assertEqual(data, [(5, 6), (1, 2)])

    def test_invalid_interval(self):
        for bad in [(3, 3), (5, 1)]:
            with self.assertRaises(ValueError):
                merge([bad])


class FreeSlotsTests(unittest.TestCase):
    def test_between_busy(self):
        self.assertEqual(free_slots([(10, 12), (14, 15)], 9, 18), [(9, 10), (12, 14), (15, 18)])

    def test_unsorted_overlapping_busy(self):
        self.assertEqual(free_slots([(14, 16), (10, 15), (11, 12)], 9, 18), [(9, 10), (16, 18)])

    def test_no_busy_and_fully_busy(self):
        self.assertEqual(free_slots([], 9, 18), [(9, 18)])
        self.assertEqual(free_slots([(0, 24)], 9, 18), [])

    def test_busy_outside_the_day_is_ignored(self):
        self.assertEqual(free_slots([(0, 5), (20, 22)], 9, 18), [(9, 18)])

    def test_touching_day_edges_gives_no_empty_slots(self):
        self.assertEqual(free_slots([(9, 12), (12, 18)], 9, 18), [])


class ConflictTests(unittest.TestCase):
    def test_conflict(self):
        self.assertTrue(has_conflict([(1, 5), (4, 8)]))
        self.assertTrue(has_conflict([(1, 10), (2, 3)]))

    def test_touching_is_not_a_conflict(self):
        self.assertFalse(has_conflict([(1, 3), (3, 5)]))
        self.assertFalse(has_conflict([]))

    def test_max_overlap(self):
        self.assertEqual(max_overlap([(0, 30), (5, 10), (15, 20)]), 2)
        self.assertEqual(max_overlap([(1, 5), (2, 6), (3, 7), (6, 9)]), 3)
        self.assertEqual(max_overlap([(1, 3), (3, 5)]), 1)
        self.assertEqual(max_overlap([]), 0)
