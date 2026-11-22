using System;
using System.Collections.Generic;

namespace PerforceWrapper
{
    /// <summary>
    /// もともと Form1.cs に private メソッドとして埋め込まれていた、UIの状態を
    /// ドメインの値へ変換するだけの判定ロジックを、テストできる形に切り出したもの。
    ///
    /// ラジオボタンやタブの選択状態を直接参照する代わりに、
    /// 呼び出し側でその値(bool/int)を渡す形にした。
    /// </summary>
    internal static class Logic
    {
        /// <summary>タブの種類(タブコントロールの並び順と同じ)。</summary>
        internal enum TabId
        {
            BaseOperation,
            SetLabel,
            DiffLabel,
            ApplyLabel,
        }

        /// <summary>選択されているラジオボタンから、実行するPerforce操作の種類を判定する。</summary>
        public static Perforce.OperatorType GetOperatorType(
            bool checkoutChecked, bool restoreChecked, bool deleteChecked, bool getLatestChecked)
        {
            // 「最新を取得」と何も選ばれていない場合はどちらもSync
            if (checkoutChecked)
            {
                return Perforce.OperatorType.Edit;
            }
            if (restoreChecked)
            {
                return Perforce.OperatorType.Revert;
            }
            if (deleteChecked)
            {
                return Perforce.OperatorType.Delete;
            }
            return Perforce.OperatorType.Sync;
        }

        /// <summary>タブコントロールの選択インデックスから、現在のタブIDを判定する(範囲外はBaseOperation)。</summary>
        public static TabId GetCurrentTabId(int selectedTabIndex)
        {
            switch (selectedTabIndex)
            {
                case 1:
                    return TabId.SetLabel;
                case 2:
                    return TabId.DiffLabel;
                case 3:
                    return TabId.ApplyLabel;
                default:
                    return TabId.BaseOperation;
            }
        }

        /// <summary>
        /// 共通設定の「基準CL」を、今の操作で使うかどうか。
        /// 使うのは「基本操作」の「取得」(p4 sync)と「ラベル設定」(p4 tag)だけ。
        /// </summary>
        public static bool IsChangelistUsed(TabId tabId, bool getLatestChecked)
        {
            return (tabId == TabId.BaseOperation && getLatestChecked) || tabId == TabId.SetLabel;
        }

        /// <summary>
        /// 共通設定の「ラベル名」を、今の操作で使うかどうか。
        /// 使うのは「ラベル設定」(付けるラベル)と「ラベルで反映」(反映元のラベル)だけ。
        /// 「ラベルで比較」は比較元・比較先のラベルをタブの中で別に指定する。
        /// </summary>
        public static bool IsLabelNameUsed(TabId tabId)
        {
            return tabId == TabId.SetLabel || tabId == TabId.ApplyLabel;
        }

        /// <summary>ブランチマップの候補として覚えておく最大件数。</summary>
        public const int BranchMapHistoryLimit = 20;

        /// <summary>
        /// 入力候補の一覧へ値を足した、新しい一覧を返す(元の一覧は変えない)。
        /// 足した値が先頭(新しいものが上)。同じ値が既にあれば先頭へ移し、重複は残さない。
        /// 前後の空白は取り除き、空の値は足さない。maxCount件を超えた分は古いもの(末尾)から捨てる。
        /// </summary>
        public static List<string> AddToHistory(IEnumerable<string> history, string value, int maxCount)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            string newValue = (value ?? String.Empty).Trim();
            if (newValue.Length > 0 && maxCount > 0)
            {
                result.Add(newValue);
                seen.Add(newValue);
            }

            foreach (string item in history ?? new string[0])
            {
                if (result.Count >= maxCount)
                {
                    break;
                }

                string trimmed = (item ?? String.Empty).Trim();
                if (trimmed.Length == 0 || !seen.Add(trimmed))
                {
                    continue;
                }
                result.Add(trimmed);
            }

            return result;
        }
    }
}
