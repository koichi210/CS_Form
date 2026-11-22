using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using StandardTemplate;

namespace PerforceWrapper
{
    class SaveRestore : StcSaveRestore
    {
        public void RegisterItem(Form1 parent)
        {
            SetElement("Setting");

            RegisterCtrlList("Perforce", "comboBox_perforce_server", parent.comboBox_perforce_server);
            RegisterCtrl("Perforce", "comboBox_perforce_server", parent.comboBox_perforce_server);
            RegisterCtrlList("Perforce", "comboBox_perforce_user", parent.comboBox_perforce_user);
            RegisterCtrl("Perforce", "comboBox_perforce_user", parent.comboBox_perforce_user);
            RegisterSecureCtrl("Perforce", "textbox_perforce_password", parent.textBox_perforce_password);
            RegisterCtrlList("Perforce", "comboBox_perforce_workspace", parent.comboBox_perforce_workspace);
            RegisterCtrl("Perforce", "comboBox_perforce_workspace", parent.comboBox_perforce_workspace);
            RegisterCtrl("Perforce", "comboBox_perforce_charset", parent.comboBox_perforce_charset);
            RegisterCtrl("Perforce", "textBox_tree_list", parent.textBox_tree_list);

            // 基準CLとラベル名は、以前は「基本操作」「ラベル設定」「ラベルで反映」の各タブに別々にあったものを
            // 共通設定の1か所にまとめた。古い設定ファイルも読めるよう、「ラベル設定」タブ時代のキーを
            // 旧キーとして読み替える(「基本操作」の基準CLと「ラベルで反映」のラベル名は引き継がない)
            RegisterCtrl("Perforce", "textBox_common_changelist", parent.textBox_common_changelist, "", "textBox_sl_base_changelist");
            RegisterCtrl("Perforce", "textBox_common_label_name", parent.textBox_common_label_name, "", "textBox_sl_label_name");

            RegisterCtrl("Perforce", "radioButton_so_menu_get_latest", parent.radioButton_so_menu_get_latest, "True");
            RegisterCtrl("Perforce", "radioButton_so_menu_restore", parent.radioButton_so_menu_restore, "False");
            RegisterCtrl("Perforce", "radioButton_so_menu_checkout", parent.radioButton_so_menu_checkout, "False");
            RegisterCtrl("Perforce", "radioButton_so_menu_delete", parent.radioButton_so_menu_delete, "False");

            RegisterCtrl("Perforce", "textBox_dl_src_label_name", parent.textBox_dl_src_label_name);
            RegisterCtrl("Perforce", "textBox_dl_src_tree", parent.textBox_dl_src_tree);
            RegisterCtrl("Perforce", "textBox_dl_dest_label_name", parent.textBox_dl_dest_label_name);
            RegisterCtrl("Perforce", "textBox_dl_dest_tree", parent.textBox_dl_dest_tree);

            // ブランチマップはテキストボックスからコンボボックスに変えた。入力中の値のキーは、
            // 古い設定ファイルの値をそのまま読めるようテキストボックス時代の名前(textBox_al_branch_map)のまま使う
            // (ComboBoxのRegisterCtrlには旧キーの読み替えが無いため)
            RegisterCtrlList("Perforce", "comboBox_al_branch_map", parent.comboBox_al_branch_map);
            RegisterCtrl("Perforce", "textBox_al_branch_map", parent.comboBox_al_branch_map);
            RegisterCtrl("Perforce", "radioButton_al_copy", parent.radioButton_al_copy, "True");
            RegisterCtrl("Perforce", "radioButton_al_merge", parent.radioButton_al_merge, "False");
        }

        // LoadProc(string) は StcSaveRestore 側の共通実装をそのまま使う
        // （「空なら何もしない→委譲」という中身が完全に同じだったため）。

        // 保存前に、入力中のテキストをコンボボックスの履歴へ追加する(XML/JSON共通)
        public void AddComboBoxHistory(Form1 parent)
        {
            StcUtils util = new StcUtils();
            util.AddComboBoxTextToItems(parent.comboBox_perforce_server);
            util.AddComboBoxTextToItems(parent.comboBox_perforce_user);
            util.AddComboBoxTextToItems(parent.comboBox_perforce_workspace);
            util.AddComboBoxTextToItems(parent.comboBox_perforce_charset);

            // ブランチマップは、新しく使ったものが上に来るよう先頭に足す(重複なし・件数上限あり)
            AddToHistoryNewestFirst(parent.comboBox_al_branch_map, Logic.BranchMapHistoryLimit);
        }

        private static void AddToHistoryNewestFirst(ComboBox comboBox, int maxCount)
        {
            String text = comboBox.Text;
            List<String> items = Logic.AddToHistory(
                comboBox.Items.Cast<Object>().Select(item => item.ToString()), text, maxCount);

            // Items.Clear()で入力中の文字が消えることがあるため、作り直した後に戻す
            comboBox.BeginUpdate();
            comboBox.Items.Clear();
            comboBox.Items.AddRange(items.ToArray());
            comboBox.Text = text;
            comboBox.EndUpdate();
        }
    }
}
