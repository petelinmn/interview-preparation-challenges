import unittest

from . import CycleError, parallel_levels, resolve_order


class ResolveOrderTests(unittest.TestCase):
    def test_simple_chain(self):
        self.assertEqual(resolve_order({"c": ["b"], "b": ["a"], "a": []}), ["a", "b", "c"])

    def test_dependencies_come_first(self):
        deps = {"app": ["lib", "util"], "lib": ["core"], "util": ["core"], "core": []}
        order = resolve_order(deps)
        for task, requires in deps.items():
            for dep in requires:
                self.assertLess(order.index(dep), order.index(task))

    def test_lexicographic_tie_break(self):
        self.assertEqual(resolve_order({"d": ["a"], "c": ["a"], "b": ["a"], "a": []}), ["a", "b", "c", "d"])

    def test_unknown_dependency_becomes_a_task(self):
        self.assertEqual(resolve_order({"a": ["x"]}), ["x", "a"])

    def test_empty(self):
        self.assertEqual(resolve_order({}), [])

    def test_independent_tasks_sorted(self):
        self.assertEqual(resolve_order({"b": [], "a": [], "c": []}), ["a", "b", "c"])

    def test_cycle_reports_its_path(self):
        with self.assertRaises(CycleError) as ctx:
            resolve_order({"a": ["b"], "b": ["c"], "c": ["a"], "d": []})
        cycle = ctx.exception.cycle
        self.assertEqual(cycle[0], cycle[-1])
        self.assertEqual(set(cycle), {"a", "b", "c"})
        self.assertIsInstance(ctx.exception, ValueError)

    def test_self_dependency(self):
        with self.assertRaises(CycleError) as ctx:
            resolve_order({"a": ["a"]})
        self.assertEqual(ctx.exception.cycle, ["a", "a"])

    def test_cycle_not_reachable_from_first_node(self):
        with self.assertRaises(CycleError):
            resolve_order({"z": [], "a": ["b"], "b": ["a"]})


class LevelsTests(unittest.TestCase):
    def test_levels(self):
        deps = {"app": ["lib", "util"], "lib": ["core"], "util": ["core"], "core": [], "docs": []}
        self.assertEqual(parallel_levels(deps), [["core", "docs"], ["lib", "util"], ["app"]])

    def test_level_is_longest_path(self):
        self.assertEqual(parallel_levels({"c": ["a", "b"], "b": ["a"], "a": []}), [["a"], ["b"], ["c"]])

    def test_cycle(self):
        with self.assertRaises(CycleError):
            parallel_levels({"a": ["b"], "b": ["a"]})

    def test_empty(self):
        self.assertEqual(parallel_levels({}), [])
