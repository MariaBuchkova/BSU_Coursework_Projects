# Build the Roads

**Input file:** `input.txt`  
**Output file:** `output.txt`  
**Time limit:** 1 second  
**Memory limit:** 256 MB  

A connectivity problem on an undirected graph: find the minimum number of new roads needed to make all cities connected.

## Problem

There are `N` cities numbered from `1` to `N`, and `M` roads between them. Each road connects two cities, and roads can be traveled in both directions.

Determine the minimum number of new roads that must be built so that every city can reach every other city.

### Input

The first line contains an integer `N` — the number of cities (`1 <= N <= 100 000`).  
The second line contains an integer `M` — the number of existing roads (`0 <= M <= 100 000`).  
The next `M` lines contain pairs `u` and `v` describing a road between cities `u` and `v` (`1 <= u, v <= N`, `u != v`).

### Output

Print a single number — the minimum number of roads to add so that the road network becomes connected.

## Examples

| **input.txt** | **output.txt** |
| :--- | :--- |
| 3<br>4<br>1 2<br>2 3<br>1 2<br>3 1 | 0 |
| 3<br>0 | 2 |

## Solution & Algorithm Explanation

Build the undirected graph from the given roads and find the number of connected components using DFS or BFS.

If the graph has `K` connected components, then `K - 1` new roads are enough to connect them into a single component: connect one city from each component to a city from the next component. Fewer roads cannot connect `K` components.

Duplicate roads do not affect the result, since connectivity is determined only by whether vertices are reachable from each other.

### How the Algorithm Works

1. Build adjacency lists for the `N` cities from the `M` roads.
2. Traverse all cities from `1` to `N`. If a city has not been visited yet, start a DFS/BFS from it and mark all reachable cities as visited.
3. Increment the component counter each time a new traversal starts.
4. Output `components - 1`.

### Complexity

- **Time:** `O(N + M)` — each city and each road is processed a constant number of times.
- **Memory:** `O(N + M)` — adjacency lists and the visited array.