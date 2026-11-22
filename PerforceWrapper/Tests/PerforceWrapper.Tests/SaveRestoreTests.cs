using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PerforceWrapper.Tests
{
    /// <summary>
    /// PerforceWrapper.SaveRestore（StcSaveRestore を継承した設定保存クラス）のテスト。
    ///
    /// Cheetos / FFEdit と同じ方式で、実際の Form1 を生成して確認する。ここでは
    /// これまで扱っていなかった RegisterSecureCtrl（パスワードの暗号化保存）も対象になる。
    /// </summary>
    [TestClass]
    public class SaveRestoreTests
    {
        private string tempDirectory;

        [TestInitialize]
        public void SetUp()
        {
            tempDirectory = Path.Combine(Path.GetTempPath(), "PerforceWrapperSaveRestoreTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
        }

        [TestCleanup]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true);
            }
            catch (IOException)
            {
                // 後片付けの失敗はテストの成否に関係ないので黙って流す
            }
        }

        private static Form1 NewForm()
        {
            return new Form1();
        }

        private static SaveRestore NewSaveRestore(Form1 form)
        {
            var sr = new SaveRestore();
            sr.RegisterItem(form);
            return sr;
        }

        private string PathFor(string name)
        {
            return Path.Combine(tempDirectory, name + ".xml");
        }

        [TestMethod]
        public void サーバー接続設定が保存して読み直すと戻る()
        {
            using (Form1 writer = NewForm())
            {
                writer.comboBox_perforce_server.Text = "myserver:1666";
                writer.comboBox_perforce_user.Text = "test_user";
                writer.comboBox_perforce_workspace.Text = "my_workspace";
                writer.comboBox_perforce_charset.Text = "utf8";
                writer.textBox_tree_list.Text = "//depot/main";

                string path = PathFor("server");
                Assert.IsTrue(NewSaveRestore(writer).SaveXmlFile(path));

                using (Form1 reader = NewForm())
                {
                    Assert.IsTrue(NewSaveRestore(reader).LoadXmlFile(path));

                    Assert.AreEqual("myserver:1666", reader.comboBox_perforce_server.Text);
                    Assert.AreEqual("test_user", reader.comboBox_perforce_user.Text);
                    Assert.AreEqual("my_workspace", reader.comboBox_perforce_workspace.Text);
                    Assert.AreEqual("utf8", reader.comboBox_perforce_charset.Text);
                    Assert.AreEqual("//depot/main", reader.textBox_tree_list.Text);
                }
            }
        }

        [TestMethod]
        public void パスワードは暗号化されて保存され読み直すと復号される()
        {
            // ダミーの値。実在のパスワードは使わない。
            const string dummyPassword = "dummy_test_password_98765";

            using (Form1 writer = NewForm())
            {
                writer.textBox_perforce_password.Text = dummyPassword;

                string path = PathFor("password");
                NewSaveRestore(writer).SaveXmlFile(path);

                // 保存されたXMLの中に平文のパスワードがそのまま出ていないことを確認する
                string xml = File.ReadAllText(path);
                Assert.IsFalse(xml.Contains(dummyPassword), "平文のまま保存されてはいけない");

                using (Form1 reader = NewForm())
                {
                    NewSaveRestore(reader).LoadXmlFile(path);

                    Assert.AreEqual(dummyPassword, reader.textBox_perforce_password.Text, "復号すると元のパスワードに戻る");
                }
            }
        }

        [TestMethod]
        public void 操作種別のラジオボタンが保存して読み直すと戻る()
        {
            using (Form1 writer = NewForm())
            {
                writer.radioButton_so_menu_checkout.Checked = true;

                string path = PathFor("radio");
                NewSaveRestore(writer).SaveXmlFile(path);

                using (Form1 reader = NewForm())
                {
                    NewSaveRestore(reader).LoadXmlFile(path);

                    Assert.IsTrue(reader.radioButton_so_menu_checkout.Checked);
                    Assert.IsFalse(reader.radioButton_so_menu_get_latest.Checked, "既定値の True から書き換わるはず");
                }
            }
        }

        [TestMethod]
        public void ラベルとブランチマップの設定が保存して読み直すと戻る()
        {
            using (Form1 writer = NewForm())
            {
                writer.textBox_common_label_name.Text = "REL_1_0";
                writer.textBox_common_changelist.Text = "100";
                writer.textBox_dl_src_label_name.Text = "REL_1_0";
                writer.textBox_dl_src_tree.Text = "//depot/main";
                writer.textBox_dl_dest_label_name.Text = "REL_2_0";
                writer.textBox_dl_dest_tree.Text = "//depot/branch";
                writer.comboBox_al_branch_map.Text = "my_branch";
                writer.radioButton_al_merge.Checked = true;

                string path = PathFor("label");
                NewSaveRestore(writer).SaveXmlFile(path);

                using (Form1 reader = NewForm())
                {
                    NewSaveRestore(reader).LoadXmlFile(path);

                    Assert.AreEqual("REL_1_0", reader.textBox_common_label_name.Text);
                    Assert.AreEqual("100", reader.textBox_common_changelist.Text);
                    Assert.AreEqual("REL_1_0", reader.textBox_dl_src_label_name.Text);
                    Assert.AreEqual("//depot/main", reader.textBox_dl_src_tree.Text);
                    Assert.AreEqual("REL_2_0", reader.textBox_dl_dest_label_name.Text);
                    Assert.AreEqual("//depot/branch", reader.textBox_dl_dest_tree.Text);
                    Assert.AreEqual("my_branch", reader.comboBox_al_branch_map.Text);
                    Assert.IsTrue(reader.radioButton_al_merge.Checked);
                    Assert.IsFalse(reader.radioButton_al_copy.Checked, "既定値の True から書き換わるはず");
                }
            }
        }

        [TestMethod]
        public void 共通の基準CLとラベル名とブランチマップ候補がJSONでも保存して読み直すと戻る()
        {
            using (Form1 writer = NewForm())
            {
                writer.textBox_common_changelist.Text = "200";
                writer.textBox_common_label_name.Text = "REL_2_0";
                writer.comboBox_al_branch_map.Items.Add("newer_map");
                writer.comboBox_al_branch_map.Items.Add("older_map");
                writer.comboBox_al_branch_map.Text = "newer_map";

                string path = Path.Combine(tempDirectory, "common.json");
                Assert.IsTrue(StandardTemplate.JsonSaveRestore.Save(NewSaveRestore(writer), path));

                using (Form1 reader = NewForm())
                {
                    Assert.IsTrue(StandardTemplate.JsonSaveRestore.Load(NewSaveRestore(reader), path));

                    Assert.AreEqual("200", reader.textBox_common_changelist.Text);
                    Assert.AreEqual("REL_2_0", reader.textBox_common_label_name.Text);
                    Assert.AreEqual("newer_map", reader.comboBox_al_branch_map.Text);
                    CollectionAssert.AreEqual(new[] { "newer_map", "older_map" }, ItemsOf(reader.comboBox_al_branch_map), "候補の並び順(新しいものが上)も保たれる");
                }
            }
        }

        // 基準CL・ラベル名・ブランチマップを各タブから共通設定へ移す前の設定ファイルを、
        // 当時のキーでコントロールを登録したStcSaveRestoreで作る
        private static void SaveInOldFormat(string path, Action<StandardTemplate.StcSaveRestore> register)
        {
            var old = new StandardTemplate.StcSaveRestore();
            old.SetElement("Setting");
            register(old);
            Assert.IsTrue(old.SaveXmlFile(path));
        }

        private static System.Windows.Forms.TextBox OldTextBox(string text)
        {
            return new System.Windows.Forms.TextBox { Text = text };
        }

        [TestMethod]
        public void 古い設定ファイルのラベル設定タブの基準CLとラベル名とブランチマップを読み込める()
        {
            string path = PathFor("old");
            SaveInOldFormat(path, old =>
            {
                old.RegisterCtrl("Perforce", "textBox_so_changelist", OldTextBox("111"));
                old.RegisterCtrl("Perforce", "textBox_sl_label_name", OldTextBox("REL_OLD"));
                old.RegisterCtrl("Perforce", "textBox_sl_base_changelist", OldTextBox("222"));
                old.RegisterCtrl("Perforce", "textBox_al_label_name", OldTextBox("REL_APPLY"));
                old.RegisterCtrl("Perforce", "textBox_al_branch_map", OldTextBox("old_map"));
            });

            using (Form1 reader = NewForm())
            {
                Assert.IsTrue(NewSaveRestore(reader).LoadXmlFile(path));

                Assert.AreEqual("222", reader.textBox_common_changelist.Text, "「ラベル設定」タブの基準CLを引き継ぐ");
                Assert.AreEqual("REL_OLD", reader.textBox_common_label_name.Text, "「ラベル設定」タブのラベル名を引き継ぐ");
                Assert.AreEqual("old_map", reader.comboBox_al_branch_map.Text, "テキストボックス時代のブランチマップも読める");
                Assert.AreEqual(0, reader.comboBox_al_branch_map.Items.Count, "古い設定には候補が無い");
            }
        }

        private static string[] ItemsOf(System.Windows.Forms.ComboBox comboBox)
        {
            var items = new string[comboBox.Items.Count];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = comboBox.Items[i].ToString();
            }
            return items;
        }

        [TestMethod]
        public void AddComboBoxHistoryはブランチマップの入力値を候補の先頭に足す()
        {
            using (Form1 form = NewForm())
            {
                var sr = NewSaveRestore(form);
                form.comboBox_al_branch_map.Items.Add("map_a");
                form.comboBox_al_branch_map.Items.Add("map_b");
                form.comboBox_al_branch_map.Text = "map_c";

                sr.AddComboBoxHistory(form);

                CollectionAssert.AreEqual(new[] { "map_c", "map_a", "map_b" }, ItemsOf(form.comboBox_al_branch_map));
                Assert.AreEqual("map_c", form.comboBox_al_branch_map.Text, "入力中の値は消えない");
            }
        }

        [TestMethod]
        public void AddComboBoxHistoryは既にあるブランチマップを先頭へ移し重複させない()
        {
            using (Form1 form = NewForm())
            {
                var sr = NewSaveRestore(form);
                form.comboBox_al_branch_map.Items.Add("map_a");
                form.comboBox_al_branch_map.Items.Add("map_b");
                form.comboBox_al_branch_map.Text = "map_b";

                sr.AddComboBoxHistory(form);

                CollectionAssert.AreEqual(new[] { "map_b", "map_a" }, ItemsOf(form.comboBox_al_branch_map));
                Assert.AreEqual("map_b", form.comboBox_al_branch_map.Text);
            }
        }

        [TestMethod]
        public void AddComboBoxHistoryはブランチマップの候補を上限件数までにする()
        {
            using (Form1 form = NewForm())
            {
                var sr = NewSaveRestore(form);
                for (int i = 0; i < Logic.BranchMapHistoryLimit; i++)
                {
                    form.comboBox_al_branch_map.Items.Add("map_" + i);
                }
                form.comboBox_al_branch_map.Text = "map_new";

                sr.AddComboBoxHistory(form);

                Assert.AreEqual(Logic.BranchMapHistoryLimit, form.comboBox_al_branch_map.Items.Count);
                Assert.AreEqual("map_new", form.comboBox_al_branch_map.Items[0]);
                Assert.IsFalse(form.comboBox_al_branch_map.Items.Contains("map_" + (Logic.BranchMapHistoryLimit - 1)), "一番古いものが捨てられる");
            }
        }

        [TestMethod]
        public void AddComboBoxHistoryはブランチマップが空なら候補を変えない()
        {
            using (Form1 form = NewForm())
            {
                var sr = NewSaveRestore(form);
                form.comboBox_al_branch_map.Items.Add("map_a");
                form.comboBox_al_branch_map.Text = "";

                sr.AddComboBoxHistory(form);

                CollectionAssert.AreEqual(new[] { "map_a" }, ItemsOf(form.comboBox_al_branch_map));
            }
        }

        [TestMethod]
        public void コンボボックスの入力履歴が保存して読み直すと戻る()
        {
            using (Form1 writer = NewForm())
            {
                writer.comboBox_perforce_server.Items.Add("server1");
                writer.comboBox_perforce_server.Items.Add("server2");

                string path = PathFor("history");
                NewSaveRestore(writer).SaveXmlFile(path);

                using (Form1 reader = NewForm())
                {
                    NewSaveRestore(reader).LoadXmlFile(path);

                    Assert.AreEqual(2, reader.comboBox_perforce_server.Items.Count);
                    Assert.AreEqual("server1", reader.comboBox_perforce_server.Items[0]);
                    Assert.AreEqual("server2", reader.comboBox_perforce_server.Items[1]);
                }
            }
        }

        [TestMethod]
        public void LoadProcはファイル名が空なら何もせず失敗を返す()
        {
            var sr = new SaveRestore();
            Assert.IsFalse(sr.LoadProc(""));
        }

        [TestMethod]
        public void AddComboBoxHistoryは入力中のサーバー名を履歴に追加する()
        {
            using (Form1 form = NewForm())
            {
                var sr = NewSaveRestore(form);
                form.comboBox_perforce_server.Text = "newserver:1666";

                sr.AddComboBoxHistory(form);

                Assert.IsTrue(form.comboBox_perforce_server.Items.Contains("newserver:1666"));
            }
        }
    }
}
