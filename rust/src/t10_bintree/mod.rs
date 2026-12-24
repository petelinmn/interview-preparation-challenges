#[cfg(not(feature = "solution"))]
mod stub;
#[cfg(not(feature = "solution"))]
pub use stub::*;

#[cfg(feature = "solution")]
mod solution;
#[cfg(feature = "solution")]
pub use solution::*;

#[cfg(test)]
mod tests;
