using System;
using System.Windows.Forms;

namespace MultiScreen
{
    public partial class ChildDlg : Form
    {
        public ChildDlg(string buttonName)
        {
            InitializeComponent();
            this.Icon = Properties.Resources.MultiScreen;

            ChildDlg_button.Text = buttonName;
        }

        private void ChildDlg_button_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
