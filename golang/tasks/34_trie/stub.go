//go:build !solution

package trie

// ============================================================================
// Задача 34: префиксное дерево (trie) для автодополнения
// ============================================================================
//
// Контекст. Строка поиска подсказывает варианты по введённому префиксу.
// Слова — юникодные (русский, эмодзи), регистр учитывается.
//
// Требования (Trie[V any]):
//  1. New[V any]() *Trie[V]. Put(key string, v V) — вставка/перезапись;
//     Get(key) (V, bool); Has(key) bool; Len() int — число ключей.
//  2. Delete(key) bool: удаляет ключ и ОЧИЩАЕТ ставшие ненужными ветки
//     (память не должна течь); false, если ключа не было. Префикс-ключи
//     остаются: удаление "car" не трогает "cart".
//  3. WithPrefix(prefix string, limit int) []string: ключи с префиксом в
//     лексикографическом порядке по рунам; limit <= 0 — без ограничения.
//     Пустой префикс = все ключи. Нет такого префикса -> пустой (не nil) срез.
//  4. Longest(s string) (string, bool): самый длинный ключ, являющийся
//     префиксом s (например, для маршрутизации).
//  5. Работа по рунам, а не по байтам: ключи "я", "яблоко" и "😀x".
//  6. Пустая строка — допустимый ключ.
//  7. Nodes() int — число узлов (включая корень); нужен тесту на очистку.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Объём данных? Нужны ли веса и
//      топ-K по частоте? Одновременный доступ?)
//   - Дети: map[rune]*node (просто) против отсортированного среза против
//      radix tree. Как получить лексикографический порядок?
//   - Как реализовать Delete: рекурсивно возвращать «узел стал пустым».
//
// Проверка:  go test ./tasks/34_trie
//            go test -tags solution ./tasks/34_trie   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. node{children map[rune]*node, value V, terminal bool}.
//  2. Для порядка соберите ключи рунами и отсортируйте children перед обходом.
// ============================================================================

func New[V any]() *Trie[V] { panic("not implemented") }

func (t *Trie[V]) Put(key string, v V) { panic("not implemented") }

func (t *Trie[V]) Get(key string) (V, bool) { panic("not implemented") }

func (t *Trie[V]) Has(key string) bool { panic("not implemented") }

func (t *Trie[V]) Len() int { panic("not implemented") }

func (t *Trie[V]) Delete(key string) bool { panic("not implemented") }

func (t *Trie[V]) WithPrefix(prefix string, limit int) []string { panic("not implemented") }

func (t *Trie[V]) Longest(s string) (string, bool) { panic("not implemented") }

func (t *Trie[V]) Nodes() int { panic("not implemented") }
