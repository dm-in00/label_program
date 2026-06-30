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
    public partial class alert_box : Form
    {
        public alert_box(string message)
        {

            InitializeComponent();

            this.Load += alert_box_Load; // Load 이벤트 핸들러 연결

            label1.Text = message;

        }
        private void alert_box_Load(object sender, EventArgs e)
        {
            this.ControlBox = false;
            this.Text = "알림";
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
