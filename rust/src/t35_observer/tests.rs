use super::*;
use std::cell::RefCell;
use std::rc::Rc;

struct Recorder {
    name: &'static str,
    log: Rc<RefCell<Vec<String>>>,
}

impl Observer<i32> for Recorder {
    fn notify(&self, event: &i32) {
        self.log
            .borrow_mut()
            .push(format!("{}:{}", self.name, event));
    }
}

fn recorder(name: &'static str, log: &Rc<RefCell<Vec<String>>>) -> Rc<dyn Observer<i32>> {
    Rc::new(Recorder {
        name,
        log: Rc::clone(log),
    })
}

fn new_log() -> Rc<RefCell<Vec<String>>> {
    Rc::new(RefCell::new(Vec::new()))
}

#[test]
fn delivers_in_subscription_order() {
    let log = new_log();
    let subject = Subject::new();
    let a = recorder("a", &log);
    let b = recorder("b", &log);
    assert!(subject.subscribe(&a));
    assert!(subject.subscribe(&b));
    assert_eq!(subject.publish(&1), 2);
    assert_eq!(subject.publish(&2), 2);
    assert_eq!(*log.borrow(), vec!["a:1", "b:1", "a:2", "b:2"]);
}

#[test]
fn double_subscription_is_ignored() {
    let log = new_log();
    let subject = Subject::new();
    let a = recorder("a", &log);
    assert!(subject.subscribe(&a));
    assert!(!subject.subscribe(&a));
    assert!(!subject.subscribe(&Rc::clone(&a)));
    assert_eq!(subject.publish(&1), 1);
    assert_eq!(subject.subscriber_count(), 1);
}

#[test]
fn unsubscribe_stops_delivery() {
    let log = new_log();
    let subject = Subject::new();
    let a = recorder("a", &log);
    let b = recorder("b", &log);
    subject.subscribe(&a);
    subject.subscribe(&b);
    assert!(subject.unsubscribe(&a));
    assert!(!subject.unsubscribe(&a));
    subject.publish(&7);
    assert_eq!(*log.borrow(), vec!["b:7"]);
}

#[test]
fn subject_does_not_keep_subscribers_alive() {
    let log = new_log();
    let subject = Subject::new();
    let a = recorder("a", &log);
    let weak = Rc::downgrade(&a);
    subject.subscribe(&a);
    assert_eq!(
        Rc::strong_count(&a),
        1,
        "издатель не должен владеть подписчиком"
    );
    drop(a);
    assert!(weak.upgrade().is_none());
    assert_eq!(subject.subscriber_count(), 0);
    assert_eq!(subject.publish(&1), 0);
    assert!(log.borrow().is_empty());
}

#[test]
fn dead_observers_are_pruned_and_the_rest_keep_working() {
    let log = new_log();
    let subject = Subject::new();
    let a = recorder("a", &log);
    let b = recorder("b", &log);
    let c = recorder("c", &log);
    for o in [&a, &b, &c] {
        subject.subscribe(o);
    }
    drop(b);
    assert_eq!(subject.subscriber_count(), 2);
    assert_eq!(subject.publish(&5), 2);
    assert_eq!(*log.borrow(), vec!["a:5", "c:5"]);
}

#[test]
fn resubscribing_after_unsubscribe_works() {
    let log = new_log();
    let subject = Subject::new();
    let a = recorder("a", &log);
    subject.subscribe(&a);
    subject.unsubscribe(&a);
    assert!(subject.subscribe(&a));
    assert_eq!(subject.publish(&1), 1);
}

#[test]
fn closure_observers() {
    let sum = Rc::new(RefCell::new(0));
    let s = Rc::clone(&sum);
    let obs = FnObserver::new(move |e: &i32| *s.borrow_mut() += *e);
    let dyn_obs: Rc<dyn Observer<i32>> = obs.clone();
    let subject = Subject::new();
    subject.subscribe(&dyn_obs);
    subject.publish(&3);
    subject.publish(&4);
    assert_eq!(*sum.borrow(), 7);
}

#[test]
fn an_observer_may_subscribe_another_one_while_being_notified() {
    let log = new_log();
    let subject = Rc::new(Subject::<i32>::new());
    let late = recorder("late", &log);

    let subject_for_obs = Rc::clone(&subject);
    let late_for_obs = Rc::clone(&late);
    let log2 = Rc::clone(&log);
    let adder = FnObserver::new(move |e: &i32| {
        log2.borrow_mut().push(format!("adder:{e}"));
        subject_for_obs.subscribe(&late_for_obs);
    });
    let adder_dyn: Rc<dyn Observer<i32>> = adder.clone();
    subject.subscribe(&adder_dyn);

    assert_eq!(
        subject.publish(&1),
        1,
        "новый подписчик не получает текущее событие"
    );
    assert_eq!(*log.borrow(), vec!["adder:1"]);
    assert_eq!(subject.publish(&2), 2);
    assert_eq!(*log.borrow(), vec!["adder:1", "adder:2", "late:2"]);
}

#[test]
fn an_observer_may_unsubscribe_itself_during_publish() {
    let log = new_log();
    let subject = Rc::new(Subject::<i32>::new());
    let holder: Rc<RefCell<Option<Rc<dyn Observer<i32>>>>> = Rc::new(RefCell::new(None));

    let subject2 = Rc::clone(&subject);
    let holder2 = Rc::clone(&holder);
    let log2 = Rc::clone(&log);
    let once = FnObserver::new(move |e: &i32| {
        log2.borrow_mut().push(format!("once:{e}"));
        if let Some(me) = holder2.borrow().as_ref() {
            subject2.unsubscribe(me);
        }
    });
    let once_dyn: Rc<dyn Observer<i32>> = once.clone();
    *holder.borrow_mut() = Some(Rc::clone(&once_dyn));
    subject.subscribe(&once_dyn);

    assert_eq!(subject.publish(&1), 1);
    assert_eq!(subject.publish(&2), 0);
    assert_eq!(*log.borrow(), vec!["once:1"]);
    *holder.borrow_mut() = None; // разорвать цикл Rc в тесте
}

#[test]
fn publish_inside_notify_does_not_panic() {
    let subject = Rc::new(Subject::<i32>::new());
    let seen = Rc::new(RefCell::new(Vec::new()));
    let s2 = Rc::clone(&subject);
    let seen2 = Rc::clone(&seen);
    let echo = FnObserver::new(move |e: &i32| {
        seen2.borrow_mut().push(*e);
        if *e < 3 {
            s2.publish(&(*e + 1));
        }
    });
    let echo_dyn: Rc<dyn Observer<i32>> = echo.clone();
    subject.subscribe(&echo_dyn);
    subject.publish(&0);
    assert_eq!(*seen.borrow(), vec![0, 1, 2, 3]);
}
