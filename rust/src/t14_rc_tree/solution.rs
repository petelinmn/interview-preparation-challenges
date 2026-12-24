// ============================================================================
// РЕШЕНИЕ задачи 14. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: потокобезопасность (Arc + Mutex/RwLock), нужна ли
// арена (Vec<Node> с индексами — часто лучшая альтернатива Rc в Rust).
//
// Разбор.
//   - Родитель владеет детьми через Rc, ребёнок ссылается на родителя через
//     Weak: счётчик сильных ссылок не образует цикл, поэтому при падении
//     последней сильной ссылки на корень память освобождается. Rc в обе
//     стороны дал бы утечку: счётчики никогда не дошли бы до нуля.
//   - Weak::upgrade() возвращает Option<Rc>: None, если значение уже
//     освобождено. Поэтому parent() возвращает Option.
//   - RefCell — проверка правил заимствования во время выполнения
//     (однопоточная внутренняя изменяемость). Двойной borrow_mut ->
//     паника. Поэтому клонируем нужное и отпускаем borrow до вызова
//     методов, которые могут снова заимствовать.
//   - path(): идём вверх по parent() и собираем имена, затем разворачиваем —
//     итеративно, без рекурсии.
//   - Удаление ребёнка: убираем Rc из Vec. Если никто больше не держит
//     поддерево, оно освобождается рекурсивно; внешние держатели видят
//     parent() == None? Нет: родитель жив, поэтому для удалённого корня
//     поддерева мы вручную обнуляем Weak, чтобы он «отсоединился».
//
// Что обычно спрашивают дальше:
//   - Rc против Arc, RefCell против Mutex, Cell, OnceCell.
//   - Арена или slotmap как решение для графов.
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
        Rc::new(Dir {
            name: name.to_string(),
            parent: RefCell::new(Weak::new()),
            children: RefCell::new(Vec::new()),
        })
    }

    pub fn add_child(parent: &DirRef, name: &str) -> DirRef {
        if let Some(existing) = parent.children.borrow().iter().find(|c| c.name == name) {
            return Rc::clone(existing);
        }
        let child = Dir::new(name);
        *child.parent.borrow_mut() = Rc::downgrade(parent);
        parent.children.borrow_mut().push(Rc::clone(&child));
        child
    }

    pub fn name(&self) -> String {
        self.name.clone()
    }

    pub fn parent(&self) -> Option<DirRef> {
        self.parent.borrow().upgrade()
    }

    pub fn children_names(&self) -> Vec<String> {
        self.children
            .borrow()
            .iter()
            .map(|c| c.name.clone())
            .collect()
    }

    pub fn path(&self) -> String {
        let mut names = vec![self.name.clone()];
        let mut current = self.parent();
        while let Some(dir) = current {
            names.push(dir.name.clone());
            current = dir.parent();
        }
        names.reverse();
        format!("/{}", names.join("/"))
    }

    pub fn find(self: &Rc<Self>, path: &str) -> Option<DirRef> {
        let mut current = Rc::clone(self);
        for segment in path.split('/') {
            current = match segment {
                "" | "." => current,
                ".." => current.parent()?,
                name => {
                    let next = current
                        .children
                        .borrow()
                        .iter()
                        .find(|c| c.name == name)
                        .cloned();
                    next?
                }
            };
        }
        Some(current)
    }

    pub fn remove_child(&self, name: &str) -> bool {
        let mut children = self.children.borrow_mut();
        match children.iter().position(|c| c.name == name) {
            Some(index) => {
                let removed = children.remove(index);
                *removed.parent.borrow_mut() = Weak::new();
                true
            }
            None => false,
        }
    }

    pub fn count_descendants(&self) -> usize {
        self.children
            .borrow()
            .iter()
            .map(|c| 1 + c.count_descendants())
            .sum()
    }
}
