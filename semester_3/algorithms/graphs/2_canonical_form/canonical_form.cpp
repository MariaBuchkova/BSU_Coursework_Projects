#include <iostream>
#include <fstream>
#include <vector>

int main() {
    std::ifstream in("input.txt");
    int n = 0;
    in >> n;

    std::vector<int> adj(n,0);

    for (int i = 0; i < n-1; ++i) {
        int u, v;
        in >> u >> v;
        adj[v-1] = u;
    }

    std::ofstream out("output.txt");

    for (int i = 0; i < n; ++i) {
        out << adj[i] << ' ';
    }
    out.close();
    return 0;
}