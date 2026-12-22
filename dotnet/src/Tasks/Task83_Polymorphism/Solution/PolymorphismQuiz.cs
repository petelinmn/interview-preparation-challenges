namespace Tasks.Task83_Polymorphism.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 83. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Запомни два разных механизма:
//
//   • virtual / override — ПОЗДНЕЕ связывание. Какой метод вызвать, решает
//     РЕАЛЬНЫЙ тип объекта во время выполнения (по таблице виртуальных методов).
//
//   • new (скрытие) и перегрузки — РАННЕЕ связывание. Выбор делает
//     компилятор по СТАТИЧЕСКОМУ типу переменной.
//
// Разбор:
//  1. a.Describe() == "I am dog". Describe не виртуальный и определён в
//     Animal, но внутри вызывает виртуальный Name(), а он идёт по реальному
//     типу (Dog).
//  2. a.Kind() == "Animal". Dog.Kind скрывает (new) метод базы, а не
//     переопределяет его. Переменная типа Animal видит только Animal.Kind.
//  3. d.Kind() == "Dog". Статический тип Dog: видим метод скрытия.
//  4. ((Animal)d).Kind() == "Animal". Приведение меняет статический тип.
//  5. p.Sound() == "woof!". Реальный тип Puppy: base.Sound() у Puppy —
//     это Dog.Sound() ("woof") + "!".
//  6. Printer.Print(s) == "object". Статический тип s — object, хоть внутри
//     и строка. Перегрузку выбирает компилятор, а не среда выполнения.
//  7. Printer.Print("x") == "string": точное совпадение лучше всего.
//  8. Printer.Print(a) == "animal": статический тип Animal (реальный Dog
//     роли не играет).
//  9. Printer.Print(d) == "dog".
// 10. Printer.Print((dynamic)a) == "dog": для dynamic перегрузка выбирается
//     во время выполнения по реальному типу аргумента (Dog). Это
//     единственный способ получить «множественную диспетчеризацию»
//     без паттерна «посетитель» (но ценой скорости).
//
// Практическое правило: `new` для скрытия методов почти всегда признак
// плохого дизайна; если нужен полиморфизм, помечайте метод virtual.
// ============================================================================

public class Animal
{
    public virtual string Name() => "animal";

    public string Describe() => "I am " + Name();

    public string Kind() => "Animal";

    public virtual string Sound() => "...";
}

public class Dog : Animal
{
    public override string Name() => "dog";

    public new string Kind() => "Dog";

    public override string Sound() => "woof";
}

public class Puppy : Dog
{
    public override string Sound() => base.Sound() + "!";
}

public static class Printer
{
    public static string Print(object value) => "object";

    public static string Print(string value) => "string";

    public static string Print(Animal value) => "animal";

    public static string Print(Dog value) => "dog";
}

public static class Scenario
{
    public static string[] Actual()
    {
        Animal a = new Dog();
        Dog d = new Dog();
        Animal p = new Puppy();
        object s = "text";

        return
        [
            a.Describe(),
            a.Kind(),
            d.Kind(),
            ((Animal)d).Kind(),
            p.Sound(),
            Printer.Print(s),
            Printer.Print("x"),
            Printer.Print(a),
            Printer.Print(d),
            Printer.Print((dynamic)a),
        ];
    }

    public static string[] Expected() =>
    [
        "I am dog",
        "Animal",
        "Dog",
        "Animal",
        "woof!",
        "object",
        "string",
        "animal",
        "dog",
        "dog",
    ];
}
