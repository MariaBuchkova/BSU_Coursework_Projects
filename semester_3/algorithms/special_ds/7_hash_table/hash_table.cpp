#include <iostream>
#include <fstream>
#include <vector>

int main() {

    //std::ios_base::sync_with_stdio(false);
    //std::cin.tie(nullptr);

    std::ifstream in("input.txt");
    int m, c, n;
    in >> m; 
    in >> c; 
    in >> n;
    std::vector <long long> table(m, -1);

    long long x;
    int pos;

    while (n != 0) {
        in >> x;
        pos = x % m;

        for (int i = 0; i < m; ++i) {
            if (table[pos] == x) { break; }
            if (table[pos] == -1) {
                table[pos] = x;
                break;
            }
            pos = (pos + c) % m;
        }

        --n;
    }
    
    std::ofstream out("output.txt");

    for (int i = 0; i < m; ++i) {
        out << table[i] << " ";
    }
    out << "\n";

    out.close();

    return 0;
}