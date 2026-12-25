# Build Adjacency List

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 128 MB  

A basic graph representation problem: build the adjacency list of an undirected graph given as a list of edges.

## Problem

An undirected graph is given by a list of edges. Build the adjacency list of this graph. It is guaranteed that the graph has no loops and no multiple edges.

### Input

The first line contains two integers `n` and `m` — the number of vertices (`1 <= n <= 100 000`) and the number of edges (`0 <= m <= 200 000`). Vertices are numbered from `1` to `n`.  
The next `m` lines describe the edges: each line contains two space-separated vertices `u` and `v` (`1 <= u, v <= n`, `u != v`) connected by an edge.

### Output

Output the adjacency list of the graph as `n` lines. In the `i`-th line, print the number of vertices adjacent to vertex `i`, followed by the numbers of these vertices separated by spaces in arbitrary order.

## Example

| **input.txt** | **output.txt** |
| :--- | :--- |
| 5 4<br>1 2<br>4 3<br>2 4<br>2 3 | 1 2<br>3 3 4 1<br>2 2 4<br>2 2 3<br>0 |

## Solution & Algorithm Explanation

Create a vector of adjacency lists for `n` vertices. For each undirected edge `(u, v)`, add `v` to the list of vertex `u` and `u` to the list of vertex `v`, since edges can be traversed in both directions.

After processing all edges, print for each vertex the size of its adjacency list followed by all its neighbors.

### Complexity

- **Time:** `O(n + m)` — all edges are processed once, and all adjacency lists are printed once.
- **Memory:** `O(n + m)` — to store the adjacency lists.