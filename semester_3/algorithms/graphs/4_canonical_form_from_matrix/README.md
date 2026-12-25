# Canonical Form (from Adjacency Matrix)

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 256 MB  

A representation problem on a rooted tree: convert its adjacency matrix into the canonical parent array.

## Problem

You are given a directed graph that is a rooted tree. Vertices are numbered from `1` to `n`, and the arcs are directed from the root to the leaves.

Output the canonical representation of this tree: an array `P` of size `n`, where `p_i` is the parent of vertex `i`, and `p_i = 0` if vertex `i` is the root.

### Input

The first line contains a single integer `n` (`1 <= n <= 100`).  
The next `n` lines contain the adjacency matrix of the graph. If there is an arc going from vertex `i` to vertex `j`, the `j`-th number in the `i`-th row is `1`, otherwise `0`. Numbers are separated by single spaces. It is guaranteed that the input graph is a rooted tree.

### Output

Print `n` numbers — the elements of the array `P`.

## Example

| **input.txt** | **output.txt** |
| :--- | :--- |
| 6<br>0 0 0 0 0 0<br>0 0 0 0 0 0<br>1 1 0 0 1 0<br>0 0 0 0 0 0<br>0 0 0 1 0 1<br>0 0 0 0 0 0 | 3 3 0 5 3 5 |

## Solution & Algorithm Explanation

Since all arcs in the tree are directed from parent to child, an entry `matrix[i][j] = 1` means that vertex `i` is the parent of vertex `j`.

Create an array of size `n` initialized with zeros. The root has no incoming arcs, so its value remains `0`. While reading the matrix row by row, whenever `matrix[i][j] == 1`, assign `parent[j] = i + 1`. After reading the entire matrix, print the array.

### Complexity

- **Time:** `O(n^2)` — reading and scanning the full `n x n` adjacency matrix.
- **Memory:** `O(n)` — to store the parent array (the matrix is processed on the fly).