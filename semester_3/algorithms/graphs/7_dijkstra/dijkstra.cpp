#include <iostream>
#include <fstream>
#include <vector>
#include <queue>
#include <functional>
#include <climits>

struct Edge {
    int from;
    int to;
    long long w;
};

struct HeapItem {
    long long d;
    int from;
    int to;

    bool operator>(const HeapItem& other) const {
        return d > other.d;
    }
};

int main() {

    std::ifstream in("input.txt");
    int n, m;
    in >> n >> m;

    std::vector<std::vector<Edge>> adj(n + 1);
    int u, v;
    long long w;
    for (int i = 0; i < m; ++i) {
        in >> u >> v >> w;
        adj[u].push_back({ u, v, w });
        adj[v].push_back({ v, u, w });
    }

    std::vector<long long> dist(n + 1, LLONG_MAX);
    std::vector<int> pred(n + 1, -1);
    std::vector<bool> processed(n + 1, false);

    std::priority_queue<HeapItem, std::vector<HeapItem>, std::greater<HeapItem>> q;

    int start = 1;
    q.push({ 0, -1, start });

    while (!q.empty()) {
        HeapItem cur = q.top();
        q.pop();

        int x = cur.to;
        if (processed[x]) {
            continue;
        }

        processed[x] = true;
        dist[x] = cur.d;
        pred[x] = cur.from;

        for (const Edge& e : adj[x]) {
            if (!processed[e.to]) {
                q.push({ dist[x] + e.w, e.from, e.to });
            }
        }
    }

    std::ofstream out("output.txt");
    out << dist[n];

    return 0;
}