// ============================================================================
// Задача 14: Rc, RefCell и Weak — дерево с родителями
// ============================================================================
//
// Контекст. Файловая система в памяти: у каталога есть дети и ссылка на
// родителя. Родитель владеет детьми (Rc), а ребёнок лишь ссылается на родителя
// (Weak) — иначе возникнет цикл Rc и утечка памяти.
//
// Требования (Dir, обёртка DirRef = Rc<Dir>):
//   1. Dir::new(name) -> DirRef: корневой каталог без родителя.
//   2. dir.add_child(name) -> DirRef: создаёт дочерний каталог (родитель —
//      Weak на self) и возвращает его. Имена детей уникальны: повтор имени ->
//      возвращается УЖЕ СУЩЕСТВУЮЩИЙ ребёнок (не дубликат). Для этого метод
//      принимает &DirRef: Dir::add_child(&parent, "x") (нужен Rc, чтобы
//      сделать Weak).
//   3. name() -> String, parent() -> Option<DirRef> (None у корня или если
//      родитель уже уничтожен), children_names() -> Vec<String> по порядку
//      добавления.
//   4. path(&self) -> String: "/root/a/b" (от корня; имя корня тоже входит).
//   5. find(&self, path: &str) -> Option<DirRef>: относительный путь "a/b" от
//      текущего каталога; ".." — подняться к родителю; пустые сегменты и "."
//      пропускаются.
//   6. remove_child(&self, name) -> bool: удаляет ребёнка (и всё его поддерево).
//      После этого parent() у старого ребёнка (если его кто-то держит) — None.
//   7. size(&self, ...) нет; вместо этого count_descendants(&self) -> usize —
//      число потомков всех уровней.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Потокобезопасность — Arc<Mutex>? Нужны
//      ли ссылки на файлы?)
//   - Почему Weak для родителя? Что произойдёт при Rc в обе стороны (утечка
//      и невозможность drop)?
//   - Чем RefCell отличается от Mutex? Когда borrow_mut паникует (двойной
//      mut-borrow во время выполнения)?
//   - Rc::strong_count / weak_count: как проверить отсутствие утечек.
//
// Проверка:  cargo test t14_rc_tree
//            cargo test --features solution t14_rc_tree   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. struct Dir { name: String, parent: RefCell<Weak<Dir>>, children: RefCell<Vec<DirRef>> }.
//   2. Rc::new_cyclic или создание и затем *child.parent.borrow_mut() = Rc::downgrade(parent).
//   3. Не держи borrow() во время вызова методов, которые могут взять borrow_mut().
// ============================================================================

use std::cell::RefCell;
use std::rc::{Rc, Weak};

pub type DirRef = Rc<Dir>;

pub struct Dir {
    name: String,
    parent: RefCell<Weak<Dir>>,
    children: RefCell<Vec<DirRef>>,
}

impl Dir {
    pub fn new(name: &str) -> DirRef {
        todo!()
    }
    pub fn add_child(parent: &DirRef, name: &str) -> DirRef {
        todo!()
    }
    pub fn name(&self) -> String {
        todo!()
    }
    pub fn parent(&self) -> Option<DirRef> {
        todo!()
    }
    pub fn children_names(&self) -> Vec<String> {
        todo!()
    }
    pub fn path(&self) -> String {
        todo!()
    }
    pub fn find(self: &Rc<Self>, path: &str) -> Option<DirRef> {
        todo!()
    }
    pub fn remove_child(&self, name: &str) -> bool {
        todo!()
    }
    pub fn count_descendants(&self) -> usize {
        todo!()
    }
}
