using label_program;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Label_program
{
    public partial class Form4 : Form
    {
        public string serch_barcode { get; private set; } // Form4의 값을 저장할 속성
        public string serch_date { get; private set; } // Form4의 값을 저장할 속성
        private System.Windows.Forms.Button clickedButton;

        public Form4()
        {
            InitializeComponent();

            this.Load += Form4_Load; // Load 이벤트 핸들러 연결

        }

        private void Form4_Load(object sender, EventArgs e)
        {
            this.Text = "재발행용 바코드 조회";
            this.ControlBox = false;
            InitializeNumericKeypad();

            textBox1.AutoSize = false;
            textBox1.Width = 500; // 가로 크기 설정
            textBox1.Height = 40; // 세로 크기 설정 (원하는 값으로 변경)
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button1_Click(object sender, EventArgs e)
        {

            if(textBox1.Text.Length > 5)
            {
                serch_barcode = textBox1.Text;
                serch_date = dateTimePicker1.Value.ToString("yyyyMMdd");
                this.Close(); // 현재 폼(Form4)을 닫습니다.
            }
            else
            {
                alert_box alert_box = new alert_box("6자리 이상은 입력해주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();
            }

        }

        private void InitializeNumericKeypad()
        {
            // 0부터 9까지의 버튼에 대해 클릭 이벤트 핸들러 등록
            for (int i = 0; i <= 9; i++)
            {
                string buttonName = "num" + i;
                Control[] foundControls = Controls.Find(buttonName, true);

                if (foundControls.Length > 0 && foundControls[0] is System.Windows.Forms.Button)
                {
                    System.Windows.Forms.Button button = foundControls[0] as System.Windows.Forms.Button;
                    button.Click += NumericButton_Click;
                }

            }
        }

        private void NumericButton_Click(object sender, EventArgs e)
        {
            if (sender is System.Windows.Forms.Button clickedButton)
            {
                textBox1.Text += clickedButton.Text;
                textBox1.Focus();
            }
            else
            {
                Console.WriteLine("Sender is not a Button.");
            }

        }

        private void button4_Click(object sender, EventArgs e)
        {
            clickedButton = sender as System.Windows.Forms.Button;

            if (textBox1 != null && clickedButton != null)
            {
                if (textBox1.Text.Length > 0)
                {
                    textBox1.Text = textBox1.Text.Remove(textBox1.Text.Length - 1);
                    textBox1.Focus();
                }

            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            clickedButton = sender as System.Windows.Forms.Button;

            if (textBox1 != null && clickedButton != null)
            {
                if (textBox1.Text.Length > 0)
                {
                    textBox1.Clear();
                    textBox1.Focus();
                }

            }
        }
    }
}
