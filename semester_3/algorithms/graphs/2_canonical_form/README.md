# Canonical Form (from List of Arcs)

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 256 MB  

A representation problem on a rooted tree: convert a list of directed arcs into the canonical parent array.

## Problem

You are given a directed graph that is a rooted tree. Vertices are numbered from `1` to `n`, and the arcs are directed from the root to the leaves.

Output the canonical representation of this tree: an array `P` of size `n`, where `p_i` is the parent of vertex `i`, and `p_i = 0` if vertex `i` is the root.

### Input

The first line contains a single integer `n` (`1 <= n <= 100 000`).  
The next `n - 1` lines describe the arcs. An arc going from vertex `u` to vertex `v` is given as two space-separated integers `u` and `v` (`1 <= u, v <= n`). It is guaranteed that the graph is a rooted tree.

### Output

Print `n` numbers — the elements of the array `P`.

## Example

| **input.txt** | **output.txt** |
| :--- | :--- |
| 6<br>3 2<br>5 4<br>3 1<br>3 5<br>5 6 | 3 3 0 5 3 5 |

## Solution & Algorithm Explanation

Because all arcs in the tree are directed from parent to child, every arc `(u, v)` directly tells us that `u` is the parent of `v`.

Create an array of size `n` initialized with zeros. The root vertex has no incoming arc, so its entry naturally remains `0`. For each of the `n - 1` arcs `(u, v)`, assign `parent[v - 1] = u`. After reading all arcs, print the array.

### Complexity

- **Time:** `O(n)` — each vertex and each arc is processed once.
- **Memory:** `O(n)` — to store the parent array.