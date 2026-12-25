using System.Collections.Generic;

namespace Lab6.Core
{
    public static class LetterModel
    {
        public static readonly double[,] Vertices =
        {
            {-2,-3, .5}, { 1,-3, .5}, { 2,-2, .5}, { 2,-.5, .5}, { 1, .5, .5},
            {-1, .5, .5}, {-1, 2, .5}, {1.8, 2, .5}, {1.8, 3, .5}, {-2, 3, .5},
            {-1,-2, .5}, {.7,-2, .5}, { 1,-1.7, .5}, { 1,-.8, .5}, {.7,-.5, .5}, {-1,-.5, .5},

            {-2,-3,-.5}, { 1,-3,-.5}, { 2,-2,-.5}, { 2,-.5,-.5}, { 1, .5,-.5},
            {-1, .5,-.5}, {-1, 2,-.5}, {1.8, 2,-.5}, {1.8, 3,-.5}, {-2, 3,-.5},
            {-1,-2,-.5}, {.7,-2,-.5}, { 1,-1.7,-.5}, { 1,-.8,-.5}, {.7,-.5,-.5}, {-1,-.5,-.5}
        };

        public static readonly List<int[]> Edges = BuildEdges();

        private static List<int[]> BuildEdges()
        {
            var edges = new List<int[]>();
            foreach (int shift in new[] { 0, 16 })
            {
                for (int i = 0; i < 10; i++) edges.Add(new[] { shift + i, shift + (i + 1) % 10 });
                for (int i = 0; i < 6; i++) edges.Add(new[] { shift + 10 + i, shift + 10 + (i + 1) % 6 });
            }
            for (int i = 0; i < 16; i++) edges.Add(new[] { i, i + 16 });
            return edges;
        }
    }
}
