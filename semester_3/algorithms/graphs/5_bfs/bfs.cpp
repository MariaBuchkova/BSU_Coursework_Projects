#include <fstream>
#include <vector>

int main() {
    std::ifstream in("input.txt");

    int n;
    in >> n;
    std::vector<std::vector<int>> a(n, std::vector<int>(n));
    for (int i = 0; i < n; ++i) {
        for (int j = 0; j < n; ++j) {
            in >> a[i][j];
        }
    }

    std::vector<int> mark(n, 0), order;

    for (int s = 0, h = 0; s < n; ++s) {
        if (!mark[s]) {
            order.push_back(s);
            mark[s] = order.size();
        }
        for (; h < order.size(); ++h) {
            for (int v = 0; v < n; ++v) {
                if (a[order[h]][v] && !mark[v]) {
                    order.push_back(v);
                    mark[v] = order.size();
                }
            }
        }
    }

    std::ofstream out("output.txt");
    
    for (int i = 0; i < n; ++i) {
        out << mark[i] << ' ';
    }
    
    out.close();
    return 0;
}