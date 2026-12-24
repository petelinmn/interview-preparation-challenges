mod types;
pub use types::*;

#[cfg(not(feature = "solution"))]
mod stub;
#[cfg(not(feature = "solution"))]
#[allow(unused_imports)]
pub use stub::*;

#[cfg(feature = "solution")]
mod solution;
#[cfg(feature = "solution")]
#[allow(unused_imports)]
pub use solution::*;

#[cfg(test)]
mod demo;
#[cfg(test)]
mod tests;
