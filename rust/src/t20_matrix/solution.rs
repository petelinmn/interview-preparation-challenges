use std::fmt;
use std::ops::{Add, Index, IndexMut, Mul, Neg};

// ============================================================================
// РЕШЕНИЕ задачи 20. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: размеры известны на этапе компиляции (const generics),
// разреженные матрицы, допустимая точность, нужен ли SIMD/BLAS.
//
// Разбор.
//   - Плоский Vec<f64> по строкам — одна аллокация и дружелюбный к кэшу
//     доступ; элемент (i, j) лежит по индексу i * cols + j.
//   - Операторы реализованы для &Matrix: иначе `a + b` забирал бы значения во
//     владение, и пользователю пришлось бы клонировать. Оператор не может
//     вернуть Result (тип Output фиксирован), поэтому он паникует при
//     несовместимых размерах (как индексация среза), а для обработки ошибок
//     есть checked_*. Оба пути используют один код.
//   - Index<(usize, usize)>: кортеж как индекс — удобный синтаксис m[(i, j)].
//     Проверка границ делает сам Vec, но проверяем и пару (i, j) отдельно:
//     иначе (0, cols) молча попадёт в следующую строку.
//   - Умножение: порядок циклов i-k-j проходит по строкам обеих матриц
//     последовательно (лучше для кэша), чем классический i-j-k.
//   - pow: быстрое возведение в степень (binary exponentiation) — O(log n)
//     умножений. Для [[1,1],[1,0]]^n получаем числа Фибоначчи.
//   - PartialEq по f64 — точное сравнение; для вычислений нужны допуски.
//
// Что обычно спрашивают дальше:
//   - const generics (Matrix<R, C>), алгоритм Штрассена, LU-разложение,
//     крейты nalgebra/ndarray.
// ============================================================================

#[derive(Debug, Clone, PartialEq)]
pub enum MatrixError {
    DimensionMismatch,
    Empty,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Matrix {
    rows: usize,
    cols: usize,
    data: Vec<f64>,
}

impl Matrix {
    pub fn new(rows: usize, cols: usize, data: Vec<f64>) -> Result<Matrix, MatrixError> {
        if rows == 0 || cols == 0 {
            return Err(MatrixError::Empty);
        }
        if data.len() != rows * cols {
            return Err(MatrixError::DimensionMismatch);
        }
        Ok(Matrix { rows, cols, data })
    }

    pub fn zeros(rows: usize, cols: usize) -> Matrix {
        assert!(rows > 0 && cols > 0, "empty matrix");
        Matrix {
            rows,
            cols,
            data: vec![0.0; rows * cols],
        }
    }

    pub fn identity(n: usize) -> Matrix {
        let mut m = Matrix::zeros(n, n);
        for i in 0..n {
            m[(i, i)] = 1.0;
        }
        m
    }

    pub fn rows(&self) -> usize {
        self.rows
    }

    pub fn cols(&self) -> usize {
        self.cols
    }

    pub fn transpose(&self) -> Matrix {
        let mut t = Matrix::zeros(self.cols, self.rows);
        for i in 0..self.rows {
            for j in 0..self.cols {
                t[(j, i)] = self[(i, j)];
            }
        }
        t
    }

    pub fn checked_add(&self, other: &Matrix) -> Result<Matrix, MatrixError> {
        if self.rows != other.rows || self.cols != other.cols {
            return Err(MatrixError::DimensionMismatch);
        }
        let data = self
            .data
            .iter()
            .zip(&other.data)
            .map(|(a, b)| a + b)
            .collect();
        Ok(Matrix {
            rows: self.rows,
            cols: self.cols,
            data,
        })
    }

    pub fn checked_mul(&self, other: &Matrix) -> Result<Matrix, MatrixError> {
        if self.cols != other.rows {
            return Err(MatrixError::DimensionMismatch);
        }
        let mut result = Matrix::zeros(self.rows, other.cols);
        for i in 0..self.rows {
            for k in 0..self.cols {
                let a = self.data[i * self.cols + k];
                for j in 0..other.cols {
                    result.data[i * other.cols + j] += a * other.data[k * other.cols + j];
                }
            }
        }
        Ok(result)
    }

    pub fn pow(&self, mut n: u32) -> Result<Matrix, MatrixError> {
        if self.rows != self.cols {
            return Err(MatrixError::DimensionMismatch);
        }
        let mut result = Matrix::identity(self.rows);
        let mut base = self.clone();
        while n > 0 {
            if n & 1 == 1 {
                result = result.checked_mul(&base)?;
            }
            n >>= 1;
            if n > 0 {
                base = base.checked_mul(&base)?;
            }
        }
        Ok(result)
    }
}

impl Index<(usize, usize)> for Matrix {
    type Output = f64;

    fn index(&self, (i, j): (usize, usize)) -> &f64 {
        assert!(i < self.rows && j < self.cols, "index out of bounds");
        &self.data[i * self.cols + j]
    }
}

impl IndexMut<(usize, usize)> for Matrix {
    fn index_mut(&mut self, (i, j): (usize, usize)) -> &mut f64 {
        assert!(i < self.rows && j < self.cols, "index out of bounds");
        &mut self.data[i * self.cols + j]
    }
}

impl Add for &Matrix {
    type Output = Matrix;

    fn add(self, rhs: &Matrix) -> Matrix {
        self.checked_add(rhs).expect("dimension mismatch")
    }
}

impl Mul for &Matrix {
    type Output = Matrix;

    fn mul(self, rhs: &Matrix) -> Matrix {
        self.checked_mul(rhs).expect("dimension mismatch")
    }
}

impl Mul<f64> for &Matrix {
    type Output = Matrix;

    fn mul(self, k: f64) -> Matrix {
        Matrix {
            rows: self.rows,
            cols: self.cols,
            data: self.data.iter().map(|x| x * k).collect(),
        }
    }
}

impl Neg for &Matrix {
    type Output = Matrix;

    fn neg(self) -> Matrix {
        self * -1.0
    }
}

impl fmt::Display for Matrix {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        for i in 0..self.rows {
            if i > 0 {
                writeln!(f)?;
            }
            let row: Vec<String> = (0..self.cols)
                .map(|j| format!("{:.2}", self[(i, j)]))
                .collect();
            write!(f, "{}", row.join(" "))?;
        }
        Ok(())
    }
}
