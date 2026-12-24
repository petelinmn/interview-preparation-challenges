"""
Задача 14: шина событий (observer)

Контекст. Модули приложения общаются через события, не зная друг о друге.

Требования (EventBus):
  1. subscribe(event, handler) -> callable: регистрирует обработчик и возвращает
     функцию отписки (повторный вызов отписки безопасен и ничего не делает).
  2. publish(event, *args, **kwargs) -> int: вызывает обработчики события в
     порядке подписки, возвращает число УСПЕШНО вызванных. Исключение одного
     обработчика не мешает остальным; ошибки собираются в bus.errors —
     список (event, handler, exception). У события без подписчиков результат 0.
  3. Обработчик можно отписать во время publish (изменение списка во время
     обхода не должно ломать рассылку: обходи копию).
  4. once(event, handler): обработчик срабатывает один раз и отписывается.
  5. Один и тот же handler можно подписать дважды — он вызовется дважды;
     отписка отменяет только свою подписку.
  6. handlers(event) -> int — число подписчиков.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Асинхронные обработчики? Приоритеты?
    Слабые ссылки, чтобы подписка не удерживала объект от сборки мусора?)
  - Чем опасно изменение списка во время итерации по нему?
  - Что такое замыкание и почему отписка может быть замыканием?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t14

Подсказки:
  1. Подписку храни как уникальный объект-токен, а не сравнивай handler по ==.
  2. publish итерирует list(self._subs[event]).
"""


class EventBus:
    def __init__(self):
        raise NotImplementedError

    def subscribe(self, event, handler):
        raise NotImplementedError

    def once(self, event, handler):
        raise NotImplementedError

    def publish(self, event, *args, **kwargs):
        raise NotImplementedError

    def handlers(self, event):
        raise NotImplementedError
