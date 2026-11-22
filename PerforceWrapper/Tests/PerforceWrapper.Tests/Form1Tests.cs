using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PerforceWrapper.Tests
{
    /// <summary>
    /// Form1.backgroundWorker_DoWork（p4コマンドのバッチファイルを実行する箇所）のテスト。
    ///
    /// 以前このバッチファイルは、p4 login 用に平文のパスワードファイルを読む "cat <path> | p4 login" を
    /// 含んでいて、実行後の File.Delete(batchFile) がコメントアウトされていたため、パスワード絡みの
    /// 一時ファイルがディスクに残り続けるバグがあった。今はログインをバッチの外で行うのでパスワードは
    /// 含まないが、一時ファイルを残さないことは引き続き確認する
    /// （ログインなしの無害なバッチにして、実際の p4 サーバーには依存しない）。
    /// </summary>
    [TestClass]
    public class Form1Tests
    {
        [TestMethod]
        public void バッチ実行後は一時バッチファイルが削除される()
        {
            using (Form1 form = new Form1())
            {
                String batchFile = Path.Combine(Path.GetTempPath(), "PerforceWrapperTest_" + Guid.NewGuid().ToString("N") + ".bat");
                File.WriteAllText(batchFile, "echo test" + Environment.NewLine);

                try
                {
                    var args = new DoWorkEventArgs(new Form1.ExecuteRequest(batchFile, null));
                    MethodInfo method = typeof(Form1).GetMethod("backgroundWorker_DoWork", BindingFlags.NonPublic | BindingFlags.Instance);
                    method.Invoke(form, new object[] { form, args });

                    Assert.IsFalse(File.Exists(batchFile), "一時バッチファイルは実行後に削除されるはず");
                }
                finally
                {
                    // テスト失敗時に備えた後片付け(フィックス後は既に削除済みのはず)
                    if (File.Exists(batchFile)) File.Delete(batchFile);
                }
            }
        }

        // ------------------------------------------------------------------
        // 共通設定の基準CL・ラベル名(普段は読み取り専用、見出しか欄のダブルクリックで編集)
        // ------------------------------------------------------------------

        private static void InvokeHandler(Form1 form, string handlerName, EventArgs args, object sender = null)
        {
            MethodInfo method = typeof(Form1).GetMethod(handlerName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, handlerName + " が見つからない");
            method.Invoke(form, new object[] { sender ?? form, args });
        }

        // 起動直後は「基本操作」タブ。「取得」を選んでおけば基準CLが有効になる
        // (Form1は保存済みの設定を読み込むので、ラジオボタンの状態はテストの中で決めておく)
        private static Form1 NewFormWithGetLatest()
        {
            Form1 form = new Form1();
            form.radioButton_so_menu_get_latest.Checked = true;
            return form;
        }

        [TestMethod]
        public void 共通設定の基準CLとラベル名は最初は読み取り専用()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                Assert.IsTrue(form.textBox_common_changelist.ReadOnly);
                Assert.IsTrue(form.textBox_common_label_name.ReadOnly);
            }
        }

        [TestMethod]
        public void 基準CLの見出しをダブルクリックすると編集できるようになる()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                InvokeHandler(form, "label_common_changelist_DoubleClick", EventArgs.Empty);

                Assert.IsFalse(form.textBox_common_changelist.ReadOnly);
                Assert.IsTrue(form.textBox_common_label_name.ReadOnly, "もう片方の欄は読み取り専用のまま");
            }
        }

        [TestMethod]
        public void 基準CLの欄そのものをダブルクリックしても編集できるようになる()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                InvokeHandler(form, "CommonField_DoubleClick", EventArgs.Empty, form.textBox_common_changelist);

                Assert.IsFalse(form.textBox_common_changelist.ReadOnly);
            }
        }

        [TestMethod]
        public void フォーカスが外れると読み取り専用に戻る()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                form.BeginEditCommonField(form.textBox_common_changelist);
                Assert.IsFalse(form.textBox_common_changelist.ReadOnly);

                InvokeHandler(form, "CommonField_Leave", EventArgs.Empty, form.textBox_common_changelist);

                Assert.IsTrue(form.textBox_common_changelist.ReadOnly);
            }
        }

        [TestMethod]
        public void Enterキーで読み取り専用に戻る()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                form.BeginEditCommonField(form.textBox_common_changelist);

                var args = new System.Windows.Forms.KeyEventArgs(System.Windows.Forms.Keys.Enter);
                InvokeHandler(form, "CommonField_KeyDown", args, form.textBox_common_changelist);

                Assert.IsTrue(form.textBox_common_changelist.ReadOnly);
                Assert.IsTrue(args.SuppressKeyPress, "警告音が鳴らないようEnterは握りつぶす");
            }
        }

        [TestMethod]
        public void 今の操作で使わない欄は無効になりダブルクリックしても編集できない()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                // 「基本操作」タブではラベル名を使わない
                Assert.IsFalse(form.textBox_common_label_name.Enabled);

                InvokeHandler(form, "label_common_label_name_DoubleClick", EventArgs.Empty);

                Assert.IsTrue(form.textBox_common_label_name.ReadOnly);
            }
        }

        [TestMethod]
        public void 基本操作で取得以外を選ぶと基準CLは無効になり編集中でも読み取り専用に戻る()
        {
            using (Form1 form = NewFormWithGetLatest())
            {
                Assert.IsTrue(form.textBox_common_changelist.Enabled);
                form.BeginEditCommonField(form.textBox_common_changelist);

                form.radioButton_so_menu_get_latest.Checked = false;
                form.radioButton_so_menu_checkout.Checked = true;

                Assert.IsFalse(form.textBox_common_changelist.Enabled);
                Assert.IsTrue(form.textBox_common_changelist.ReadOnly);
            }
        }
    }
}
