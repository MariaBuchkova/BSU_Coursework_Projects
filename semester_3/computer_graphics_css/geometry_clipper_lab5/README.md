# Geometry Clipper

A WPF application for visualizing, testing and comparing geometric clipping algorithms.

Geometry Clipper provides an interactive environment for working with line segments and polygons. It allows you to apply different clipping algorithms, inspect their geometric results, and compare the performance of spatial indexing against brute-force processing.

The project focuses on computational geometry, including segment clipping, polygon intersections, spatial data structures and algorithm benchmarking.

## Features

* Visualize line segments, polygons and clipping regions
* Clip line segments against rectangular windows
* Clip line segments against convex polygons
* Clip polygons using the Weiler–Atherton algorithm
* Generate random geometric scenes
* Load and save scenes from text files
* Export visualizations as PNG images
* Use predefined geometric test cases
* Generate large datasets for performance experiments
* Enable or disable AABB prefiltering
* Enable or disable quadtree-based spatial indexing
* Display clipping statistics and query information

## Segment Clipping

The application implements several algorithms for clipping line segments.

* **Cohen–Sutherland** — uses region outcodes and bitwise operations to quickly reject invisible segments and calculate intersections with a rectangular clipping window.
* **Midpoint Subdivision** — recursively divides a segment into smaller parts until its visible portion can be determined.
* **Cyrus–Beck** — clips line segments against convex polygons using parametric equations and polygon edge normals.

The algorithms can be applied to the same geometric data, making it possible to compare their behavior in different intersection scenarios.

An additional axis-aligned bounding box (AABB) prefilter can reject segments that cannot intersect the clipping region before the main clipping algorithm is executed.

## Polygon Clipping

Polygon clipping is implemented using the Weiler–Atherton algorithm.

The algorithm calculates intersections between polygon boundaries, inserts intersection points into polygon contours and traverses the resulting structures to construct the clipped regions.

Unlike simpler polygon clipping approaches, it supports concave polygons and can produce multiple disconnected contours.

The implementation also supports polygons with holes and uses the even-odd rule for point classification.

The application provides predefined examples covering different geometric configurations, including:

* Complete containment
* No intersection
* Partial overlap
* Boundary touching
* Concave polygons
* Multiple resulting contours
* Polygons containing holes
* Self-intersecting polygons

## Spatial Indexing

For processing large collections of line segments, the application implements a quadtree.

The quadtree recursively divides the geometric space into four smaller regions. Segments are stored in the leaves whose cells they intersect.

This allows clipping queries to examine only relevant spatial regions instead of processing the entire dataset.

The implementation includes:

* Configurable maximum tree depth
* Configurable maximum number of segments per leaf
* Spatial sorting of segments using Morton-style keys
* Querying candidate segments inside a rectangular region
* Avoiding duplicate segment processing across multiple cells
* Collecting query statistics
* Comparing indexed queries with brute-force clipping

The quadtree can be enabled or disabled, allowing direct comparison of both approaches.

## Testing

The project includes predefined test cases for segment and polygon clipping.

Segment tests cover:

* Segments completely inside or outside the clipping window
* Intersections with multiple window boundaries
* Horizontal and vertical segments
* Segments passing through window vertices
* Zero-length segments
* Boundary-touching cases
* Degenerate geometric configurations

Polygon tests cover:

* Convex and concave polygons
* Different intersection configurations
* Multiple disconnected result contours
* Holes and nested contours
* Self-intersecting polygons
* Concave clipping regions

The test runner checks the resulting geometry against expected results. Polygon results are additionally verified using a grid of sample points and even-odd point classification.

## Benchmarking

The application includes a dedicated benchmarking window for evaluating quadtree performance.

Two experiments are performed.

**Tree Depth Analysis**

Measures how the average clipping query time changes with different maximum quadtree depths while keeping the dataset size fixed.

**Data Density Analysis**

Measures how query performance changes as the number of line segments increases, using the best depth identified in the first experiment.

Both experiments compare quadtree-based clipping against brute-force processing.

The benchmark records:

* Quadtree construction time
* Number of visited nodes
* Number of candidate segments
* Number of visible segments
* Average query execution time

The results are displayed as graphs and can be exported to CSV or PNG files.

## Scene Management

Geometric scenes can be loaded from and saved to text files.

A scene can contain:

* Line segments
* A rectangular clipping window
* A convex clipping polygon
* Multiple subject polygons

The scene parser supports a structured format with named sections, as well as a simpler segment-based input format.

Comments are supported in scene files, making it easier to document test data and create reusable geometric examples.

## Visualization

The application provides an interactive canvas for exploring geometric data and clipping results.

Different modes are available for segment clipping, polygon clipping and processing large datasets.

Additional controls allow you to:

* Generate random segments
* Load predefined geometric examples
* Fit the scene into the available view
* Toggle animation
* Enable or disable AABB prefiltering
* Enable or disable quadtree indexing
* Control the number of dynamically processed segments per frame
* Display all geometric objects

The interface also displays cursor coordinates and clipping statistics, helping to understand how the algorithms process the selected scene.

## Implementation

The project separates geometric calculations from the WPF presentation layer.

Core geometry classes implement points, segments, bounding boxes and clipping algorithms. The quadtree handles spatial indexing, while the scene I/O component manages loading and saving geometric data.

The custom canvas is responsible for visualization and interactive scene rendering.

This separation makes it easier to test individual algorithms, compare different implementations and extend the application with additional geometric operations.