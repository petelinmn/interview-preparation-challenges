namespace Tasks.Task83_Polymorphism;

// ============================================================================
// Задача 83: Полиморфизм: virtual, override, new и перегрузки
// ============================================================================
//
// Ознакомительная задача-викторина. Типы ниже готовы. Предскажи БЕЗ запуска
// кода, что вернёт каждое из 10 выражений в Scenario.Actual(), и впиши
// ответы в Scenario.Expected() в том же порядке. Тест сверяет с реальностью.
//
// Подумай, прежде чем писать:
//   • Что решает, какой метод вызвать: статический тип переменной или
//     реальный тип объекта? Для virtual? Для new? Для перегрузок?
//   • Чем `override` отличается от `new` (скрытия метода)?
//   • Что делает невиртуальный метод базового класса, если внутри он
//     вызывает виртуальный?
//   • Какую перегрузку выберет компилятор для `object o = "text"`?
//   • Как изменит выбор перегрузки `dynamic`?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task83_"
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
    // Реальные результаты. Их менять не нужно.
    public static string[] Actual()
    {
        Animal a = new Dog();
        Dog d = new Dog();
        Animal p = new Puppy();
        object s = "text";

        return
        [
            a.Describe(),               // 1
            a.Kind(),                   // 2
            d.Kind(),                   // 3
            ((Animal)d).Kind(),         // 4
            p.Sound(),                  // 5
            Printer.Print(s),           // 6
            Printer.Print("x"),         // 7
            Printer.Print(a),           // 8
            Printer.Print(d),           // 9
            Printer.Print((dynamic)a),  // 10
        ];
    }

    // Твои предсказания: 10 строк в порядке пунктов 1-10.
    public static string[] Expected() => throw new NotImplementedException();
}
