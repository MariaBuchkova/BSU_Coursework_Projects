# Adjacency Matrix

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 64 MB  

A basic graph representation problem: build the adjacency matrix of an undirected graph given as a list of edges.

## Problem

An undirected graph is given by a list of edges. Build the adjacency matrix of this graph. It is guaranteed that the graph has no loops and no multiple edges.

### Input

The first line contains two integers `n` and `m` — the number of vertices (`1 <= n <= 100`) and the number of edges (`0 <= m <= n * (n - 1) / 2`). Vertices are numbered from `1` to `n`.  
The next `m` lines describe the edges: each line contains two space-separated vertices `u` and `v` (`1 <= u, v <= n`, `u != v`) connected by an edge.

### Output

Output the adjacency matrix of the graph: `n` lines of `n` numbers (`0` or `1`), separated by spaces.

## Examples

| **input.txt** | **output.txt** |
| :--- | :--- |
| 3 2<br>1 2<br>2 3 | 0 1 0<br>1 0 1<br>0 1 0 |
| 4 3<br>1 2<br>1 3<br>2 4 | 0 1 1 0<br>1 0 0 1<br>1 0 0 0<br>0 1 0 0 |

## Solution & Algorithm Explanation

Create an `n x n` matrix initialized with zeros. For each edge `(u, v)`, set both `matrix[u - 1][v - 1]` and `matrix[v - 1][u - 1]` to `1`, since the graph is undirected. After processing all edges, print the matrix row by row.

### Complexity

- **Time:** `O(n^2 + m)` — initializing and printing the matrix takes `O(n^2)`, and processing all edges takes `O(m)`.
- **Memory:** `O(n^2)` — to store the adjacency matrix.