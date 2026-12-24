import unittest

from . import HttpError, Router


def make():
    router = Router()

    @router.route("GET", "/")
    def index():
        return "index"

    @router.route("GET", "/users")
    def users():
        return "users"

    @router.route("GET", "/users/{id}")
    def user(id):
        return f"user:{id}"

    @router.route("GET", "/users/me")
    def me():
        return "me"

    @router.route("POST", "/users")
    def create():
        return "created"

    @router.route("GET", "/users/{id}/posts/{post_id:int}")
    def post(id, post_id):
        return (id, post_id)

    @router.route("GET", "/fail")
    def fail():
        raise HttpError(418, "teapot")

    @router.route("GET", "/crash")
    def crash():
        raise RuntimeError("secret internals")

    return router


class RouterTests(unittest.TestCase):
    def setUp(self):
        self.router = make()

    def test_static_and_root(self):
        self.assertEqual(self.router.dispatch("GET", "/"), (200, "index"))
        self.assertEqual(self.router.dispatch("GET", "/users"), (200, "users"))

    def test_trailing_slash_and_query_string(self):
        self.assertEqual(self.router.dispatch("GET", "/users/"), (200, "users"))
        self.assertEqual(self.router.dispatch("GET", "/users?x=1"), (200, "users"))

    def test_path_params(self):
        self.assertEqual(self.router.dispatch("GET", "/users/42"), (200, "user:42"))

    def test_static_beats_param(self):
        self.assertEqual(self.router.dispatch("GET", "/users/me"), (200, "me"))

    def test_typed_param(self):
        self.assertEqual(self.router.dispatch("GET", "/users/7/posts/12"), (200, ("7", 12)))
        self.assertEqual(self.router.dispatch("GET", "/users/7/posts/abc"), (404, "not found"))

    def test_url_decoding(self):
        self.assertEqual(self.router.dispatch("GET", "/users/a%20b"), (200, "user:a b"))

    def test_method_is_case_insensitive_and_405(self):
        self.assertEqual(self.router.dispatch("post", "/users"), (200, "created"))
        self.assertEqual(self.router.dispatch("DELETE", "/users"), (405, "method not allowed"))

    def test_404(self):
        self.assertEqual(self.router.dispatch("GET", "/nope"), (404, "not found"))
        self.assertEqual(self.router.dispatch("GET", "/users/1/2/3/4"), (404, "not found"))

    def test_http_error_and_internal_error(self):
        self.assertEqual(self.router.dispatch("GET", "/fail"), (418, "teapot"))
        status, body = self.router.dispatch("GET", "/crash")
        self.assertEqual((status, body), (500, "internal error"))

    def test_duplicate_registration(self):
        with self.assertRaises(ValueError):
            self.router.route("get", "/users/{id}")(lambda id: None)

    def test_empty_param_segment_does_not_match(self):
        self.assertEqual(self.router.dispatch("GET", "/users//posts/1"), (404, "not found"))
