#include <iostream>
#include <fstream>
#include <vector>

int main() {
    std::ifstream in("input.txt");
    int n, m;
    in >> n >> m;

    std::vector<std::vector<int>> g(n);

    int u, v, p = 0;
    for (int i = 0;i < m;++i) {
        in >> u >> v;
        g[u-1].push_back(v);
        g[v-1].push_back(u);
    }
    
    std::ofstream out("output.txt");

    for (size_t i = 0; i < n;++i) {
        p = g[i].size();
        out << p << ' ';
        for (size_t j = 0;j < p;++j)
            out << g[i][j] << ' ';
        out << '\n';
    }
    out.close();
    return 0;
}