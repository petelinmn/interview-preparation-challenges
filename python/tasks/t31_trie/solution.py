"""
РЕШЕНИЕ задачи 31. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: юникод и нормализация, нечёткий поиск, объём словаря.

Разбор.
  - Узел хранит dict детей; слово заканчивается на узле с флагом terminal.
    insert/contains — O(длина слова), независимо от размера словаря.
  - Итеративные операции важны: рекурсия по очень длинному слову упирается в
    лимит рекурсии Python (~1000). words() реализован стеком.
  - remove должен подчищать ветки без слов; иначе дерево распухает, а
    starts_with начнёт врать (префикс «жив», хотя слов нет). Идём по сохранённому
    пути и удаляем пустые узлы с конца.
  - count_prefix — храним в каждом узле счётчик слов в поддереве (обновляем при
    insert/remove): ответ за O(длина префикса).
  - suggest: обход поддерева префикса и сортировка (-вес, слово). При больших
    объёмах в узлах хранят готовые топ-k.
  - __slots__ экономит память на миллионах узлов.

Что спрашивают дальше: сжатое радиксное дерево, автомат Ахо—Корасик, расстояние
Левенштейна для опечаток.
"""


class _Node:
    __slots__ = ("children", "weight", "terminal", "count")

    def __init__(self):
        self.children = {}
        self.weight = 0
        self.terminal = False
        self.count = 0


class Trie:
    def __init__(self):
        self._root = _Node()

    def __len__(self):
        return self._root.count

    def _find(self, text):
        node = self._root
        for ch in text.lower():
            node = node.children.get(ch)
            if node is None:
                return None
        return node

    def insert(self, word, weight=1):
        word = word.lower()
        if not word:
            raise ValueError("word must not be empty")
        path = [self._root]
        node = self._root
        for ch in word:
            node = node.children.setdefault(ch, _Node())
            path.append(node)
        if not node.terminal:
            node.terminal = True
            for n in path:
                n.count += 1
        node.weight += weight

    def __contains__(self, word):
        node = self._find(word) if word else None
        return node is not None and node.terminal

    def remove(self, word):
        word = word.lower()
        if word not in self:
            return False
        path = [self._root]
        for ch in word:
            path.append(path[-1].children[ch])
        path[-1].terminal = False
        path[-1].weight = 0
        for n in path:
            n.count -= 1
        for i in range(len(word), 0, -1):
            node = path[i]
            if node.children or node.terminal:
                break
            del path[i - 1].children[word[i - 1]]
        return True

    def starts_with(self, prefix):
        node = self._find(prefix)
        return node is not None and node.count > 0

    def count_prefix(self, prefix):
        node = self._find(prefix)
        return node.count if node else 0

    def _iter(self, node, prefix):
        stack = [(node, prefix)]
        while stack:
            current, text = stack.pop()
            if current.terminal:
                yield text, current.weight
            for ch in sorted(current.children, reverse=True):
                stack.append((current.children[ch], text + ch))

    def suggest(self, prefix, limit=5):
        if limit < 1:
            return []
        node = self._find(prefix)
        if node is None:
            return []
        found = sorted(self._iter(node, prefix.lower()), key=lambda item: (-item[1], item[0]))
        return [word for word, _ in found[:limit]]

    def longest_common_prefix(self):
        node, parts = self._root, []
        while len(node.children) == 1 and not node.terminal:
            ch, node = next(iter(node.children.items()))
            parts.append(ch)
        return "".join(parts)

    def words(self):
        for word, _ in self._iter(self._root, ""):
            yield word
