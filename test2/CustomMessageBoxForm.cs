using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Label_program
{
    public partial class CustomMessageBoxForm : Form
    {
        string text;
        public CustomMessageBoxForm(string message)
        {
            InitializeComponent();
            this.Shown += CustomMessageBoxForm_Shown; // Shown 이벤트 연결
            textBox1.Text = message;
        }

        private void CustomMessageBoxForm_Shown(object sender, EventArgs e)
        {
            button1.Focus(); // 폼이 표시된 후 버튼으로 포커스를 이동시킴
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}