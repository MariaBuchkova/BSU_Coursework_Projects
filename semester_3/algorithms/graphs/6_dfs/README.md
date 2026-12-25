# Depth-First Search

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 256 MB  

A graph traversal problem: determine the label each vertex receives during a depth-first search of a directed graph given by its adjacency matrix.

## Problem

A depth-first search was performed on a directed graph given by its adjacency matrix. Whenever there was an ambiguous choice of the next vertex, the vertex with the smaller number was always chosen. During the search, each vertex received a label at the moment it was visited (labels are numbered starting from `1`). Determine the label received by each vertex of the graph.

### Input

The first line contains a single integer `n` — the number of vertices of the digraph (`1 <= n <= 100`). Vertices are numbered from `1` to `n`.  
Next, the adjacency matrix of the graph is given: `n` lines of `n` numbers (`0` or `1`), separated by single spaces. It is guaranteed that all elements on the main diagonal are zero.

### Output

Print `n` numbers, where the `i`-th number is the label received by vertex `i`.

## Example

| **input.txt** | **output.txt** |
| :--- | :--- |
| 7<br>0 1 1 0 0 0 0<br>0 0 0 0 1 0 0<br>0 1 0 1 1 0 0<br>0 1 0 0 1 0 0<br>0 0 0 0 0 1 0<br>0 0 0 1 0 0 0<br>0 0 0 0 0 1 0 | 1 2 6 5 3 4 7 |

## Solution & Algorithm Explanation

The adjacency matrix is read and depth-first search is simulated iteratively using a stack `st` and a `mark` array that stores the label of each visited vertex (`0` means unvisited).

If there are still unvisited vertices after the stack becomes empty, the traversal starts again from the smallest unvisited vertex. This ensures that all vertices, including those in unreachable components, receive labels.

For the vertex `u` at the top of the stack, we search for the smallest-numbered unvisited neighbor `v`. If such a neighbor exists, it is immediately assigned the next label and pushed onto the stack. If no unvisited neighbors remain, `u` is popped from the stack (backtracking).

After the traversal finishes, the `mark` array contains the label of every vertex, which is then printed.

### Complexity

- **Time:** `O(n^2)` — each vertex is pushed and popped at most once, and for each stack event at most `n` entries of the adjacency matrix row are scanned.
- **Memory:** `O(n^2)` — to store the adjacency matrix, plus `O(n)` for the stack and label array.