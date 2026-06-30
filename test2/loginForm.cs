using label_program;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using BCrypt.Net;


namespace Label_program
{
    public partial class loginForm : Form
    {

        string Conn = ConnectionHelper.GetConnectionString("local");
        string Connerp = ConnectionHelper.GetConnectionString("erp");

        string user_name = "";
        private user_list user_list;
        public loginForm()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private void loginForm_Load(object sender, EventArgs e)
        {
            this.Text = "로그인";
            this.ControlBox = false;

            textBox2.PasswordChar = '*';

        }

        private void OpenUserListPopup(ListViewItemEventArgs e, string list_type)
        {

            // user_listForm 변수명을 수정
            user_list userListForm = new user_list(list_type);
            userListForm.StartPosition = FormStartPosition.CenterScreen;
            userListForm.ButtonClicked += (sender, value) =>
            {
                // user_list에서 선택된 값 수신
                string selectedValue = value;

                // 수신된 값 처리
                // 예: textBox에 선택된 값을 설정
                textBox1.Text = selectedValue;
            };
            userListForm.ShowDialog();

        }

        private void button1_Click(object sender, EventArgs e)
        {

            OpenUserListPopup(new ListViewItemEventArgs(null), "1");

        }

        private void button2_Click(object sender, EventArgs e)
        {

            OpenUserListPopup(new ListViewItemEventArgs(null), "2");

        }

        private void button3_Click(object sender, EventArgs e)
        {

            OpenUserListPopup(new ListViewItemEventArgs(null), "3");
        }

        private void button6_Click(object sender, EventArgs e)
        {
            using (MySqlConnection sqlServerConnection = new MySqlConnection(Connerp))
            {
                sqlServerConnection.Open();
                string today = DateTime.Now.ToString("yyyy-MM-dd");

                string query = $"SELECT name, n_pwd from hanwoo_account_db.manager where (enddate = '0000-00-00' or enddate >= '{today}' ) and name = '{textBox1.Text}' and  jumin1 = '{textBox2.Text}' ";

                Console.WriteLine(query);

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    bool loginSuccess = false;

                    while (reader.Read())
                    {
                        user_name = reader["name"].ToString();
                        loginSuccess = true;
                        break;
                        
                    }

                    if (!loginSuccess)
                    {
                        alert_box alert_box = new alert_box("아이디, 비밀번호가 틀립니다.");
                        alert_box.StartPosition = FormStartPosition.CenterScreen;
                        alert_box.ShowDialog();
                        return;
                    }
                }

                sqlServerConnection.Close();

            }


            if (user_name != "")
            {

                GlobalVariables.user_name = user_name;

                Form1 mainForm = new Form1();
                mainForm.StartPosition = FormStartPosition.CenterScreen;
                mainForm.Show();

                this.Hide(); // 현재 로그인 폼을 숨깁니다.
            }


        }

        private void button7_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void buttonnum1_Click(object sender, EventArgs e)
        {
            textBox2.Text += "1";
            textBox2.Focus();
        }

        private void buttonnum2_Click(object sender, EventArgs e)
        {
            textBox2.Text += "2";
            textBox2.Focus();
        }

        private void buttonnum3_Click(object sender, EventArgs e)
        {
            textBox2.Text += "3";
            textBox2.Focus();
        }

        private void buttonnum4_Click(object sender, EventArgs e)
        {
            textBox2.Text += "4";
            textBox2.Focus();
        }

        private void buttonnum5_Click(object sender, EventArgs e)
        {
            textBox2.Text += "5";
            textBox2.Focus();
        }

        private void buttonnum6_Click(object sender, EventArgs e)
        {
            textBox2.Text += "6";
            textBox2.Focus();
        }

        private void buttonnum7_Click(object sender, EventArgs e)
        {
            textBox2.Text += "7";
            textBox2.Focus();
        }

        private void buttonnum8_Click(object sender, EventArgs e)
        {
            textBox2.Text += "8";
            textBox2.Focus();
        }

        private void buttonnum9_Click(object sender, EventArgs e)
        {
            textBox2.Text += "9";
            textBox2.Focus();
        }

        private void buttonnum0_Click(object sender, EventArgs e)
        {
            textBox2.Text += "0";
            textBox2.Focus();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            textBox2.Text = textBox2.Text.Remove(textBox2.Text.Length - 1);
            textBox2.Focus();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            if (textBox2.Text.Length > 0)
            {
                textBox2.Clear();
                textBox2.Focus();
            }
        }

       
    }
}
