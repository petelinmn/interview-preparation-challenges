namespace Tasks.Task43_Formatting;

// ============================================================================
// Задача 43: форматирование строк и культура
// ============================================================================
//
// Ознакомительная задача: интерполяция, выравнивание {x,-10} {x,8},
// форматы чисел {x:F2}, StringBuilder, InvariantCulture.
//
// Требования. ReceiptFormatter.Format(items) строит чек. Для каждой позиции
// строка ровно такого вида (после запятой в {} — ширина, минус — по левому краю):
//
//     {Name,-10} {Quantity,3} x {UnitPrice,7:F2} = {LineTotal,8:F2}
//
// где LineTotal = Quantity * UnitPrice. Длинное имя не обрезается.
// Последняя строка — итог:
//
//     {"TOTAL",-10}{Total,25:F2}
//
//   • Строки разделены символом '\n', в конце перевода строки нет.
//   • Без позиций остаётся только строка TOTAL с 0.00.
//   • Разделитель дробной части — всегда точка, независимо от региональных
//     настроек компьютера.
//   • items == null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Почему "1,5" в ru-RU и "1.5" в en-US — и как это ломает программы?
//   • Чем string.Format отличается от интерполяции? Есть ли у них разница
//     в скорости?
//   • Почему для сборки многих строк используют StringBuilder?
//   • Как отформатировать decimal в 2 знака, не превращая его в double?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task43_"
//
// Подсказка: string.Create(CultureInfo.InvariantCulture, $"...") форматирует
// интерполированную строку в нужной культуре.
// ============================================================================

public sealed record ReceiptItem(string Name, int Quantity, decimal UnitPrice);

public static class ReceiptFormatter
{
    public static string Format(IReadOnlyList<ReceiptItem> items) => throw new NotImplementedException();
}
