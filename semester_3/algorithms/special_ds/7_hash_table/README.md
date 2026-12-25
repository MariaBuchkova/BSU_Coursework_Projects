# Hash Table

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 256 MB  

A simulation problem on a hash table with open addressing: insert `n` keys sequentially and output the final state of the table.

## Problem

A hash table consists of `m` cells numbered from `0` to `m - 1`. Collisions are resolved using **open addressing**. The probing function

\[
h(x, i) = ((x \bmod m) + c \cdot i) \bmod m
\]

defines the linear sequence of probed cells, where `x` is the key, `i` is the probe number (`i = 0, 1, 2, ...`), and `c` is a constant.

A sequence of `n` keys is added to the table. If a key is already present in the table, it is not inserted again. Determine which key is stored in each cell after all operations are completed.

### Input

The first line contains three integers separated by spaces: table size `m` (`2 <= m <= 10 000`), constant `c` (`1 <= c <= m - 1`), and the number of keys `n` (`0 <= n <= 10 000`). The number `c` is coprime to `m`.  
The next `n` lines contain the keys to be added — integers from `0` to `10^9`. Keys may repeat, and there is guaranteed to be enough space for all unique keys.

### Output

Output exactly `m` numbers: the `i`-th number describes cell `i` (`0 <= i <= m - 1`). If the cell is empty, output `-1`, otherwise output the key stored in it.

## Examples

| **input.txt** | **output.txt** |
| :--- | :--- |
| 10 1 9<br>11<br>21<br>35<br>4<br>32<br>5<br>6<br>70<br>100 | 70 11 21 32 4 35 5 6 100 -1 |
| 4 3 2<br>2<br>6 | -1 6 2 -1 |

**Explanation for the first example (`m = 10, c = 1`):**
- `11` → cell `1`
- `21` → cell `1` is occupied → cell `2`
- `35` → cell `5`
- `4` → cell `4`
- `32` → cell `2` is occupied → cell `3`
- `5` → cell `5` is occupied → cell `6`
- `6` → cell `6` is occupied → cell `7`
- `70` → cell `0`
- `100` → cell `0` is occupied → cells `1..7` are occupied → cell `8`

Final table: `70 11 21 32 4 35 5 6 100 -1`.

**Explanation for the second example (`m = 4, c = 3`):**
- `2` → cell `2`
- `6` → cell `2` is occupied → `(2 + 3) % 4 = 1` → cell `1`

Final table: `-1 6 2 -1`.

---

## Solution & Algorithm Explanation

The problem is solved by **direct simulation** of open addressing.

Because `c` is coprime to `m`, the sequence `((x mod m) + c * i) mod m` visits every cell of the table exactly once for `i = 0 ... m - 1`. Therefore, for each key, at most `m` probes are needed to either find an already existing key or find an empty cell.

### How the Algorithm Works

1. Initialize the table of size `m` with `-1`, marking all cells as empty.
2. For each of the `n` keys:
   - Compute the initial position `pos = x % m`.
   - Probe up to `m` cells:
     - If the cell already contains `x`, stop processing this key (avoid duplicates).
     - If the cell is empty (`-1`), place `x` into it and stop.
     - Otherwise, move to the next cell using `pos = (pos + c) % m`.
3. Output the contents of all `m` cells separated by spaces.

### Complexity
- **Time:** `O(n * m)` in the worst case (at most `m` probes per key).
- **Memory:** `O(m)` to store the table.