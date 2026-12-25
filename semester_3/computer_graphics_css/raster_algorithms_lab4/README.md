# Raster Algorithms

A WPF application for visualizing and comparing basic rasterization algorithms.

Raster Algorithms allows you to construct line segments and circles on a pixel grid using different rasterization methods. It displays the generated pixels alongside ideal geometric shapes and provides performance measurements for comparing the implemented algorithms.

The project focuses on understanding how geometric primitives are converted into discrete pixels and how different algorithms affect rasterization accuracy and execution time.

## Features

* Draw line segments using different rasterization algorithms
* Draw circles using the Bresenham circle algorithm
* Configure line endpoints and circle radius
* Visualize individual pixels on a coordinate grid
* Compare rasterized shapes with their ideal geometric representations
* Zoom and pan around the drawing area
* Automatically fit the drawing to the available canvas
* Display cursor coordinates and pixel information
* Measure algorithm execution time
* Run automated performance tests on large datasets
* Display benchmarking results as graphs and tables

## Rasterization Algorithms

The application implements four rasterization methods.

* **Step-by-Step Algorithm** — generates pixels by incrementally moving along the line and determining the next pixel position.
* **Digital Differential Analyzer (DDA)** — calculates the line using incremental coordinate updates based on the slope.
* **Bresenham Line Algorithm** — uses an integer error term to determine which pixel should be selected at each step, avoiding floating-point calculations in the main iteration.
* **Bresenham Circle Algorithm** — constructs a circle using incremental error calculations and eight-way symmetry.

The first three algorithms are designed for line segments, while the Bresenham circle algorithm generates circular outlines.

All algorithms write their results into a pixel buffer, which is then rendered by the custom drawing canvas.

## Visualization

The application provides a coordinate-based drawing canvas that displays the generated raster pixels.

Rasterized pixels are shown together with the corresponding ideal geometric primitive, making it possible to observe differences between continuous geometry and its discrete representation.

The canvas supports interactive navigation:

* Zooming with the mouse wheel
* Panning by dragging with the left mouse button
* Increasing and decreasing the zoom level using buttons
* Automatically fitting the current drawing into the available area

The application also displays the current cursor coordinates, whether the corresponding pixel is filled, and the current zoom level.

## Performance Measurement

The application measures the execution time of each rasterization algorithm.

For an individual primitive, the algorithm is executed multiple times, and the average execution time is calculated over 1000 runs.

The displayed information includes:

* Number of algorithm iterations
* Number of filled pixels
* Average execution time in microseconds

This allows the performance of different rasterization methods to be examined using the same geometric input.

## Benchmarking

A separate testing mode compares the performance of the three line rasterization algorithms:

* Step-by-Step
* DDA
* Bresenham

The benchmark generates three datasets, each containing 100,000 line segments. The datasets use different maximum segment lengths:

| Test | Number of segments | Maximum length |
|------|-------------------|----------------|
| Test 1 | 100,000 | 100 |
| Test 2 | 100,000 | 1,000 |
| Test 3 | 100,000 | 10,000 |

The starting coordinates are generated randomly within a fixed coordinate range, while the segment directions and lengths are randomized.

Each algorithm is executed on the same dataset. The benchmark performs a warm-up before measuring execution time and records the total number of iterations.

The results include:

* Total execution time in milliseconds
* Average time per segment
* Total number of iterations

Two graphs are generated to compare the algorithms: total execution time and average execution time per iteration.

## Test Data

Generated test datasets are stored as text files in the `tests` directory.

Each file contains the number of segments followed by their coordinates:

* Starting X coordinate
* Starting Y coordinate
* Ending X coordinate
* Ending Y coordinate

This makes the benchmark inputs easy to inspect and reuse.

## Implementation

The project uses a custom pixel buffer and drawing canvas rather than relying on built-in line rasterization for the algorithm results.

Each algorithm independently determines which pixels should be filled. The resulting boolean array is then rendered by the WPF interface.

Performance tests run in a background task so that the main window remains responsive while large datasets are being processed.