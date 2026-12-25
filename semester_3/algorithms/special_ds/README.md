# Special Data Structures and Algorithms

University practical works and algorithmic assignments completed as part of the university curriculum.

This section contains C++ implementations of algorithmic problems focused on special data structures, graph algorithms, greedy methods and efficient data processing.

Each task is presented as an independent project with its own problem description, solution explanation, implementation details, examples and complexity analysis.

The assignments cover a variety of algorithmic techniques, including heaps, hash tables, disjoint set union, Fenwick trees, square root decomposition, stack-based processing and greedy algorithms.

## Future works

### [**0_main_interesting_task**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/0_main_interesting_task)

A permutation counting problem focused on finding ordered pairs of even elements satisfying specific positional and ordering conditions, with at least one odd element between them.

The solution uses a Fenwick tree (Binary Indexed Tree) to efficiently count active elements greater than the current value. It processes the permutation from left to right and activates previously encountered even elements whenever an odd element is found.

The algorithm achieves O(n log n) time complexity and O(n) memory complexity. A Python implementation is planned.

### [**0_main_test_tubes**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/0_main_test_tubes)

A stack-based simulation problem involving chemical reactions between substances placed into a test tube one after another.

The solution uses a stack to represent the contents of the test tube. When a new substance is added, it reacts with the substance at the top of the stack if the reaction matrix defines a valid reaction. The resulting substance may trigger additional consecutive reactions.

The algorithm processes all additions in O(n² + m) time, where n is the number of substances and m is the number of added substances.

## Featured works

No featured works yet.

## Other works

| **Project** | **Description** |
| --- | --- |
| [**is_heapis**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/1_is_heapis) | Verification of the min-heap property in an array-based binary tree. |
| [**binomial_heap**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/2_binomial_heap) | Decomposition of a number into powers of two to determine the binomial trees forming a binomial heap. |
| [**huffman**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/3_huffman) | Greedy Huffman coding algorithm using two queues to calculate the total encoded text length. |
| [**build_roads**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/4_build_roads) | Dynamic graph connectivity using Disjoint Set Union, path compression and union by size. |
| [**destroy_roads**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/5_destroy_roads) | Reverse-time DSU algorithm for maintaining graph connectivity after sequential road destruction. |
| [**sum**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/6_sum) | Range Sum Queries with point updates using square root decomposition and block sums. |
| [**hash_table**](https://github.com/MariaBuchkova/BSU_Coursework_Projects/tree/main/semester_3/algorithms/special_ds/7_hash_table) | Hash table implementation using open addressing and configurable probing for collision resolution. |

## Technologies

- C++
- Algorithms and Data Structures
- Greedy Algorithms
- Binary Heaps and Binomial Heaps
- Huffman Coding
- Disjoint Set Union (DSU)
- Fenwick Trees (Binary Indexed Trees)
- Hash Tables and Open Addressing
- Stack-Based Algorithms
- Square Root Decomposition
- Graph Algorithms
- Sorting and Searching
- Time and Space Complexity Analysis