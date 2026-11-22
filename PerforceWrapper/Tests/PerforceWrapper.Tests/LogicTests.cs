using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PerforceWrapper.Tests
{
    /// <summary>
    /// Logic（Form1.cs から切り出した、UI状態をドメイン値に変換するだけの判定ロジック）
    /// のテスト。抽出前と挙動が変わっていないことを、抽出後のコードに対して確認する。
    /// </summary>
    [TestClass]
    public class LogicTests
    {
        // ------------------------------------------------------------------
        // GetOperatorType
        // ------------------------------------------------------------------

        [TestMethod]
        public void GetOperatorType_チェックアウトが選択されているとEDIT()
        {
            var result = Logic.GetOperatorType(checkoutChecked: true, restoreChecked: false, deleteChecked: false, getLatestChecked: false);

            Assert.AreEqual(Perforce.OperatorType.Edit, result);
        }

        [TestMethod]
        public void GetOperatorType_復元が選択されているとREVERT()
        {
            var result = Logic.GetOperatorType(checkoutChecked: false, restoreChecked: true, deleteChecked: false, getLatestChecked: false);

            Assert.AreEqual(Perforce.OperatorType.Revert, result);
        }

        [TestMethod]
        public void GetOperatorType_削除が選択されているとDELETE()
        {
            var result = Logic.GetOperatorType(checkoutChecked: false, restoreChecked: false, deleteChecked: true, getLatestChecked: false);

            Assert.AreEqual(Perforce.OperatorType.Delete, result);
        }

        [TestMethod]
        public void GetOperatorType_最新取得が選択されているとSYNC()
        {
            var result = Logic.GetOperatorType(checkoutChecked: false, restoreChecked: false, deleteChecked: false, getLatestChecked: true);

            Assert.AreEqual(Perforce.OperatorType.Sync, result);
        }

        [TestMethod]
        public void GetOperatorType_何も選択されていなければ既定値のSYNC()
        {
            var result = Logic.GetOperatorType(checkoutChecked: false, restoreChecked: false, deleteChecked: false, getLatestChecked: false);

            Assert.AreEqual(Perforce.OperatorType.Sync, result);
        }

        [TestMethod]
        public void GetOperatorType_複数選択されていても判定順の先頭が優先される()
        {
            // 実装は if / else if の連鎖なので、チェックアウトが最優先になる
            // （実際のラジオボタンは単一選択だが、判定順の仕様として記録しておく）。
            var result = Logic.GetOperatorType(checkoutChecked: true, restoreChecked: true, deleteChecked: true, getLatestChecked: true);

            Assert.AreEqual(Perforce.OperatorType.Edit, result);
        }

        // ------------------------------------------------------------------
        // GetCurrentTabId
        // ------------------------------------------------------------------

        [TestMethod]
        public void GetCurrentTabId_0番目はBASE_OPERATION()
        {
            Assert.AreEqual(Logic.TabId.BaseOperation, Logic.GetCurrentTabId(0));
        }

        [TestMethod]
        public void GetCurrentTabId_1番目はSET_LABEL()
        {
            Assert.AreEqual(Logic.TabId.SetLabel, Logic.GetCurrentTabId(1));
        }

        [TestMethod]
        public void GetCurrentTabId_2番目はDIFF_LABEL()
        {
            Assert.AreEqual(Logic.TabId.DiffLabel, Logic.GetCurrentTabId(2));
        }

        [TestMethod]
        public void GetCurrentTabId_3番目はAPPLY_LABEL()
        {
            Assert.AreEqual(Logic.TabId.ApplyLabel, Logic.GetCurrentTabId(3));
        }

        [TestMethod]
        public void GetCurrentTabId_範囲外の値は既定値のBASE_OPERATION()
        {
            Assert.AreEqual(Logic.TabId.BaseOperation, Logic.GetCurrentTabId(99));
            Assert.AreEqual(Logic.TabId.BaseOperation, Logic.GetCurrentTabId(-1));
        }

        // ------------------------------------------------------------------
        // IsChangelistUsed / IsLabelNameUsed(共通設定の基準CL・ラベル名を使う操作か)
        // ------------------------------------------------------------------

        [TestMethod]
        public void IsChangelistUsed_基本操作は取得の時だけ使う()
        {
            Assert.IsTrue(Logic.IsChangelistUsed(Logic.TabId.BaseOperation, getLatestChecked: true));
            Assert.IsFalse(Logic.IsChangelistUsed(Logic.TabId.BaseOperation, getLatestChecked: false));
        }

        [TestMethod]
        public void IsChangelistUsed_ラベル設定では取得の選択に関係なく使う()
        {
            Assert.IsTrue(Logic.IsChangelistUsed(Logic.TabId.SetLabel, getLatestChecked: false));
            Assert.IsTrue(Logic.IsChangelistUsed(Logic.TabId.SetLabel, getLatestChecked: true));
        }

        [TestMethod]
        public void IsChangelistUsed_ラベル比較とラベル反映では使わない()
        {
            Assert.IsFalse(Logic.IsChangelistUsed(Logic.TabId.DiffLabel, getLatestChecked: true));
            Assert.IsFalse(Logic.IsChangelistUsed(Logic.TabId.ApplyLabel, getLatestChecked: true));
        }

        [TestMethod]
        public void IsLabelNameUsed_ラベル設定とラベル反映だけで使う()
        {
            Assert.IsFalse(Logic.IsLabelNameUsed(Logic.TabId.BaseOperation));
            Assert.IsTrue(Logic.IsLabelNameUsed(Logic.TabId.SetLabel));
            Assert.IsFalse(Logic.IsLabelNameUsed(Logic.TabId.DiffLabel), "比較はタブの中で比較元・比較先のラベルを指定する");
            Assert.IsTrue(Logic.IsLabelNameUsed(Logic.TabId.ApplyLabel));
        }

        // ------------------------------------------------------------------
        // AddToHistory(ブランチマップの入力候補)
        // ------------------------------------------------------------------

        [TestMethod]
        public void AddToHistory_新しい値は先頭に入る()
        {
            var result = Logic.AddToHistory(new[] { "a", "b" }, "c", 10);

            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, result);
        }

        [TestMethod]
        public void AddToHistory_既にある値は先頭へ移り重複しない()
        {
            var result = Logic.AddToHistory(new[] { "a", "b", "c" }, "b", 10);

            CollectionAssert.AreEqual(new[] { "b", "a", "c" }, result);
        }

        [TestMethod]
        public void AddToHistory_上限を超えた分は古いもの末尾から捨てる()
        {
            var result = Logic.AddToHistory(new[] { "a", "b", "c" }, "d", 3);

            CollectionAssert.AreEqual(new[] { "d", "a", "b" }, result);
        }

        [TestMethod]
        public void AddToHistory_空や空白だけの値は足さない()
        {
            CollectionAssert.AreEqual(new[] { "a", "b" }, Logic.AddToHistory(new[] { "a", "b" }, "", 10));
            CollectionAssert.AreEqual(new[] { "a", "b" }, Logic.AddToHistory(new[] { "a", "b" }, "   ", 10));
            CollectionAssert.AreEqual(new[] { "a", "b" }, Logic.AddToHistory(new[] { "a", "b" }, null, 10));
        }

        [TestMethod]
        public void AddToHistory_前後の空白は取り除いてから比べる()
        {
            var result = Logic.AddToHistory(new[] { "a", "b" }, " b ", 10);

            CollectionAssert.AreEqual(new[] { "b", "a" }, result);
        }

        [TestMethod]
        public void AddToHistory_元の一覧にあった重複や空の項目も取り除く()
        {
            var result = Logic.AddToHistory(new[] { "a", "", "a", "b" }, "c", 10);

            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, result);
        }

        [TestMethod]
        public void AddToHistory_大文字小文字が違えば別の値として扱う()
        {
            // Perforceのサーバーは大文字小文字を区別する設定もあるため、勝手にまとめない
            var result = Logic.AddToHistory(new[] { "Main_To_Rel" }, "main_to_rel", 10);

            CollectionAssert.AreEqual(new[] { "main_to_rel", "Main_To_Rel" }, result);
        }

        [TestMethod]
        public void AddToHistory_元の一覧は書き換えない()
        {
            var history = new System.Collections.Generic.List<string> { "a", "b" };

            Logic.AddToHistory(history, "c", 10);

            CollectionAssert.AreEqual(new[] { "a", "b" }, history);
        }
    }
}
