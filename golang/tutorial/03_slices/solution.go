//go:build solution

package slicesx

import "slices"

func Filter(nums []int, keep func(int) bool) []int {
	out := make([]int, 0, len(nums))
	for _, n := range nums {
		if keep(n) {
			out = append(out, n)
		}
	}
	return out
}

// Разбор. Каждая часть копируется (slices.Clone), иначе части делили бы
// память с nums, и запись в одну часть меняла бы исходные данные.
func Chunk(nums []int, size int) [][]int {
	out := [][]int{}
	if size <= 0 {
		return out
	}
	for i := 0; i < len(nums); i += size {
		end := min(i+size, len(nums))
		out = append(out, slices.Clone(nums[i:end]))
	}
	return out
}

func Dedup(nums []int) []int {
	seen := make(map[int]struct{}, len(nums))
	out := make([]int, 0, len(nums))
	for _, n := range nums {
		if _, ok := seen[n]; ok {
			continue
		}
		seen[n] = struct{}{}
		out = append(out, n)
	}
	return out
}

func RemoveAt(s []int, i int) []int {
	if i < 0 || i >= len(s) {
		return s
	}
	return slices.Delete(s, i, i+1)
}

// Разбор. Классический трюк: поворот на k равен трём разворотам
// (первые k, остаток, весь срез). Работает на месте за O(n) без
// дополнительной памяти.
func Rotate(s []int, k int) {
	n := len(s)
	if n == 0 {
		return
	}
	k = ((k % n) + n) % n // приводим к 0..n-1, в том числе для отрицательных
	slices.Reverse(s[:k])
	slices.Reverse(s[k:])
	slices.Reverse(s)
}
