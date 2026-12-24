use std::fmt;
use std::ops::{Add, Index, IndexMut, Mul, Neg};

// ============================================================================
// Задача 20: матрица и перегрузка операторов
// ============================================================================
//
// Контекст. Небольшая библиотека линейной алгебры: матрицы f64 с привычными
// операторами. Пример на трейты std::ops, Index и безопасную работу с ошибками.
//
// Требования (Matrix хранит rows, cols и плоский Vec<f64> по строкам):
//   1. Matrix::new(rows, cols, data) -> Result<Matrix, MatrixError>:
//      MatrixError::DimensionMismatch, если data.len() != rows * cols;
//      MatrixError::Empty, если rows == 0 или cols == 0.
//      zeros(rows, cols) и identity(n) (n > 0; иначе panic("empty matrix")).
//   2. rows(), cols(), Index<(usize, usize)> и IndexMut: m[(i, j)] — строка i,
//      столбец j; выход за границы -> panic (как у срезов).
//   3. transpose(&self) -> Matrix.
//   4. Безопасные операции: checked_add(&self, &Matrix) и
//      checked_mul(&self, &Matrix) -> Result<Matrix, MatrixError>
//      (DimensionMismatch, если размеры не подходят: для сложения — равные;
//      для умножения — self.cols == other.rows).
//   5. Операторы на ССЫЛКАХ (чтобы не клонировать): &a + &b, &a * &b,
//      &a * 2.0 (скаляр), -&a. При несовместимых размерах — panic
//      с сообщением, содержащим "dimension mismatch".
//   6. Display: строки через '\n' без завершающего перевода строки, числа
//      через пробел, формат "{:.2}" для каждого элемента.
//   7. PartialEq (по размерам и данным) и Clone, Debug.
//   8. pow(&self, n: u32) -> Result<Matrix, MatrixError> — степень квадратной
//      матрицы возведением в степень за O(log n) умножений
//      (pow(0) — единичная; не квадратная — DimensionMismatch).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Размеры известны на этапе компиляции
//     — const generics? Нужны ли разреженные матрицы? Точность float?)
//   - Почему операторы реализуют для &Matrix, а не для Matrix?
//   - Почему умножение матриц некоммутативно и как это проверить тестом?
//   - Как посчитать числа Фибоначчи через pow для матрицы [[1,1],[1,0]]?
//
// Проверка:  cargo test t20_matrix
//            cargo test --features solution t20_matrix   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Индекс элемента: i * cols + j.
//   2. Умножение: три вложенных цикла; для кэша порядок i, k, j быстрее i, j, k.
// ============================================================================

#[derive(Debug, Clone, PartialEq)]
pub enum MatrixError {
    DimensionMismatch,
    Empty,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Matrix {
    // TODO: поля
}

impl Matrix {
    pub fn new(_rows: usize, _cols: usize, _data: Vec<f64>) -> Result<Matrix, MatrixError> {
        todo!()
    }

    pub fn zeros(_rows: usize, _cols: usize) -> Matrix {
        todo!()
    }

    pub fn identity(_n: usize) -> Matrix {
        todo!()
    }

    pub fn rows(&self) -> usize {
        todo!()
    }

    pub fn cols(&self) -> usize {
        todo!()
    }

    pub fn transpose(&self) -> Matrix {
        todo!()
    }

    pub fn checked_add(&self, _other: &Matrix) -> Result<Matrix, MatrixError> {
        todo!()
    }

    pub fn checked_mul(&self, _other: &Matrix) -> Result<Matrix, MatrixError> {
        todo!()
    }

    pub fn pow(&self, _n: u32) -> Result<Matrix, MatrixError> {
        todo!()
    }
}

impl Index<(usize, usize)> for Matrix {
    type Output = f64;

    fn index(&self, _idx: (usize, usize)) -> &f64 {
        todo!()
    }
}

impl IndexMut<(usize, usize)> for Matrix {
    fn index_mut(&mut self, _idx: (usize, usize)) -> &mut f64 {
        todo!()
    }
}

impl Add for &Matrix {
    type Output = Matrix;

    fn add(self, _rhs: &Matrix) -> Matrix {
        todo!()
    }
}

impl Mul for &Matrix {
    type Output = Matrix;

    fn mul(self, _rhs: &Matrix) -> Matrix {
        todo!()
    }
}

impl Mul<f64> for &Matrix {
    type Output = Matrix;

    fn mul(self, _k: f64) -> Matrix {
        todo!()
    }
}

impl Neg for &Matrix {
    type Output = Matrix;

    fn neg(self) -> Matrix {
        todo!()
    }
}

impl fmt::Display for Matrix {
    fn fmt(&self, _f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}
