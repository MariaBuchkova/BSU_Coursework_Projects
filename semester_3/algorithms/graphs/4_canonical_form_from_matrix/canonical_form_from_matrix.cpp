#include <iostream>
#include <fstream>
#include <vector>

int main() {
    std::ifstream in("input.txt");
    int n = 0;
    in >> n;

    std::vector<int> p(n, 0);

    for (int i = 0; i < n; ++i) {
        for (int j = 0; j < n; ++j) {
            int x;
            in >> x;
            if (x == 1) {
                p[j] = i + 1;
            }
        }
    }

    std::ofstream out("output.txt");

    for (int i = 0; i < n; ++i) {
        out << p[i] << ' ';
    }
    out.close();
    return 0;
}