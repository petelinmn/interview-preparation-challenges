//go:build solution

package goroutines

import "sync"

// Разбор. Каждая горутина пишет в свой элемент partial: гонки данных нет,
// мьютекс не нужен. Границы частей считаем так, чтобы покрыть весь срез.
func ParallelSum(nums []int, parts int) int {
	if parts <= 0 {
		parts = 1
	}
	partial := make([]int, parts)
	size := (len(nums) + parts - 1) / parts // округление вверх
	var wg sync.WaitGroup
	for i := 0; i < parts; i++ {
		lo, hi := i*size, min((i+1)*size, len(nums))
		if lo >= hi {
			continue // пустая часть
		}
		wg.Add(1)
		go func() {
			defer wg.Done()
			for _, n := range nums[lo:hi] {
				partial[i] += n
			}
		}()
	}
	wg.Wait()
	total := 0
	for _, p := range partial {
		total += p
	}
	return total
}

func MapParallel(in []string, f func(string) string) []string {
	out := make([]string, len(in))
	var wg sync.WaitGroup
	for i, s := range in {
		wg.Add(1)
		go func() {
			defer wg.Done()
			out[i] = f(s)
		}()
	}
	wg.Wait()
	return out
}

func RunAll(tasks []func() error) []error {
	errs := make([]error, len(tasks))
	var wg sync.WaitGroup
	for i, task := range tasks {
		wg.Add(1)
		go func() {
			defer wg.Done()
			errs[i] = task()
		}()
	}
	wg.Wait()
	return errs
}

// Разбор. Ограничение параллелизма: фиксированное число воркеров читает
// индексы из канала. Отправитель закрывает канал, воркеры выходят по
// завершении range.
func ProcessWithWorkers(jobs []int, workers int, f func(int) int) []int {
	if workers <= 0 {
		workers = 1
	}
	out := make([]int, len(jobs))
	idx := make(chan int)
	var wg sync.WaitGroup
	for w := 0; w < workers; w++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			for i := range idx {
				out[i] = f(jobs[i])
			}
		}()
	}
	for i := range jobs {
		idx <- i
	}
	close(idx)
	wg.Wait()
	return out
}
