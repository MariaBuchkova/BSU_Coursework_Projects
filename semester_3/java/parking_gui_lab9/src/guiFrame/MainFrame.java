package guiFrame;

import java.awt.Cursor;
import java.util.List;
import javax.swing.GroupLayout;
import javax.swing.JDialog;
import javax.swing.JFileChooser;
import javax.swing.JMenuItem;
import javax.swing.JOptionPane;
import javax.swing.JTable;
import javax.swing.filechooser.FileNameExtensionFilter;
import javax.swing.table.DefaultTableModel;
import javax.swing.table.TableColumnModel;
import parking.*;

/**
 * Main window of the Parking GUI application (task 10).
 * GUI for the parking records database (task 7).
 */
public class MainFrame extends javax.swing.JFrame {

    /*--- Code by hands:*/

    protected java.io.File fileData = new java.io.File("Parking.dat");

    final boolean chooseFile() {
        JFileChooser file = new JFileChooser();
        file.setMultiSelectionEnabled(false);
        FileNameExtensionFilter filter = new FileNameExtensionFilter("Data files", "dat");
        file.setFileFilter(filter);
        file.setSelectedFile(fileData.getAbsoluteFile());
        if (file.showOpenDialog(this) == javax.swing.JFileChooser.APPROVE_OPTION) {
            fileData = file.getSelectedFile();
            Commands.setFile(fileData);
            return true;
        }
        return false;
    }

    final ParkingRecord getRecord() {
        ParkingRecord rec = new ParkingRecord();
        rec.setNumber(recNumberText.getText().trim());
        rec.setOwner(recOwnerText.getText().trim());
        rec.setStart(recStartText.getText().trim());
        rec.setEnd(recEndText.getText().trim());
        rec.setTariff(recTariffText.getText().trim());
        rec.validate();
        return rec;
    }

    final void clearRecordForm() {
        recNumberText.setText("");
        recOwnerText.setText("");
        recStartText.setText("");
        recEndText.setText("");
        recTariffText.setText("");
    }

    final void showError(String msg) {
        showError(null, msg);
    }

    // The message must be a child of the open modal dialog (if any),
    // otherwise it is blocked by that dialog and stays hidden behind it:
    final void showError(JDialog dlg, String msg) {
        JOptionPane.showMessageDialog(dlg != null ? dlg : this, msg,
                this.getTitle() + ": error", JOptionPane.ERROR_MESSAGE);
    }

    final void showMessage(String msg) {
        JOptionPane.showMessageDialog(this, msg, this.getTitle() + ": error",
                JOptionPane.INFORMATION_MESSAGE);
    }

    static final String ABOUT_TEXT = "Parking records: GUI application (task 10)";
    static final String STATUS_TEXT_DEFAULT = "Enter Alt+x to exit...";
    static final String STATUS_TEXT_FILE_OPEN = "Choose a file to work with...";
    static final String STATUS_TEXT_FILE_EXIT = "Exit application...";
    static final String STATUS_TEXT_HELP_ABOUT = "Show information about the application...";
    static final String STATUS_TEXT_COMMAND_ADD = "Add a new parking record...";
    static final String STATUS_TEXT_COMMAND_REMOVE = "Remove existing records by key...";
    static final String STATUS_TEXT_COMMAND_SHOW = "Show all parking records...";
    static final String STATUS_TEXT_COMMAND_SHOW_SORTED = "Show all parking records sorted by key...";
    static final String STATUS_TEXT_COMMAND_FIND = "Find and show parking records by key...";
    static final String STATUS_TEXT_COMMAND_CLEAR = "Delete all parking records...";

    final void setStatusTextDefault() {
        statusBarText.setText(STATUS_TEXT_DEFAULT);
        statusBarText.repaint();
    }

    static final Object[] TABLE_HEADER = {
        ParkingRecord.P_NUMBER, ParkingRecord.P_OWNER, ParkingRecord.P_START,
        ParkingRecord.P_END, ParkingRecord.P_TARIFF, ParkingRecord.P_DURATION
    };
    static final int[] TABLE_SIZE = {
        100, 260, 135, 135, 110, 90
    };

    final void fillTable(JTable tbl, List<String> src) {
        int i, n;
        DefaultTableModel tm = new DefaultTableModel() {
            @Override
            public boolean isCellEditable(int row, int col) {
                return false;
            }
        };
        if (src != null) {
            tm.setColumnIdentifiers(TABLE_HEADER);
            for (i = 0, n = src.size(); i < n; i++) {
                Object[] rows = src.get(i).split(ParkingRecord.AREA_DEL);
                if (rows.length != TABLE_HEADER.length) {
                    showError("Invalid data at position " + i);
                    continue;
                }
                tm.addRow(rows);
            }
        }
        tbl.setModel(tm);
        if (src != null) {
            TableColumnModel cm = tbl.getColumnModel();
            for (i = 0; i < TABLE_SIZE.length; i++) {
                cm.getColumn(i).setPreferredWidth(TABLE_SIZE[i]);
            }
            tbl.setEnabled(true);
            tbl.setVisible(true);
        } else {
            tbl.setEnabled(false);
            tbl.setVisible(false);
        }
    }

    final void clearTable(JTable tbl) {
        fillTable(tbl, null);
    }

    // target of chooseKeyDialog - 
    private boolean chooseKeyDialogTargetRemove = false;
    // if false - use for find by key command
    // if true - use for remove by key command

    //--Save last veiw command here:
    static class ViewOptions {

        static enum Command {
            None,
            Show,
            ShowSorted,
            Find
        };
        static Command what;

        // Params for all commands:
        static String keyType;
        static String keyValue;
        static int comp; //0 -==, 1 -<, 2 ->
        static boolean reverse;
        static String delKeyType;
        static String delKeyValue;
    };

    static final String RESULT_TEXT_NONE = " ";
    static final String RESULT_TEXT_SHOW = "All parking records, unordered:";
    static final String RESULT_TEXT_SHOW_SORTED = "All parking records, ordered by ";
    static final String RESULT_TEXT_SHOW_REVERSE_SORTED = "All parking records, reverse ordered by ";
    static final String RESULT_TEXT_FIND = "Find parking record(s) by ";

    final void setOptions(ViewOptions.Command cmd) {

        String str, val;
        switch (cmd) {
            case None:
                ViewOptions.keyType = null;
                ViewOptions.keyValue = null;
                ViewOptions.comp = 0;
                ViewOptions.reverse = false;
                resultLabel.setText(RESULT_TEXT_NONE);
                break;
            case Show:
                ViewOptions.keyType = null;
                ViewOptions.keyValue = null;
                ViewOptions.comp = 0;
                ViewOptions.reverse = false;
                resultLabel.setText(RESULT_TEXT_SHOW);
                break;
            case ShowSorted:
                ViewOptions.keyType = sortedKeyComboBox.getItemAt(sortedKeyComboBox.getSelectedIndex());
                ViewOptions.reverse = sortedReverseCheckBox.isSelected();
                str = ViewOptions.reverse ? RESULT_TEXT_SHOW_REVERSE_SORTED : RESULT_TEXT_SHOW_SORTED;
                resultLabel.setText(str + ViewOptions.keyType + ":");
                break;
            case Find:
                str = chooseKeyTypeComboBox.getItemAt(
                        chooseKeyTypeComboBox.getSelectedIndex());
                val = chooseKeyValueField.getText();
                if (chooseKeyDialogTargetRemove) {
                    ViewOptions.delKeyType = str;
                    ViewOptions.delKeyValue = val;
                    // do not change ViewOptions.what
                    return;
                }
                ViewOptions.keyType = str;
                ViewOptions.keyValue = val;
                ViewOptions.comp = chooseKeyCompComboBox.getSelectedIndex();
                str = chooseKeyCompComboBox.getItemAt(ViewOptions.comp);
                resultLabel.setText(RESULT_TEXT_FIND + ViewOptions.keyType + " " + str + " " + val + ":");
                break;
        }
        resultLabel.repaint();
        ViewOptions.what = cmd;
    }
    //--
    //-- View Commands:
    boolean viewLast(JDialog dlg) {
        switch (ViewOptions.what) {
            case None:
            default:
                return false;
            case Show:
                return viewShow(dlg);
            case ShowSorted:
                return viewShowSorted(dlg);
            case Find:
                return viewFind(dlg);
        }
    }

    void viewSetCursor(JDialog dlg, Cursor cur) {
        if (dlg == null) {
            setCursor(cur);
        } else {
            dlg.setCursor(cur);
        }
    }

    boolean viewShow(JDialog dlg) {
        boolean isError = false;
        String errorMessage = null;
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR));
        {
            try {
                List<String> result = Commands.readFile();
                fillTable(viewTable, result);
            } catch (Error | Exception e) {
                isError = true;
                errorMessage = e.getMessage();
            }
        }
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.DEFAULT_CURSOR));
        if (isError) {
            showError(dlg, errorMessage);
            setOptions(ViewOptions.Command.None);
        }
        return isError;
    }

    boolean viewShowSorted(JDialog dlg) {
        boolean isError = false;
        String errorMessage = null;
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR));
        {
            try {
                clearTable(viewTable);
                List<String> result = Commands.readFile(ViewOptions.keyType, ViewOptions.reverse);
                fillTable(viewTable, result);
            } catch (Error | Exception e) {
                isError = true;
                errorMessage = e.getMessage();
            }
        }
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.DEFAULT_CURSOR));
        if (isError) {
            showError(dlg, errorMessage);
            setOptions(ViewOptions.Command.None);
        }
        return isError;
    }

    boolean viewFind(JDialog dlg) {
        boolean isError = false;
        String errorMessage = null;
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR));
        {
            try {
                clearTable(viewTable);
                if (chooseKeyDialogTargetRemove) {
                    Commands.deleteFile(ViewOptions.delKeyType, ViewOptions.delKeyValue);
                } else {
                    List<String> result = (ViewOptions.comp == 0)
                            ? Commands.findByKey(ViewOptions.keyType, ViewOptions.keyValue)
                            : Commands.findByKey(ViewOptions.keyType, ViewOptions.keyValue, ViewOptions.comp);
                    fillTable(viewTable, result);
                }
            } catch (Error | Exception e) {
                isError = true;
                errorMessage = e.getMessage();
            }
        }
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.DEFAULT_CURSOR));
        if (isError) {
            showError(dlg, errorMessage);
            setOptions(ViewOptions.Command.None);
        }
        return isError;
    }

    boolean viewAdd(JDialog dlg) {
        // Add new parking record:
        boolean isError = false;
        String errorMessage = null;
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR));
        {
            try {
                clearTable(viewTable);
                ParkingRecord rec = getRecord();
                Commands.appendFile(recZipCheckBox.isSelected(), rec);
            } catch (Error | Exception e) {
                isError = true;
                errorMessage = e.getMessage();
            }
        }
        viewSetCursor(dlg, Cursor.getPredefinedCursor(Cursor.DEFAULT_CURSOR));
        if (isError) {
            showError(dlg, errorMessage);
        }
        return isError;
    }

    boolean viewClear() {
        // Delete all data:
        boolean isError = false;
        String errorMessage = null;
        viewSetCursor(null, Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR));
        {
            try {
                clearTable(viewTable);
                Commands.deleteFile();
            } catch (Error | Exception e) {
                isError = true;
                errorMessage = e.getMessage();
            }
        }
        viewSetCursor(null, Cursor.getPredefinedCursor(Cursor.DEFAULT_CURSOR));
        if (isError) {
            showError(null, errorMessage);
        }
        return isError;
    }

    //--
    /*---*/

    /**
     * Creates new form MainFrame
     */
    public MainFrame() {
        initComponents();
        // Code by hands:
        Commands.setFile(fileData);
        setLocationRelativeTo(null);
        statusBar.setFloatable(false);
        statusBarText.setText(STATUS_TEXT_DEFAULT);
        clearTable(viewTable);
        setOptions(ViewOptions.Command.None);
    }

    // show a hint in the status bar while the mouse is over a menu item:
    private void addStatusHint(JMenuItem item, final String text) {
        item.addMouseListener(new java.awt.event.MouseAdapter() {
            @Override
            public void mouseEntered(java.awt.event.MouseEvent evt) {
                statusBarText.setText(text);
                statusBarText.repaint();
            }

            @Override
            public void mouseExited(java.awt.event.MouseEvent evt) {
                setStatusTextDefault();
            }
        });
    }

    private static javax.swing.KeyStroke alt(int key) {
        return javax.swing.KeyStroke.getKeyStroke(key, java.awt.event.InputEvent.ALT_DOWN_MASK);
    }

    private void initComponents() {

        recDialog = new javax.swing.JDialog(this);
        recNumberLabel = new javax.swing.JLabel();
        recNumberText = new javax.swing.JTextField();
        recOwnerLabel = new javax.swing.JLabel();
        recOwnerText = new javax.swing.JTextField();
        recStartLabel = new javax.swing.JLabel();
        recStartText = new javax.swing.JTextField();
        recEndLabel = new javax.swing.JLabel();
        recEndText = new javax.swing.JTextField();
        recTariffLabel = new javax.swing.JLabel();
        recTariffText = new javax.swing.JTextField();
        recSeparator = new javax.swing.JSeparator();
        recZipCheckBox = new javax.swing.JCheckBox();
        recOK = new javax.swing.JButton();
        recClose = new javax.swing.JButton();
        sortedDialog = new javax.swing.JDialog(this);
        sortedLabelTitle = new javax.swing.JLabel();
        sortedKeyComboBox = new javax.swing.JComboBox<>();
        sortedReverseCheckBox = new javax.swing.JCheckBox();
        jSeparator4 = new javax.swing.JSeparator();
        sortedButtonOK = new javax.swing.JButton();
        sortedButtonCancel = new javax.swing.JButton();
        chooseKeyDialog = new javax.swing.JDialog(this);
        chooseKeyLabelTitle = new javax.swing.JLabel();
        chooseKeyTypeLabel = new javax.swing.JLabel();
        chooseKeyTypeComboBox = new javax.swing.JComboBox<>();
        chooseKeyValueLabel = new javax.swing.JLabel();
        chooseKeyValueField = new javax.swing.JTextField();
        chooseKeyCompLabel = new javax.swing.JLabel();
        chooseKeyCompComboBox = new javax.swing.JComboBox<>();
        jSeparator5 = new javax.swing.JSeparator();
        chooseKeyOK = new javax.swing.JButton();
        chooseKeyCancel = new javax.swing.JButton();
        statusBar = new javax.swing.JToolBar();
        statusBarText = new javax.swing.JLabel();
        viewPane = new javax.swing.JScrollPane();
        viewTable = new javax.swing.JTable();
        resultLabel = new javax.swing.JLabel();
        mainMenuBar = new javax.swing.JMenuBar();
        menuFile = new javax.swing.JMenu();
        menuFileOpen = new javax.swing.JMenuItem();
        jSeparator1 = new javax.swing.JPopupMenu.Separator();
        menuFileExit = new javax.swing.JMenuItem();
        menuCommand = new javax.swing.JMenu();
        menuCommandAddRecord = new javax.swing.JMenuItem();
        menuCommandRemove = new javax.swing.JMenuItem();
        jSeparator2 = new javax.swing.JPopupMenu.Separator();
        menuCommandShowRecords = new javax.swing.JMenuItem();
        menuCommandShowSorted = new javax.swing.JMenuItem();
        jSeparator3 = new javax.swing.JPopupMenu.Separator();
        menuCommandFind = new javax.swing.JMenuItem();
        jSeparator6 = new javax.swing.JPopupMenu.Separator();
        menuCommandClear = new javax.swing.JMenuItem();
        menuHelp = new javax.swing.JMenu();
        menuHelpAbout = new javax.swing.JMenuItem();

        // ---- Dialog: add new parking record
        recDialog.setTitle("Add new parking record");
        recDialog.setMinimumSize(new java.awt.Dimension(420, 330));
        recDialog.setModalityType(java.awt.Dialog.ModalityType.DOCUMENT_MODAL);

        recNumberLabel.setText("Number:");
        recOwnerLabel.setText("Owner:");
        recStartLabel.setText("Start (" + ParkingRecord.DATE_FORMAT + "):");
        recEndLabel.setText("End (" + ParkingRecord.DATE_FORMAT + "):");
        recTariffLabel.setText("Tariff per hour:");

        recZipCheckBox.setMnemonic('z');
        recZipCheckBox.setSelected(true);
        recZipCheckBox.setText("Compress record");

        recOK.setMnemonic('d');
        recOK.setText("Add");
        recOK.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                recOKActionPerformed(evt);
            }
        });

        recClose.setMnemonic('c');
        recClose.setText("Close");
        recClose.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                recCloseActionPerformed(evt);
            }
        });

        GroupLayout recLayout = new GroupLayout(recDialog.getContentPane());
        recDialog.getContentPane().setLayout(recLayout);
        recLayout.setAutoCreateGaps(true);
        recLayout.setAutoCreateContainerGaps(true);
        recLayout.setHorizontalGroup(
            recLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
            .addGroup(recLayout.createSequentialGroup()
                .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
                    .addComponent(recNumberLabel)
                    .addComponent(recOwnerLabel)
                    .addComponent(recStartLabel)
                    .addComponent(recEndLabel)
                    .addComponent(recTariffLabel))
                .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
                    .addComponent(recNumberText)
                    .addComponent(recOwnerText)
                    .addComponent(recStartText)
                    .addComponent(recEndText)
                    .addComponent(recTariffText)))
            .addComponent(recSeparator)
            .addComponent(recZipCheckBox)
            .addGroup(GroupLayout.Alignment.TRAILING, recLayout.createSequentialGroup()
                .addComponent(recOK)
                .addComponent(recClose))
        );
        recLayout.setVerticalGroup(
            recLayout.createSequentialGroup()
            .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(recNumberLabel)
                .addComponent(recNumberText, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(recOwnerLabel)
                .addComponent(recOwnerText, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(recStartLabel)
                .addComponent(recStartText, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(recEndLabel)
                .addComponent(recEndText, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(recTariffLabel)
                .addComponent(recTariffText, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addComponent(recSeparator, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE)
            .addComponent(recZipCheckBox)
            .addGroup(recLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(recClose)
                .addComponent(recOK))
        );

        // ---- Dialog: show sorted
        sortedDialog.setTitle("Show sorted");
        sortedDialog.setMinimumSize(new java.awt.Dimension(340, 160));
        sortedDialog.setModalityType(java.awt.Dialog.ModalityType.DOCUMENT_MODAL);

        sortedLabelTitle.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        sortedLabelTitle.setText("Choose a key:");

        sortedKeyComboBox.setModel(new javax.swing.DefaultComboBoxModel<>(new String[] { "Number", "Owner", "Time" }));

        sortedReverseCheckBox.setMnemonic('r');
        sortedReverseCheckBox.setText("Reverse");

        sortedButtonOK.setText("OK");
        sortedButtonOK.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                sortedButtonOKActionPerformed(evt);
            }
        });

        sortedButtonCancel.setText("Cancel");
        sortedButtonCancel.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                sortedButtonCancelActionPerformed(evt);
            }
        });

        GroupLayout sortedLayout = new GroupLayout(sortedDialog.getContentPane());
        sortedDialog.getContentPane().setLayout(sortedLayout);
        sortedLayout.setAutoCreateGaps(true);
        sortedLayout.setAutoCreateContainerGaps(true);
        sortedLayout.setHorizontalGroup(
            sortedLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
            .addComponent(sortedLabelTitle, GroupLayout.DEFAULT_SIZE, GroupLayout.DEFAULT_SIZE, Short.MAX_VALUE)
            .addGroup(sortedLayout.createSequentialGroup()
                .addComponent(sortedKeyComboBox, GroupLayout.PREFERRED_SIZE, 120, GroupLayout.PREFERRED_SIZE)
                .addGap(20, 20, Short.MAX_VALUE)
                .addComponent(sortedReverseCheckBox))
            .addComponent(jSeparator4)
            .addGroup(GroupLayout.Alignment.TRAILING, sortedLayout.createSequentialGroup()
                .addComponent(sortedButtonOK)
                .addComponent(sortedButtonCancel))
        );
        sortedLayout.setVerticalGroup(
            sortedLayout.createSequentialGroup()
            .addComponent(sortedLabelTitle)
            .addGroup(sortedLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(sortedKeyComboBox, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE)
                .addComponent(sortedReverseCheckBox))
            .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.RELATED, 20, Short.MAX_VALUE)
            .addComponent(jSeparator4, GroupLayout.PREFERRED_SIZE, 10, GroupLayout.PREFERRED_SIZE)
            .addGroup(sortedLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(sortedButtonCancel)
                .addComponent(sortedButtonOK))
        );

        // ---- Dialog: choose key (find / remove)
        chooseKeyDialog.setMinimumSize(new java.awt.Dimension(340, 230));
        chooseKeyDialog.setModalityType(java.awt.Dialog.ModalityType.DOCUMENT_MODAL);

        chooseKeyLabelTitle.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        chooseKeyLabelTitle.setText("Choose a key:");

        chooseKeyTypeLabel.setHorizontalAlignment(javax.swing.SwingConstants.LEFT);
        chooseKeyTypeLabel.setLabelFor(chooseKeyTypeComboBox);
        chooseKeyTypeLabel.setText("Key type:");

        chooseKeyTypeComboBox.setModel(new javax.swing.DefaultComboBoxModel<>(new String[] { "Number", "Owner", "Time" }));

        chooseKeyValueLabel.setHorizontalAlignment(javax.swing.SwingConstants.LEFT);
        chooseKeyValueLabel.setLabelFor(chooseKeyValueField);
        chooseKeyValueLabel.setText("Key value:");

        chooseKeyValueField.setHorizontalAlignment(javax.swing.JTextField.LEFT);

        chooseKeyCompLabel.setHorizontalAlignment(javax.swing.SwingConstants.LEFT);
        chooseKeyCompLabel.setLabelFor(chooseKeyCompComboBox);
        chooseKeyCompLabel.setText("Comparision type:");

        chooseKeyCompComboBox.setModel(new javax.swing.DefaultComboBoxModel<>(new String[] { "==", ">", "<" }));

        chooseKeyOK.setText("OK");
        chooseKeyOK.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                chooseKeyOKActionPerformed(evt);
            }
        });

        chooseKeyCancel.setText("Cancel");
        chooseKeyCancel.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                chooseKeyCancelActionPerformed(evt);
            }
        });

        GroupLayout keyLayout = new GroupLayout(chooseKeyDialog.getContentPane());
        chooseKeyDialog.getContentPane().setLayout(keyLayout);
        keyLayout.setAutoCreateGaps(true);
        keyLayout.setAutoCreateContainerGaps(true);
        keyLayout.setHorizontalGroup(
            keyLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
            .addComponent(chooseKeyLabelTitle, GroupLayout.DEFAULT_SIZE, GroupLayout.DEFAULT_SIZE, Short.MAX_VALUE)
            .addGroup(keyLayout.createSequentialGroup()
                .addGroup(keyLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
                    .addComponent(chooseKeyTypeLabel)
                    .addComponent(chooseKeyValueLabel)
                    .addComponent(chooseKeyCompLabel))
                .addGroup(keyLayout.createParallelGroup(GroupLayout.Alignment.LEADING)
                    .addComponent(chooseKeyTypeComboBox, 0, 140, Short.MAX_VALUE)
                    .addComponent(chooseKeyValueField)
                    .addComponent(chooseKeyCompComboBox, 0, 140, Short.MAX_VALUE)))
            .addComponent(jSeparator5)
            .addGroup(GroupLayout.Alignment.TRAILING, keyLayout.createSequentialGroup()
                .addComponent(chooseKeyOK)
                .addComponent(chooseKeyCancel))
        );
        keyLayout.setVerticalGroup(
            keyLayout.createSequentialGroup()
            .addComponent(chooseKeyLabelTitle)
            .addGroup(keyLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(chooseKeyTypeLabel)
                .addComponent(chooseKeyTypeComboBox, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addGroup(keyLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(chooseKeyValueLabel)
                .addComponent(chooseKeyValueField, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE))
            .addGroup(keyLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(chooseKeyCompComboBox, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE)
                .addComponent(chooseKeyCompLabel))
            .addPreferredGap(javax.swing.LayoutStyle.ComponentPlacement.RELATED, 14, Short.MAX_VALUE)
            .addComponent(jSeparator5, GroupLayout.PREFERRED_SIZE, GroupLayout.DEFAULT_SIZE, GroupLayout.PREFERRED_SIZE)
            .addGroup(keyLayout.createParallelGroup(GroupLayout.Alignment.BASELINE)
                .addComponent(chooseKeyCancel)
                .addComponent(chooseKeyOK))
        );

        // ---- Main window
        setDefaultCloseOperation(javax.swing.WindowConstants.EXIT_ON_CLOSE);
        setTitle("Parking GUI Application");
        setMinimumSize(new java.awt.Dimension(800, 480));
        setName("mainFrame"); // NOI18N
        setPreferredSize(new java.awt.Dimension(900, 480));

        statusBar.setRollover(true);

        statusBarText.setHorizontalAlignment(javax.swing.SwingConstants.LEFT);
        statusBarText.setText("...");
        statusBar.add(statusBarText);

        getContentPane().add(statusBar, java.awt.BorderLayout.SOUTH);
        statusBar.getAccessibleContext().setAccessibleDescription("");

        viewPane.setBorder(javax.swing.BorderFactory.createEmptyBorder(1, 1, 1, 1));
        viewPane.setHorizontalScrollBarPolicy(javax.swing.ScrollPaneConstants.HORIZONTAL_SCROLLBAR_ALWAYS);
        viewPane.setVerticalScrollBarPolicy(javax.swing.ScrollPaneConstants.VERTICAL_SCROLLBAR_ALWAYS);

        viewTable.setAutoResizeMode(javax.swing.JTable.AUTO_RESIZE_OFF);
        viewTable.setEnabled(false);
        viewTable.getTableHeader().setResizingAllowed(false);
        viewTable.getTableHeader().setReorderingAllowed(false);
        viewPane.setViewportView(viewTable);

        getContentPane().add(viewPane, java.awt.BorderLayout.CENTER);

        resultLabel.setHorizontalAlignment(javax.swing.SwingConstants.CENTER);
        resultLabel.setLabelFor(viewPane);
        resultLabel.setText("No results");
        resultLabel.setToolTipText("");
        resultLabel.setBorder(javax.swing.BorderFactory.createEtchedBorder(javax.swing.border.EtchedBorder.RAISED));
        getContentPane().add(resultLabel, java.awt.BorderLayout.NORTH);

        // ---- Menu: File
        menuFile.setMnemonic('f');
        menuFile.setText("File");

        menuFileOpen.setAccelerator(alt(java.awt.event.KeyEvent.VK_O));
        menuFileOpen.setMnemonic('o');
        menuFileOpen.setText("Open");
        addStatusHint(menuFileOpen, STATUS_TEXT_FILE_OPEN);
        menuFileOpen.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuFileOpenActionPerformed(evt);
            }
        });
        menuFile.add(menuFileOpen);
        menuFile.add(jSeparator1);

        menuFileExit.setAccelerator(alt(java.awt.event.KeyEvent.VK_X));
        menuFileExit.setMnemonic('x');
        menuFileExit.setText("Exit");
        addStatusHint(menuFileExit, STATUS_TEXT_FILE_EXIT);
        menuFileExit.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuFileExitActionPerformed(evt);
            }
        });
        menuFile.add(menuFileExit);

        mainMenuBar.add(menuFile);

        // ---- Menu: Command
        menuCommand.setMnemonic('c');
        menuCommand.setText("Command");

        menuCommandAddRecord.setAccelerator(alt(java.awt.event.KeyEvent.VK_A));
        menuCommandAddRecord.setMnemonic('a');
        menuCommandAddRecord.setText("Add record");
        addStatusHint(menuCommandAddRecord, STATUS_TEXT_COMMAND_ADD);
        menuCommandAddRecord.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuCommandAddRecordActionPerformed(evt);
            }
        });
        menuCommand.add(menuCommandAddRecord);

        menuCommandRemove.setAccelerator(alt(java.awt.event.KeyEvent.VK_R));
        menuCommandRemove.setMnemonic('r');
        menuCommandRemove.setText("Remove record");
        addStatusHint(menuCommandRemove, STATUS_TEXT_COMMAND_REMOVE);
        menuCommandRemove.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuCommandRemoveActionPerformed(evt);
            }
        });
        menuCommand.add(menuCommandRemove);
        menuCommand.add(jSeparator2);

        menuCommandShowRecords.setAccelerator(alt(java.awt.event.KeyEvent.VK_S));
        menuCommandShowRecords.setMnemonic('s');
        menuCommandShowRecords.setText("Show");
        addStatusHint(menuCommandShowRecords, STATUS_TEXT_COMMAND_SHOW);
        menuCommandShowRecords.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuCommandShowRecordsActionPerformed(evt);
            }
        });
        menuCommand.add(menuCommandShowRecords);

        menuCommandShowSorted.setAccelerator(alt(java.awt.event.KeyEvent.VK_H));
        menuCommandShowSorted.setMnemonic('h');
        menuCommandShowSorted.setText("Show sorted");
        addStatusHint(menuCommandShowSorted, STATUS_TEXT_COMMAND_SHOW_SORTED);
        menuCommandShowSorted.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuCommandShowSortedActionPerformed(evt);
            }
        });
        menuCommand.add(menuCommandShowSorted);
        menuCommand.add(jSeparator3);

        menuCommandFind.setAccelerator(alt(java.awt.event.KeyEvent.VK_F));
        menuCommandFind.setMnemonic('f');
        menuCommandFind.setText("Find record");
        addStatusHint(menuCommandFind, STATUS_TEXT_COMMAND_FIND);
        menuCommandFind.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuCommandFindActionPerformed(evt);
            }
        });
        menuCommand.add(menuCommandFind);
        menuCommand.add(jSeparator6);

        menuCommandClear.setAccelerator(alt(java.awt.event.KeyEvent.VK_D));
        menuCommandClear.setMnemonic('d');
        menuCommandClear.setText("Clear all");
        addStatusHint(menuCommandClear, STATUS_TEXT_COMMAND_CLEAR);
        menuCommandClear.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuCommandClearActionPerformed(evt);
            }
        });
        menuCommand.add(menuCommandClear);

        mainMenuBar.add(menuCommand);

        // ---- Menu: Help
        menuHelp.setMnemonic('h');
        menuHelp.setText("Help");

        menuHelpAbout.setAccelerator(alt(java.awt.event.KeyEvent.VK_B));
        menuHelpAbout.setMnemonic('b');
        menuHelpAbout.setText("About");
        addStatusHint(menuHelpAbout, STATUS_TEXT_HELP_ABOUT);
        menuHelpAbout.addActionListener(new java.awt.event.ActionListener() {
            public void actionPerformed(java.awt.event.ActionEvent evt) {
                menuHelpAboutActionPerformed(evt);
            }
        });
        menuHelp.add(menuHelpAbout);

        mainMenuBar.add(menuHelp);

        setJMenuBar(mainMenuBar);

        pack();
    }

    private void menuFileExitActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        System.exit(0);
    }

    private void menuFileOpenActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        if (chooseFile()) {
            viewLast(null);
        }
    }

    private void menuHelpAboutActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        JOptionPane.showMessageDialog(this, ABOUT_TEXT, this.getTitle(),
                JOptionPane.INFORMATION_MESSAGE);
    }

    private void menuCommandAddRecordActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        recDialog.setLocationRelativeTo(this);
        recDialog.setVisible(true);
    }

    private void recOKActionPerformed(java.awt.event.ActionEvent evt) {

        boolean isError = viewAdd(recDialog);
        recDialog.setVisible(isError);
        if (!isError) {
            clearRecordForm();
            viewLast(null);
        }
    }

    private void recCloseActionPerformed(java.awt.event.ActionEvent evt) {
        recDialog.setVisible(false);
    }

    private void menuCommandShowRecordsActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        setOptions(ViewOptions.Command.Show);
        viewShow(null);
    }

    private void menuCommandShowSortedActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        sortedDialog.setLocationRelativeTo(this);
        sortedDialog.setVisible(true);
    }

    private void menuCommandRemoveActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        chooseKeyDialogTargetRemove = true;
        chooseKeyDialog.setTitle("Remove Record");
        chooseKeyDialog.setLocationRelativeTo(this);
        chooseKeyCompLabel.setEnabled(false);
        chooseKeyCompComboBox.setEnabled(false);
        chooseKeyDialog.setVisible(true);
    }

    private void menuCommandFindActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        chooseKeyDialogTargetRemove = false;
        chooseKeyDialog.setTitle("Find Record");
        chooseKeyDialog.setLocationRelativeTo(this);
        chooseKeyCompLabel.setEnabled(true);
        chooseKeyCompComboBox.setEnabled(true);
        chooseKeyDialog.setVisible(true);
    }

    private void menuCommandClearActionPerformed(java.awt.event.ActionEvent evt) {
        setStatusTextDefault();
        int answer = JOptionPane.showConfirmDialog(this,
                "Delete all parking records?", this.getTitle(),
                JOptionPane.YES_NO_OPTION, JOptionPane.WARNING_MESSAGE);
        if (answer == JOptionPane.YES_OPTION) {
            if (!viewClear()) {
                setOptions(ViewOptions.Command.None);
            }
        }
    }

    private void sortedButtonOKActionPerformed(java.awt.event.ActionEvent evt) {
        setOptions(ViewOptions.Command.ShowSorted);
        viewShowSorted(sortedDialog);
        sortedDialog.setVisible(false);
    }

    private void sortedButtonCancelActionPerformed(java.awt.event.ActionEvent evt) {
        sortedDialog.setVisible(false);
    }

    private void chooseKeyOKActionPerformed(java.awt.event.ActionEvent evt) {
        setOptions(ViewOptions.Command.Find);
        boolean isError = viewFind(chooseKeyDialog);
        if (chooseKeyDialogTargetRemove) {
            chooseKeyDialog.setVisible(isError);
            if (!isError) {
                viewLast(null);
            }
        } else {
            chooseKeyDialog.setVisible(false);
        }
    }

    private void chooseKeyCancelActionPerformed(java.awt.event.ActionEvent evt) {
        chooseKeyDialog.setVisible(false);
    }

    /**
     * @param args the command line arguments
     */
    public static void main(String args[]) {
        /* Set the Nimbus look and feel */
        try {
            for (javax.swing.UIManager.LookAndFeelInfo info : javax.swing.UIManager.getInstalledLookAndFeels()) {
                if ("Nimbus".equals(info.getName())) {
                    javax.swing.UIManager.setLookAndFeel(info.getClassName());
                    break;
                }
            }
        } catch (ClassNotFoundException | InstantiationException | IllegalAccessException
                | javax.swing.UnsupportedLookAndFeelException ex) {
            java.util.logging.Logger.getLogger(MainFrame.class.getName()).log(java.util.logging.Level.SEVERE, null, ex);
        }

        /* Create and display the form */
        java.awt.EventQueue.invokeLater(new Runnable() {
            @Override
            public void run() {
                new MainFrame().setVisible(true);
            }
        });
    }

    // Variables declaration:
    private javax.swing.JButton chooseKeyCancel;
    private javax.swing.JComboBox<String> chooseKeyCompComboBox;
    private javax.swing.JLabel chooseKeyCompLabel;
    private javax.swing.JDialog chooseKeyDialog;
    private javax.swing.JLabel chooseKeyLabelTitle;
    private javax.swing.JButton chooseKeyOK;
    private javax.swing.JComboBox<String> chooseKeyTypeComboBox;
    private javax.swing.JLabel chooseKeyTypeLabel;
    private javax.swing.JTextField chooseKeyValueField;
    private javax.swing.JLabel chooseKeyValueLabel;
    private javax.swing.JPopupMenu.Separator jSeparator1;
    private javax.swing.JPopupMenu.Separator jSeparator2;
    private javax.swing.JPopupMenu.Separator jSeparator3;
    private javax.swing.JSeparator jSeparator4;
    private javax.swing.JSeparator jSeparator5;
    private javax.swing.JPopupMenu.Separator jSeparator6;
    private javax.swing.JMenuBar mainMenuBar;
    private javax.swing.JMenu menuCommand;
    private javax.swing.JMenuItem menuCommandAddRecord;
    private javax.swing.JMenuItem menuCommandClear;
    private javax.swing.JMenuItem menuCommandFind;
    private javax.swing.JMenuItem menuCommandRemove;
    private javax.swing.JMenuItem menuCommandShowRecords;
    private javax.swing.JMenuItem menuCommandShowSorted;
    private javax.swing.JMenu menuFile;
    private javax.swing.JMenuItem menuFileExit;
    private javax.swing.JMenuItem menuFileOpen;
    private javax.swing.JMenu menuHelp;
    private javax.swing.JMenuItem menuHelpAbout;
    private javax.swing.JButton recClose;
    private javax.swing.JDialog recDialog;
    private javax.swing.JTextField recEndText;
    private javax.swing.JLabel recEndLabel;
    private javax.swing.JLabel recNumberLabel;
    private javax.swing.JTextField recNumberText;
    private javax.swing.JButton recOK;
    private javax.swing.JLabel recOwnerLabel;
    private javax.swing.JTextField recOwnerText;
    private javax.swing.JSeparator recSeparator;
    private javax.swing.JLabel recStartLabel;
    private javax.swing.JTextField recStartText;
    private javax.swing.JLabel recTariffLabel;
    private javax.swing.JTextField recTariffText;
    private javax.swing.JCheckBox recZipCheckBox;
    private javax.swing.JLabel resultLabel;
    private javax.swing.JButton sortedButtonCancel;
    private javax.swing.JButton sortedButtonOK;
    private javax.swing.JDialog sortedDialog;
    private javax.swing.JComboBox<String> sortedKeyComboBox;
    private javax.swing.JLabel sortedLabelTitle;
    private javax.swing.JCheckBox sortedReverseCheckBox;
    private javax.swing.JToolBar statusBar;
    private javax.swing.JLabel statusBarText;
    private javax.swing.JScrollPane viewPane;
    private javax.swing.JTable viewTable;
}
