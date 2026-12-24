//go:build !solution

package goroutines

// ============================================================================
// Урок 13: горутины. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/13_goroutines
//           go test -tags solution ./tutorial/13_goroutines   (против решения)
//
// ============================================================================

// ParallelSum делит nums на parts примерно равных частей, суммирует каждую в
// своей горутине и возвращает общую сумму. parts <= 0 считай равным 1,
// parts больше len(nums) допустимо (лишние части пустые).
//
// Подсказка: массив частичных сумм partial[i], каждая горутина пишет свой
// элемент; wg.Wait(); затем суммируй partial.
func ParallelSum(nums []int, parts int) int {
	panic("not implemented")
}

// MapParallel применяет f к каждому элементу in, запуская f для всех
// элементов ОДНОВРЕМЕННО (по горутине на элемент). Порядок результатов
// совпадает с порядком in. Для пустого in — пустой не-nil срез.
func MapParallel(in []string, f func(string) string) []string {
	panic("not implemented")
}

// RunAll запускает все задачи одновременно и возвращает срез ошибок:
// errs[i] — результат tasks[i] (nil при успехе). Возвращается после
// завершения всех задач.
func RunAll(tasks []func() error) []error {
	panic("not implemented")
}

// ProcessWithWorkers обрабатывает jobs пулом из workers горутин: каждая
// читает индексы заданий из общего канала и записывает f(jobs[i]) в
// результат по тому же индексу. Одновременно работает не больше workers
// вызовов f. workers <= 0 считай равным 1. Результат — в порядке jobs.
//
// Подсказка: канал индексов, workers горутин с for i := range idx, закрой
// канал после отправки всех индексов.
func ProcessWithWorkers(jobs []int, workers int, f func(int) int) []int {
	panic("not implemented")
}
