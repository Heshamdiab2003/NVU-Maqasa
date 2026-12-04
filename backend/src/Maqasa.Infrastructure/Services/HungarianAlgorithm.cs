namespace Maqasa.Infrastructure.Services;

/// <summary>
/// Classic O(n^3) Jonker-Volgenant / Hungarian algorithm for maximum-weight
/// one-to-one bipartite assignment on rectangular matrices.
/// </summary>
public static class HungarianAlgorithm
{
    /// <summary>
    /// Returns an array `assignment` of length `rows`, where `assignment[i]` is the
    /// assigned column index (0..cols-1), or -1 if row `i` is unassigned.
    /// </summary>
    public static int[] SolveMaxWeight(double[,] weights)
    {
        int rows = weights.GetLength(0);
        int cols = weights.GetLength(1);
        if (rows == 0 || cols == 0)
            return Enumerable.Repeat(-1, rows).ToArray();

        int n = Math.Max(rows, cols);
        double maxWeight = 0.0;
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
                if (weights[i, j] > maxWeight) maxWeight = weights[i, j];

        // Convert maximization to minimization on an n x n padded matrix
        var cost = new double[n + 1, n + 1];
        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= n; j++)
            {
                double w = (i <= rows && j <= cols) ? weights[i - 1, j - 1] : 0.0;
                cost[i, j] = maxWeight - w;
            }
        }

        var u = new double[n + 1];
        var v = new double[n + 1];
        var p = new int[n + 1];
        var way = new int[n + 1];

        for (int i = 1; i <= n; i++)
        {
            p[0] = i;
            int j0 = 0;
            var minv = new double[n + 1];
            Array.Fill(minv, double.PositiveInfinity);
            var used = new bool[n + 1];

            do
            {
                used[j0] = true;
                int i0 = p[j0];
                double delta = double.PositiveInfinity;
                int j1 = 0;

                for (int j = 1; j <= n; j++)
                {
                    if (used[j]) continue;
                    double cur = cost[i0, j] - u[i0] - v[j];
                    if (cur < minv[j])
                    {
                        minv[j] = cur;
                        way[j] = j0;
                    }
                    if (minv[j] < delta)
                    {
                        delta = minv[j];
                        j1 = j;
                    }
                }

                for (int j = 0; j <= n; j++)
                {
                    if (used[j])
                    {
                        u[p[j]] += delta;
                        v[j] -= delta;
                    }
                    else
                    {
                        minv[j] -= delta;
                    }
                }
                j0 = j1;
            } while (p[j0] != 0);

            do
            {
                int j1 = way[j0];
                p[j0] = p[j1];
                j0 = j1;
            } while (j0 != 0);
        }

        var result = Enumerable.Repeat(-1, rows).ToArray();
        for (int j = 1; j <= n; j++)
        {
            if (p[j] >= 1 && p[j] <= rows && j <= cols)
            {
                result[p[j] - 1] = j - 1;
            }
        }
        return result;
    }
}
