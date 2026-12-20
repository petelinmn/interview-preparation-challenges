
LinkedList<string> ll = new LinkedList<string>();



ll.AddLast("a");
ll.AddLast("b");
ll.AddLast("c");
ll.AddLast("d");


Console.WriteLine(string.Join(",", ll));
Console.WriteLine(ll.Count);

// ============================================================================
// Разминка, вопрос 1: async/await
// ============================================================================
//
// 1. Что выведет код ниже и в каком порядке? Почему?
// 2. Что плохого в Service.GetData()? Будет ли deadlock в ASP.NET Core?
//    А в классическом ASP.NET (.NET Framework) или WPF? Почему?

// 3. Что изменится, если перед Console.WriteLine("Before") добавить строку
//        var list = tasks.ToList();
//    а в Task.WhenAll передать по-прежнему исходный `tasks`, а не `list`?
//  // Параллельно запустятся еще 5 задач

// Сначала ответь, НЕ запуская код (ответы пиши в блок ниже).
// Потом можешь запустить и проверить себя:  dotnet run --project src/Warmup
//
// ---------------------------- ТВОИ ОТВЕТЫ -----------------------------------
//
// 1.// 5 4 3 2 1
//
// 2.        //Заблокирует поток лучше использовать await
        //В Net Framework(WinForms) возможен deadlock в net core нет но может привести к исчерпанию пула потоков
//
// 3.//  // Параллельно запустятся еще 5 задач
//
// ----------------------------------------------------------------------------
//
// var items = Enumerable.Range(1, 5);
// var tasks = items.Select(async i =>
// {
//     await Task.Delay(10 * (6 - i));
//     Console.WriteLine(i);
//     return i;
// });
//
// Console.WriteLine("Before");
// var results = await Task.WhenAll(tasks);
// Console.WriteLine("After");
// Console.WriteLine(string.Join(",", results));
//
// public class Service
// {
//     public async Task<string> GetDataAsync()
//     {
//         await Task.Delay(100);
//         return "data";
//     }
//
//     public string GetData()
//     {
//         return GetDataAsync().Result;
//     }
// }
