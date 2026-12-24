use super::*;

fn m(rows: usize, cols: usize, data: &[f64]) -> Matrix {
    Matrix::new(rows, cols, data.to_vec()).unwrap()
}

#[test]
fn construction_validates_input() {
    assert_eq!(
        Matrix::new(2, 2, vec![1.0; 3]),
        Err(MatrixError::DimensionMismatch)
    );
    assert_eq!(Matrix::new(0, 2, vec![]), Err(MatrixError::Empty));
    assert_eq!(Matrix::new(2, 0, vec![]), Err(MatrixError::Empty));
    let z = Matrix::zeros(2, 3);
    assert_eq!((z.rows(), z.cols()), (2, 3));
    assert_eq!(z[(1, 2)], 0.0);
    assert_eq!(Matrix::identity(2), m(2, 2, &[1.0, 0.0, 0.0, 1.0]));
}

#[test]
#[should_panic(expected = "empty matrix")]
fn identity_of_zero_panics() {
    Matrix::identity(0);
}

#[test]
fn indexing_reads_and_writes() {
    let mut a = m(2, 3, &[1.0, 2.0, 3.0, 4.0, 5.0, 6.0]);
    assert_eq!(a[(0, 2)], 3.0);
    assert_eq!(a[(1, 0)], 4.0);
    a[(1, 1)] = 50.0;
    assert_eq!(a[(1, 1)], 50.0);
}

#[test]
#[should_panic(expected = "out of bounds")]
fn column_out_of_bounds_must_not_wrap_to_next_row() {
    let a = m(2, 2, &[1.0, 2.0, 3.0, 4.0]);
    let _ = a[(0, 2)];
}

#[test]
#[should_panic(expected = "out of bounds")]
fn row_out_of_bounds_panics() {
    let a = m(2, 2, &[1.0, 2.0, 3.0, 4.0]);
    let _ = a[(2, 0)];
}

#[test]
fn transpose_swaps_dimensions() {
    let a = m(2, 3, &[1.0, 2.0, 3.0, 4.0, 5.0, 6.0]);
    let t = a.transpose();
    assert_eq!((t.rows(), t.cols()), (3, 2));
    assert_eq!(t, m(3, 2, &[1.0, 4.0, 2.0, 5.0, 3.0, 6.0]));
    assert_eq!(t.transpose(), a);
}

#[test]
fn addition_and_scalar_and_negation() {
    let a = m(2, 2, &[1.0, 2.0, 3.0, 4.0]);
    let b = m(2, 2, &[10.0, 20.0, 30.0, 40.0]);
    assert_eq!(&a + &b, m(2, 2, &[11.0, 22.0, 33.0, 44.0]));
    assert_eq!(&a * 2.0, m(2, 2, &[2.0, 4.0, 6.0, 8.0]));
    assert_eq!(-&a, m(2, 2, &[-1.0, -2.0, -3.0, -4.0]));
}

#[test]
fn multiplication_of_rectangular_matrices() {
    let a = m(2, 3, &[1.0, 2.0, 3.0, 4.0, 5.0, 6.0]);
    let b = m(3, 2, &[7.0, 8.0, 9.0, 10.0, 11.0, 12.0]);
    let c = &a * &b;
    assert_eq!(c, m(2, 2, &[58.0, 64.0, 139.0, 154.0]));
    assert_eq!(&a * &Matrix::identity(3), a);
}

#[test]
fn multiplication_is_not_commutative() {
    let a = m(2, 2, &[1.0, 2.0, 3.0, 4.0]);
    let b = m(2, 2, &[0.0, 1.0, 1.0, 0.0]);
    assert_ne!(&a * &b, &b * &a);
}

#[test]
fn checked_operations_report_dimension_errors() {
    let a = m(2, 3, &[0.0; 6]);
    let b = m(2, 3, &[0.0; 6]);
    assert_eq!(a.checked_mul(&b), Err(MatrixError::DimensionMismatch));
    assert!(a.checked_add(&b).is_ok());
    assert_eq!(
        a.checked_add(&m(3, 2, &[0.0; 6])),
        Err(MatrixError::DimensionMismatch)
    );
}

#[test]
#[should_panic(expected = "dimension mismatch")]
fn add_operator_panics_on_mismatch() {
    let a = m(1, 2, &[1.0, 2.0]);
    let b = m(2, 1, &[1.0, 2.0]);
    let _ = &a + &b;
}

#[test]
#[should_panic(expected = "dimension mismatch")]
fn mul_operator_panics_on_mismatch() {
    let a = m(2, 2, &[1.0; 4]);
    let b = m(3, 3, &[1.0; 9]);
    let _ = &a * &b;
}

#[test]
fn display_formats_rows() {
    let a = m(2, 2, &[1.0, 2.5, -3.0, 4.125]);
    assert_eq!(a.to_string(), "1.00 2.50\n-3.00 4.12");
    assert_eq!(m(1, 1, &[7.0]).to_string(), "7.00");
}

#[test]
fn pow_by_squaring_gives_fibonacci() {
    let fib = m(2, 2, &[1.0, 1.0, 1.0, 0.0]);
    assert_eq!(fib.pow(0).unwrap(), Matrix::identity(2));
    assert_eq!(fib.pow(1).unwrap(), fib);
    let p = fib.pow(10).unwrap();
    assert_eq!(p[(0, 1)], 55.0);
    let p = fib.pow(50).unwrap();
    assert_eq!(p[(0, 1)], 12586269025.0);
    assert_eq!(
        m(2, 3, &[0.0; 6]).pow(2),
        Err(MatrixError::DimensionMismatch)
    );
}
