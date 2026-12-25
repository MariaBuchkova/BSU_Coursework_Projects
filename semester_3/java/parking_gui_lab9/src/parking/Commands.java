package parking;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileNotFoundException;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.RandomAccessFile;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Comparator;
import java.util.List;

public class Commands {

    public interface ReadAction {

        void action(ParkingRecord rec, long pos, boolean zipped, String key);
    };

    static String fileName;
    static String idxName;
    static String fileNameBak;
    static String idxNameBak;
    static String path;

    static final String IDX_EXT = "idx";
    static String fileExt;

    static public synchronized void setFile(File file) {
        fileName = file.getName();
        path = file.getPath();
        path = path.substring(0, path.lastIndexOf(fileName));
        int dot = fileName.lastIndexOf('.');
        String base = (dot < 0) ? fileName : fileName.substring(0, dot);
        fileExt = (dot < 0) ? "dat" : fileName.substring(dot + 1);
        idxName = base + "." + IDX_EXT;
        fileNameBak = base + ".~" + fileExt;
        idxNameBak = base + ".~" + IDX_EXT;

        fileName = path + fileName;
        idxName = path + idxName;
        fileNameBak = path + fileNameBak;
        idxNameBak = path + idxNameBak;
    }

    private static synchronized void deleteBackup() {
        new File(fileNameBak).delete();
        new File(idxNameBak).delete();
    }

    private static synchronized void backup() {
        deleteBackup();
        new File(fileName).renameTo(new File(fileNameBak));
        new File(idxName).renameTo(new File(idxNameBak));
    }

    public static synchronized void deleteFile() {
        deleteBackup();
        new File(fileName).delete();
        new File(idxName).delete();
    }

    public static void fileCopy(String from, String to) throws IOException {
        byte[] buf = new byte[8192];
        int size;
        try ( FileInputStream fis = new FileInputStream(from);  FileOutputStream fos = new FileOutputStream(to)) {
            while ((size = fis.read(buf)) > 0) {
                fos.write(buf, 0, size);
            }
        }
    }

    private static synchronized void backupCopy() throws IOException {
        try {
            backup();
        } catch (Error | Exception ex) {
        }
        fileCopy(fileNameBak, fileName);
        fileCopy(idxNameBak, idxName);
    }

    public static synchronized void appendFile(boolean zipped, ParkingRecord rec)
            throws FileNotFoundException, IOException, ClassNotFoundException {
        try {
            backupCopy();
        } catch (FileNotFoundException ex) {
        }
        try ( Index idx = Index.load(idxName);  RandomAccessFile raf = new RandomAccessFile(fileName, "rw")) {
            if (rec == null) {
                return;
            }
            long pos = Buffer.writeObject(raf, rec, zipped);
            idx.put(rec, pos);
        }
    }

    public static synchronized List<String> readFile()
            throws FileNotFoundException, IOException, ClassNotFoundException {
        final ArrayList<String> list = new ArrayList<>();
        readFile(new ReadAction() {
            @Override
            public void action(ParkingRecord rec, long pos, boolean zipped, String key) {
                assert (rec != null);
                list.add(rec.toString());
            }
        });
        return list;
    }

    public static synchronized long readFile(ReadAction ra)
            throws FileNotFoundException, IOException, ClassNotFoundException {
        assert (ra != null);
        boolean[] wasZipped = new boolean[]{false};
        long pos, num = 0;
        try ( RandomAccessFile raf = new RandomAccessFile(fileName, "rw")) {
            while ((pos = raf.getFilePointer()) < raf.length()) {
                ParkingRecord rec = (ParkingRecord) Buffer.readObject(raf, pos, wasZipped);
                ra.action(rec, pos, wasZipped[0], null);
                num++;
            }
            System.out.flush();
        }
        return num;
    }

    private static IndexBase indexByArg(String arg, Index idx)
            throws IllegalArgumentException {
        switch (arg) {
            case "Number":
            case "n":
                return idx.numbers;
            case "Owner":
            case "o":
                return idx.owners;
            case "Time":
            case "t":
                return idx.times;
            default:
                throw new IllegalArgumentException("Invalid index specified: " + arg);
        }
    }

    // key as it is stored in the index:
    private static String normKey(String arg, String key)
            throws IllegalArgumentException {
        if (key == null) {
            throw new IllegalArgumentException("Key is empty");
        }
        key = key.trim();
        switch (arg) {
            case "Time":
            case "t":
                try {
                    return String.format("%08d", Long.parseLong(key));
                } catch (NumberFormatException e) {
                    throw new IllegalArgumentException("Invalid time key (minutes): " + key);
                }
            case "Number":
            case "n":
                return key.toUpperCase();
            default:
                return key;
        }
    }

    public static synchronized List<String> readFile(String arg, boolean reverse)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        final ArrayList<String> list = new ArrayList<>();
        readFile(arg, reverse, new ReadAction() {
            @Override
            public void action(ParkingRecord rec, long pos, boolean zipped, String key) {
                assert (rec != null);
                list.add(rec.toString());
            }
        });
        return list;
    }

    public static synchronized long readFile(String arg, boolean reverse, ReadAction ra)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        assert (ra != null);
        boolean[] wasZipped = new boolean[]{false};
        long num = 0;
        try ( Index idx = Index.load(idxName);  RandomAccessFile raf = new RandomAccessFile(fileName, "rw")) {
            IndexBase pidx = indexByArg(arg, idx);
            String[] keys
                    = pidx.getKeys(reverse ? new KeyCompReverse() : new KeyComp());
            for (String key : keys) {
                Long[] poss = pidx.get(key);
                for (long pos : poss) {
                    ParkingRecord rec = (ParkingRecord) Buffer.readObject(raf, pos, wasZipped);
                    ra.action(rec, pos, wasZipped[0], key);
                    num++;
                }
            }
        }
        return num;
    }

    public static synchronized List<String> findByKey(String type, String value)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        final ArrayList<String> list = new ArrayList<>();
        findByKey(type, value, new ReadAction() {
            @Override
            public void action(ParkingRecord rec, long pos, boolean zipped, String key) {
                assert (rec != null);
                list.add(rec.toString());
            }
        });
        return list;
    }

    public static synchronized long findByKey(String type, String value, ReadAction ra)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        assert (ra != null);
        boolean[] wasZipped = new boolean[]{false};
        long num = 0;
        try ( Index idx = Index.load(idxName);  RandomAccessFile raf = new RandomAccessFile(fileName, "rw")) {
            IndexBase pidx = indexByArg(type, idx);
            value = normKey(type, value);
            if (pidx.contains(value) == false) {
                throw new IOException("Key not found: " + value);
            }
            Long[] poss = pidx.get(value);
            for (long pos : poss) {
                ParkingRecord rec = (ParkingRecord) Buffer.readObject(raf, pos, wasZipped);
                ra.action(rec, pos, wasZipped[0], value);
                num++;
            }
        }
        return num;
    }

    public static synchronized List<String> findByKey(String type, String value, int cmp)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        // cmp: 1 - records with key > value, 2 - records with key < value
        return findByKey(type, value, (cmp == 2) ? new KeyComp() : new KeyCompReverse());
    }

    public static synchronized List<String> findByKey(String type, String value, Comparator<String> comp)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        final ArrayList<String> list = new ArrayList<>();
        findByKey(type, value, comp, new ReadAction() {
            @Override
            public void action(ParkingRecord rec, long pos, boolean zipped, String key) {
                assert (rec != null);
                list.add(rec.toString());
            }
        });
        return list;
    }

    public static synchronized long findByKey(String type, String value, Comparator<String> comp, ReadAction ra)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        long num = 0;
        boolean[] wasZipped = new boolean[]{false};
        try ( Index idx = Index.load(idxName);  RandomAccessFile raf = new RandomAccessFile(fileName, "rw")) {
            IndexBase pidx = indexByArg(type, idx);
            value = normKey(type, value);
            String[] keys = pidx.getKeys(comp);
            for (String key : keys) {
                if (comp.compare(key, value) >= 0) {
                    break; // keys are ordered: the rest are not "less" than value
                }
                Long[] poss = pidx.get(key);
                for (long pos : poss) {
                    ParkingRecord rec = (ParkingRecord) Buffer.readObject(raf, pos, wasZipped);
                    ra.action(rec, pos, wasZipped[0], key);
                    num++;
                }
            }
        }
        return num;
    }

    public static synchronized void deleteFile(String type, String value)
            throws ClassNotFoundException, IOException, IllegalArgumentException {
        Long[] poss;
        try ( Index idx = Index.load(idxName)) {
            IndexBase pidx = indexByArg(type, idx);
            value = normKey(type, value);
            if (pidx.contains(value) == false) {
                throw new IOException("Key not found: " + value);
            }
            poss = pidx.get(value);
        }
        backup();
        Arrays.sort(poss);
        try ( Index idx = Index.load(idxName);  RandomAccessFile fileBak = new RandomAccessFile(fileNameBak, "rw");  RandomAccessFile file = new RandomAccessFile(fileName, "rw")) {
            boolean[] wasZipped = new boolean[]{false};
            long pos;
            while ((pos = fileBak.getFilePointer()) < fileBak.length()) {
                ParkingRecord rec = (ParkingRecord) Buffer.readObject(fileBak, pos, wasZipped);
                if (Arrays.binarySearch(poss, pos) < 0) { // if not found in deleted
                    long ptr = Buffer.writeObject(file, rec, wasZipped[0]);
                    idx.put(rec, ptr);
                }
            }
        }
    }
}
