import unittest

from . import Safe, TemplateError, compile, render


class VariableTests(unittest.TestCase):
    def test_substitution_and_paths(self):
        ctx = {"name": "Ann", "user": {"email": "a@x.io"}, "items": ["x", "y"]}
        self.assertEqual(render("Hi {{ name }}! {{user.email}} {{ items.1 }}", ctx), "Hi Ann! a@x.io y")

    def test_missing_is_empty(self):
        self.assertEqual(render("[{{ nope }}][{{ a.b.c }}][{{ items.9 }}]", {"a": {}, "items": []}), "[][][]")

    def test_attribute_access_and_private_names(self):
        class Box:
            size = 3
            _secret = "hidden"

        self.assertEqual(render("{{ b.size }}|{{ b._secret }}|{{ b.__class__ }}", {"b": Box()}), "3||")

    def test_html_is_escaped_by_default(self):
        self.assertEqual(render("{{ x }}", {"x": '<b>"a" & \'b\'</b>'}),
                         "&lt;b&gt;&quot;a&quot; &amp; &#x27;b&#x27;&lt;/b&gt;")

    def test_safe_marker_and_filter(self):
        self.assertEqual(render("{{ x }}", {"x": Safe("<i>ok</i>")}), "<i>ok</i>")
        self.assertEqual(render("{{ x | safe }}", {"x": "<i>ok</i>"}), "<i>ok</i>")

    def test_non_string_values(self):
        self.assertEqual(render("{{ n }}-{{ f }}-{{ z }}", {"n": 5, "f": 1.5, "z": 0}), "5-1.5-0")


class FilterTests(unittest.TestCase):
    def test_filters_chain(self):
        self.assertEqual(render("{{ n | lower | title }}", {"n": "jOHN sMITH"}), "John Smith")
        self.assertEqual(render("{{ n | upper }}", {"n": "ab"}), "AB")
        self.assertEqual(render("{{ items | length }}", {"items": [1, 2, 3]}), "3")

    def test_default(self):
        self.assertEqual(render('{{ x | default:"-" }}', {}), "-")
        self.assertEqual(render("{{ x | default:0 }}", {}), "0")
        self.assertEqual(render('{{ x | default:"-" }}', {"x": "v"}), "v")
        self.assertEqual(render('{{ x | default:"-" | upper }}', {}), "-")

    def test_unknown_filter(self):
        with self.assertRaisesRegex(TemplateError, "line 2"):
            render("ok\n{{ x | nope }}", {})


class ControlTests(unittest.TestCase):
    def test_for_loop_with_index(self):
        self.assertEqual(render("{% for x in xs %}{{ loop_index }}:{{ x }};{% endfor %}", {"xs": ["a", "b"]}), "1:a;2:b;")

    def test_for_over_missing_or_empty(self):
        self.assertEqual(render("[{% for x in xs %}x{% endfor %}]", {}), "[]")
        self.assertEqual(render("[{% for x in xs %}x{% endfor %}]", {"xs": []}), "[]")

    def test_loop_variable_does_not_leak(self):
        self.assertEqual(render("{% for x in xs %}{{ x }}{% endfor %}|{{ x }}", {"xs": [1, 2]}), "12|")

    def test_context_is_not_modified(self):
        ctx = {"xs": [1], "x": "orig"}
        render("{% for x in xs %}{% endfor %}", ctx)
        self.assertEqual(ctx, {"xs": [1], "x": "orig"})

    def test_if_else_not(self):
        t = compile("{% if ok %}yes{% else %}no{% endif %}|{% if not ok %}neg{% endif %}")
        self.assertEqual(t.render({"ok": True}), "yes|")
        self.assertEqual(t.render({"ok": False}), "no|neg")
        self.assertEqual(t.render({}), "no|neg")
        self.assertEqual(t.render({"ok": []}), "no|neg")

    def test_nesting(self):
        tpl = "{% for u in users %}{% if u.admin %}[{{ u.name }}]{% else %}{{ u.name }}{% endif %}{% endfor %}"
        users = [{"name": "a", "admin": True}, {"name": "b", "admin": False}]
        self.assertEqual(render(tpl, {"users": users}), "[a]b")

    def test_comments_are_removed(self):
        self.assertEqual(render("a{# hidden #}b", {}), "ab")

    def test_multiline_template(self):
        self.assertEqual(render("a\n{% if x %}\nb\n{% endif %}\nc", {"x": 1}), "a\n\nb\n\nc")


class ErrorTests(unittest.TestCase):
    def test_errors_report_the_line(self):
        cases = [
            ("{% for x in xs %}\n\nno end", "line 1"),
            ("a\n{% if x %}\n{% else %}\n{% else %}\n{% endif %}", "line 4"),
            ("{% endfor %}", "line 1"),
            ("x\n{% endif %}", "line 2"),
            ("{{ }}", "line 1"),
            ("{% for x xs %}{% endfor %}", "line 1"),
            ("{% if a %}{% endfor %}", "line 1"),
            ("{% frobnicate %}", "line 1"),
        ]
        for template, fragment in cases:
            with self.subTest(template=template):
                with self.assertRaisesRegex(TemplateError, fragment):
                    compile(template)

    def test_template_error_is_value_error(self):
        self.assertTrue(issubclass(TemplateError, ValueError))
        with self.assertRaises(ValueError):
            compile("{% endif %}")

    def test_compile_once_render_many(self):
        t = compile("Hello {{ n }}")
        self.assertEqual([t.render({"n": i}) for i in range(3)], ["Hello 0", "Hello 1", "Hello 2"])
