using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Граф перекрёстков города. По нему полиция и патрули строят маршрут
    /// по улицам, а не едут напрямую через здания.
    /// </summary>
    public static class RoadGraph
    {
        /// <summary>Индекс ближайшей оси улицы к заданной координате.</summary>
        public static int NearestAxisIndex(float value)
        {
            int best = 0;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < CityLayout.RoadAxes.Length; i++)
            {
                float distance = Mathf.Abs(value - CityLayout.RoadAxes[i]);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = i;
            }

            return best;
        }

        /// <summary>Ближайший перекрёсток к точке: индексы по X и Z.</summary>
        public static void NearestIntersection(Vector3 position, out int column, out int row)
        {
            column = NearestAxisIndex(position.x);
            row = NearestAxisIndex(position.z);
        }

        /// <summary>Точка перекрёстка по индексам.</summary>
        public static Vector3 IntersectionPoint(int column, int row)
        {
            int length = CityLayout.RoadAxes.Length;
            column = Mathf.Clamp(column, 0, length - 1);
            row = Mathf.Clamp(row, 0, length - 1);
            return new Vector3(CityLayout.RoadAxes[column], 0.1f, CityLayout.RoadAxes[row]);
        }

        /// <summary>
        /// Кратчайший маршрут по улицам между двумя перекрёстками.
        /// Возвращает список точек без стартового перекрёстка.
        /// </summary>
        public static List<Vector3> FindRoute(int fromColumn, int fromRow, int toColumn, int toRow)
        {
            var route = new List<Vector3>();
            int length = CityLayout.RoadAxes.Length;
            if (length == 0) return route;

            fromColumn = Mathf.Clamp(fromColumn, 0, length - 1);
            fromRow = Mathf.Clamp(fromRow, 0, length - 1);
            toColumn = Mathf.Clamp(toColumn, 0, length - 1);
            toRow = Mathf.Clamp(toRow, 0, length - 1);

            if (fromColumn == toColumn && fromRow == toRow) return route;

            var open = new List<int>();
            var cameFrom = new Dictionary<int, int>();
            var gScore = new Dictionary<int, int>();
            var closed = new HashSet<int>();

            int start = Node(fromColumn, fromRow);
            int goal = Node(toColumn, toRow);

            gScore[start] = 0;
            open.Add(start);

            while (open.Count > 0)
            {
                int current = BestNode(open, gScore, goal, length);
                open.Remove(current);

                if (current == goal)
                {
                    BuildRoute(current, cameFrom, length, route);
                    return route;
                }

                if (!closed.Add(current)) continue;

                int column = current / length;
                int row = current % length;

                TryNeighbour(column - 1, row, current, open, cameFrom, gScore, closed, length);
                TryNeighbour(column + 1, row, current, open, cameFrom, gScore, closed, length);
                TryNeighbour(column, row - 1, current, open, cameFrom, gScore, closed, length);
                TryNeighbour(column, row + 1, current, open, cameFrom, gScore, closed, length);
            }

            // Маршрута нет (город всегда связный, но на всякий случай).
            return route;
        }

        private static int Node(int column, int row) => column * CityLayout.RoadAxes.Length + row;

        private static void TryNeighbour(int column, int row, int current, List<int> open,
                                         Dictionary<int, int> cameFrom, Dictionary<int, int> gScore,
                                         HashSet<int> closed, int length)
        {
            if (column < 0 || column >= length || row < 0 || row >= length) return;

            int neighbour = Node(column, row);
            if (closed.Contains(neighbour)) return;

            int tentative = gScore[current] + 1;
            if (gScore.TryGetValue(neighbour, out int known) && known <= tentative) return;

            cameFrom[neighbour] = current;
            gScore[neighbour] = tentative;

            if (!open.Contains(neighbour)) open.Add(neighbour);
        }

        private static int BestNode(List<int> open, Dictionary<int, int> gScore, int goal, int length)
        {
            int best = open[0];
            int bestScore = int.MaxValue;

            foreach (int node in open)
            {
                gScore.TryGetValue(node, out int cost);
                int estimate = cost + Heuristic(node, goal, length);
                if (estimate >= bestScore) continue;
                bestScore = estimate;
                best = node;
            }

            return best;
        }

        private static int Heuristic(int node, int goal, int length)
        {
            int column = node / length;
            int row = node % length;
            int goalColumn = goal / length;
            int goalRow = goal % length;
            return Mathf.Abs(column - goalColumn) + Mathf.Abs(row - goalRow);
        }

        private static void BuildRoute(int current, Dictionary<int, int> cameFrom, int length, List<Vector3> route)
        {
            while (cameFrom.TryGetValue(current, out int previous))
            {
                route.Add(IntersectionPoint(current / length, current % length));
                current = previous;
            }

            route.Reverse();
        }
    }
}
