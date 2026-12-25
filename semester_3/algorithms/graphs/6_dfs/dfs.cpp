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

    std::vector<int> mark(n, 0), st;
    int label = 0;

    for (int s = 0; s < n; ++s) {
        if (mark[s]) continue;

        mark[s] = ++label;
        st.push_back(s);

        while (!st.empty()) {
            int u = st.back();
            int v = 0;
            while (v < n && (!a[u][v] || mark[v])) ++v;

            if (v < n) {
                mark[v] = ++label;
                st.push_back(v);
            } else {
                st.pop_back();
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