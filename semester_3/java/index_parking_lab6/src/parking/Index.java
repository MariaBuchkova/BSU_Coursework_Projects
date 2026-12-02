
package parking;

import java.io.*;
import java.util.*;
import java.util.zip.*;

interface IndexBase {
	String[] getKeys(Comparator<String> comp);
	void put(String key, long value);
    boolean contains(String key);
    Long[] get(String key);
}

class IndexOne2N implements Serializable, IndexBase {

    // class release version:
    private static final long serialVersionUID = 1L;

    private TreeMap<String, Vector<Long>> map;

    public IndexOne2N() {
        map = new TreeMap<String, Vector<Long>>();
    }

    public String[] getKeys(Comparator<String> comp) {
        String[] result = map.keySet().toArray(new String[0]);
        Arrays.sort(result, comp);
        return result;
    }

    public void put(String key, long value) {
        Vector<Long> arr = map.get(key);

        if (arr == null) {
            arr = new Vector<Long>();
        }

        arr.add(Long.valueOf(value));
        map.put(key, arr);
    }

    public boolean contains(String key) {
        return map.containsKey(key);
    }

    public Long[] get(String key) {
        return map.get(key).toArray(new Long[0]);
    }
}

public class Index implements Serializable, Closeable {

    // class release version:
    private static final long serialVersionUID = 1L;

    IndexOne2N numbers;
    IndexOne2N owners;
    IndexOne2N times;

    public void put(ParkingRecord rec, long value) {
        numbers.put(rec.number, value);
        owners.put(rec.owner, value);
        times.put(rec.minutesKey(), value);
    }

    public Index() {
        numbers = new IndexOne2N();
        owners = new IndexOne2N();
        times = new IndexOne2N();
    }

    public static Index load(String name)
            throws IOException, ClassNotFoundException {

        Index obj = null;

        try {
            FileInputStream file = new FileInputStream(name);

            try (ZipInputStream zis = new ZipInputStream(file)) {

                ZipEntry zen = zis.getNextEntry();

                if (zen.getName().equals(Buffer.zipEntryName) == false) {
                    throw new IOException("Invalid block format");
                }

                try (ObjectInputStream ois = new ObjectInputStream(zis)) {
                    obj = (Index) ois.readObject();
                }
            }

        } catch (FileNotFoundException e) {
            obj = new Index();
        }

        if (obj != null) {
            obj.save(name);
        }

        return obj;
    }

    private transient String filename = null;

    public void save(String name) {
        filename = name;
    }

    public void saveAs(String name) throws IOException {

        FileOutputStream file = new FileOutputStream(name);

        try (ZipOutputStream zos = new ZipOutputStream(file)) {

            zos.putNextEntry(new ZipEntry(Buffer.zipEntryName));
            zos.setLevel(ZipOutputStream.DEFLATED);

            try (ObjectOutputStream oos = new ObjectOutputStream(zos)) {
                oos.writeObject(this);
                oos.flush();
                zos.closeEntry();
                zos.flush();
            }
        }
    }

    public void close() throws IOException {
        saveAs(filename);
    }
}
