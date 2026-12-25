# Dijkstra's Algorithm

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 64 MB  

A shortest path problem on an undirected weighted pseudograph: find the length of the shortest path between vertices `1` and `n`.

## Problem

You are given an undirected weighted pseudograph with `n` vertices numbered from `1` to `n`. Find the length of the shortest path between vertices `1` and `n`. It is guaranteed that a path from `1` to `n` exists.

### Input

The first line contains two integers `n` and `m` — the number of vertices (`1 <= n <= 200 000`) and the number of edges in the pseudograph (`0 <= m <= 300 000`).  
The next `m` lines describe the edges, one per line. Each edge is given by three integers `u_i`, `v_i`, `w_i`, where `u_i` and `v_i` are the endpoints and `w_i` is the length (`1 <= u_i, v_i <= n`, `0 <= w_i <= 11 111`).

### Output

Print the length of the shortest path.

## Examples

| **input.txt** | **output.txt** |
| :--- | :--- |
| 5 6<br>1 2 2<br>2 5 5<br>2 3 4<br>1 4 1<br>4 3 3<br>3 5 1 | 5 |
| 1 0 | 0 |
| 2 6<br>1 2 1<br>1 2 2<br>1 2 3<br>1 2 4<br>1 2 5<br>1 2 6 | 1 |
| 2 6<br>1 1 1<br>1 2 1<br>2 1 1<br>2 2 1<br>1 2 10<br>2 1 10 | 1 |
| 5 4<br>1 2 11111<br>2 3 11111<br>3 4 11111<br>4 5 11111 | 44444 |

## Solution & Algorithm Explanation

Since all edge weights are non-negative, Dijkstra's algorithm can be used. The graph is undirected and may contain loops and multiple edges, so both directions of each edge are added to the adjacency list, and duplicates do not affect correctness.

The algorithm maintains:

- `dist[v]` — the length of the shortest path from vertex `1` to vertex `v`;
- `processed[v]` — whether the final shortest distance to vertex `v` has already been fixed;
- a binary min-heap storing edge relaxation candidates `(d, from, to)`, where `d` is the candidate distance to `to`.

Initially, vertex `1` is placed in the heap with distance `0`. On each step, the candidate with the minimum distance is extracted from the heap. If its destination vertex `x` has already been processed, the item is ignored (lazy deletion). Otherwise, `x` is marked as processed, its final distance is set, and all outgoing edges from `x` leading to unprocessed vertices are pushed into the heap with the new candidate distance `dist[x] + w`.

The process continues until the heap becomes empty, after which `dist[n]` holds the length of the shortest `(1, n)` path.

### Complexity

- **Time:** `O(m log m)` — each edge relaxation pushes an item into the binary heap, and each heap operation takes `O(log m)`.
- **Memory:** `O(n + m)` — to store the adjacency list, arrays, and the heap.