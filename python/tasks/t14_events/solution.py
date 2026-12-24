"""
РЕШЕНИЕ задачи 14. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: async-обработчики, приоритеты, weakref для методов,
потокобезопасность.

Разбор.
  - Подписка — уникальный объект-токен. Отписка удаляет именно его, поэтому
    двойная подписка одного handler работает корректно, а повторная отписка
    безопасна (токена уже нет).
  - Итерация по копии списка: обработчик, отписывающийся (или подписывающий
    другого) во время publish, не ломает обход и не приводит к пропускам.
  - Изоляция ошибок: один упавший обработчик не должен блокировать остальных,
    но ошибки нельзя глотать молча — копим в errors.
  - once реализован как обёртка с самоотпиской ДО вызова: даже при
    исключении или повторной публикации внутри обработчика он не сработает дважды.
  - Для методов объектов с долгой жизнью шины нужны weakref.WeakMethod, иначе
    шина удерживает подписчиков и течёт память.

Что спрашивают дальше: async-версия (asyncio.gather), типизация событий,
отличие от pub/sub через брокер.
"""


class EventBus:
    def __init__(self):
        self._subs = {}
        self.errors = []

    def subscribe(self, event, handler):
        token = (handler,)
        self._subs.setdefault(event, []).append(token)

        def unsubscribe():
            tokens = self._subs.get(event, [])
            for i, t in enumerate(tokens):
                if t is token:
                    del tokens[i]
                    return

        return unsubscribe

    def once(self, event, handler):
        def wrapper(*args, **kwargs):
            unsubscribe()
            return handler(*args, **kwargs)

        unsubscribe = self.subscribe(event, wrapper)
        return unsubscribe

    def publish(self, event, *args, **kwargs):
        called = 0
        for (handler,) in list(self._subs.get(event, [])):
            try:
                handler(*args, **kwargs)
                called += 1
            except Exception as error:
                self.errors.append((event, handler, error))
        return called

    def handlers(self, event):
        return len(self._subs.get(event, []))
