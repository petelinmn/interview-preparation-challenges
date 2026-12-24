"""
РЕШЕНИЕ задачи 34. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: слияние набора символов в одну отмену, коллаборативное
редактирование (OT/CRDT), память.

Разбор.
  - Команда инкапсулирует действие и ему обратное: do() и undo(). Редактор
    хранит стек выполненных команд; undo снимает верхнюю и вызывает undo(),
    переносит её в redo-стек. Новая команда обнуляет redo — ветвление истории
    не поддерживается (иначе нужно дерево).
  - Команде для отмены нужны только изменённые данные (позиция и удалённый
    фрагмент), а не весь текст — память O(размер правок), а не O(текст * шаги).
  - Группа — составная команда: do() выполняет вложенные по порядку, undo() —
    в обратном. Вложенность — счётчик глубины: пока он > 0, команды копятся в
    текущем буфере.
  - Откат при исключении: если блок группы упал, отменяем уже применённые
    вложенные команды в обратном порядке и ничего не пишем в историю.
  - Ограничение истории — отбрасываем самые старые (deque(maxlen) или срез).
  - replace — одна команда: удаляемый фрагмент запоминается, чтобы вернуть.

Что спрашивают дальше: слияние соседних вставок, Memento, дерево истории (как в
vim), CRDT (Yjs, Automerge).
"""


class _Command:
    def do(self):
        raise NotImplementedError

    def undo(self):
        raise NotImplementedError


class _Replace(_Command):
    def __init__(self, editor, pos, length, new):
        self.editor, self.pos, self.length, self.new = editor, pos, length, new
        self.old = editor._text[pos:pos + length]

    def do(self):
        t = self.editor._text
        self.editor._text = t[:self.pos] + self.new + t[self.pos + self.length:]

    def undo(self):
        t = self.editor._text
        self.editor._text = t[:self.pos] + self.old + t[self.pos + len(self.new):]


class _Composite(_Command):
    def __init__(self):
        self.commands = []

    def do(self):
        for command in self.commands:
            command.do()

    def undo(self):
        for command in reversed(self.commands):
            command.undo()


class _Group:
    def __init__(self, editor):
        self.editor = editor

    def __enter__(self):
        self.editor._begin_group()
        return self

    def __exit__(self, exc_type, exc, tb):
        self.editor._end_group(failed=exc_type is not None)
        return False


class Editor:
    def __init__(self, text="", max_history=100):
        self._text = text
        self._max = max_history
        self._undo = []
        self._redo = []
        self._groups = []

    @property
    def text(self):
        return self._text

    @property
    def can_undo(self):
        return bool(self._undo)

    @property
    def can_redo(self):
        return bool(self._redo)

    def _run(self, command):
        command.do()
        if self._groups:
            self._groups[-1].commands.append(command)
            return
        self._undo.append(command)
        if len(self._undo) > self._max:
            del self._undo[0]
        self._redo.clear()

    def insert(self, pos, s):
        if not 0 <= pos <= len(self._text):
            raise IndexError("position out of range")
        self._run(_Replace(self, pos, 0, s))

    def delete(self, pos, length):
        if length < 1:
            raise ValueError("length must be >= 1")
        if pos < 0 or pos + length > len(self._text):
            raise IndexError("range out of text")
        self._run(_Replace(self, pos, length, ""))

    def replace(self, pos, length, s):
        if length < 0 or pos < 0 or pos + length > len(self._text):
            raise IndexError("range out of text")
        self._run(_Replace(self, pos, length, s))

    def undo(self):
        if not self._undo:
            return False
        command = self._undo.pop()
        command.undo()
        self._redo.append(command)
        return True

    def redo(self):
        if not self._redo:
            return False
        command = self._redo.pop()
        command.do()
        self._undo.append(command)
        return True

    def group(self):
        return _Group(self)

    def _begin_group(self):
        self._groups.append(_Composite())

    def _end_group(self, failed):
        composite = self._groups.pop()
        if failed:
            composite.undo()
            return
        if not composite.commands:
            return
        if self._groups:
            self._groups[-1].commands.append(composite)
            return
        self._undo.append(composite)
        if len(self._undo) > self._max:
            del self._undo[0]
        self._redo.clear()
