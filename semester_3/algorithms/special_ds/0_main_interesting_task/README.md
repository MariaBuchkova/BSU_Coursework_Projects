# Interesting Problem

**Input file:** standard input  
**Output file:** standard output  
**Time limit:** 1.5 seconds  
**Memory limit:** 256 MB  

A counting problem on a permutation: count pairs of even elements separated by at least one odd element and satisfying an order condition.

## Problem

You are given a permutation of integers from `0` to `n - 1`.  
Count the number of ordered pairs `(i, j)` such that:

- `a_i * a_j + a_i + a_j` is even,
- `a_i > a_j`,
- `i < j`,
- there is at least one odd number between `a_i` and `a_j`.

### Input

The first line contains a single integer `n` (`1 <= n <= 2 * 10^6`).  
The second line contains the permutation of numbers from `0` to `n - 1`.

### Output

Print a single integer — the number of pairs satisfying all conditions.

## Examples

| **standard input** | **standard output** |
| :--- | :--- |
| 5<br>4 3 2 0 1 | 25 |
| 3 4 2 0 1 | 0 |

## Solution & Algorithm Explanation

First, simplify the parity condition:

> `a_i * a_j + a_i + a_j = (a_i + 1) * (a_j + 1) - 1`

This expression is even if and only if `(a_i + 1) * (a_j + 1)` is odd, which happens exactly when both `a_i` and `a_j` are **even**.  
So only pairs of even numbers need to be considered.

The permutation is processed from left to right. We maintain:

- a Fenwick tree over values, storing the even numbers that are already **active**;
- a block of even numbers seen since the last odd number;
- `alladd` — the total number of active even numbers.

When an odd number is encountered, all even numbers accumulated in the current block become active: each is added to the Fenwick tree and `alladd` is increased; the block is then cleared.  
This guarantees that every active even number has at least one odd number between it and any future position.

For the current even number `x`, we count how many active even numbers are greater than `x`:

> `alladd - prefixSum(x)`

where `prefixSum(x)` is the number of active values `<= x`.  
Each such active number `y` satisfies `y > x`, appears earlier (`i < j`), and is separated from `x` by at least one odd number. The result is added to the answer.

### Complexity
- **Time:** `O(n log n)` — each even number is inserted into the Fenwick tree at most once, and each even number performs one prefix query.
- **Memory:** `O(n)` — Fenwick tree, block, and auxiliary arrays.