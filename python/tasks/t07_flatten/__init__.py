"""По умолчанию подключается заготовка; переменная окружения SOLUTION=1 подменяет её решением."""
import os

if os.environ.get("SOLUTION"):
    from .solution import *  # noqa: F401,F403
else:
    from .stub import *  # noqa: F401,F403
