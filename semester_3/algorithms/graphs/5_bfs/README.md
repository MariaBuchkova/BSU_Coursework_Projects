# Breadth-First Search

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 256 MB  

A graph traversal problem: determine the label each vertex receives during a breadth-first search of a directed graph given by its adjacency matrix.

## Problem

A breadth-first search was performed on a directed graph given by its adjacency matrix. Whenever there was an ambiguous choice of the next vertex, the vertex with the smaller number was always chosen. During the search, each vertex received a label at the moment it was visited (labels are numbered starting from `1`). Determine the label received by each vertex of the graph (the search was performed until all vertices received labels).

### Input

The first line contains a single integer `n` — the number of vertices of the digraph (`1 <= n <= 100`). Vertices are numbered from `1` to `n`.  
Next, the adjacency matrix of the graph is given: `n` lines of `n` numbers (`0` or `1`), separated by single spaces. It is guaranteed that all elements on the main diagonal are zero.

### Output

Print `n` numbers, where the `i`-th number is the label received by vertex `i`.

## Example

| **input.txt** | **output.txt** |
| :--- | :--- |
| 7<br>0 1 1 0 0 0 0<br>0 0 0 0 1 0 0<br>0 1 0 1 1 0 0<br>0 1 0 0 1 0 0<br>0 0 0 0 0 1 0<br>0 0 0 1 0 0 0<br>0 0 0 0 0 1 0 | 1 2 3 5 4 6 7 |

## Solution & Algorithm Explanation

The adjacency matrix is read and BFS is simulated using a queue implemented as an array `order` with a head pointer `h`, plus a `mark` array that stores the label of each visited vertex.

If the queue is empty and some vertices are still unvisited, the traversal starts again from the smallest unvisited vertex — this way the search covers all vertices, including those not reachable from the previous components.

For each vertex popped from the queue, its neighbors are scanned in increasing order of their numbers, which automatically guarantees the tie-breaking rule: the vertex with the smaller number is chosen first. Each newly discovered vertex is immediately assigned the next label, equal to the current size of the queue.

After the traversal finishes, the `mark` array contains the label of every vertex, which is then printed.

### Complexity

- **Time:** `O(n^2)` — the adjacency matrix is scanned once per visited vertex.
- **Memory:** `O(n^2)` — to store the adjacency matrix.