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
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Tab;

namespace Label_program
{
    public partial class user_list : Form
    {
        string Conn = ConnectionHelper.GetConnectionString("local");

        public event EventHandler<string> ButtonClicked;
        string list_type = "";
        string prod_area = "";

        public user_list(string type)
        {
            list_type = type;

            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private void user_list_Load(object sender, EventArgs e)
        {

            this.Text = "직원 선택";
            this.ControlBox = false;

            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = "SELECT pc_no, part FROM main_setting";
                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        prod_area = Convert.ToString(reader["part"]);
                    }
                }
                sqlServerConnection.Close();
            }

            int buttonCount = 64;
            int columns = 8;

            int buttonWidth = 90;
            int buttonHeight = 50;
            int verticalSpacing = 2;
            int horizontalSpacing = 2;
            int row = 0;
            int column = 0;
            int i = 0;
            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = "";
                string today = DateTime.Now.ToString("yyyy-MM-dd");

                if (list_type == "1")
                {
                    query = $"SELECT name, position from manager where (enddate = '0000-00-00' or enddate >= '{today}' ) and firstpart = '5' and  part = '0{prod_area}'";
                }
                else if (list_type == "2")
                {
                    query = $"SELECT name, position from manager where (enddate = '0000-00-00' or enddate >= '{today}' ) and firstpart = '6' and part = '0{prod_area}'";
                }
                else if (list_type == "3")
                {
                    query = $"SELECT name, position from manager where (enddate = '0000-00-00' or enddate >= '{today}' ) and (firstpart = '1' or firstpart = '2')";
                }
                
                Console.WriteLine(query);

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {

                    while (reader.Read())
                    {
                        System.Windows.Forms.Button button = new System.Windows.Forms.Button();
                        button.Name = "prop_button" + i;

                        string gik = "";


                        switch (reader["position"].ToString())
                        {
                            case "C":
                                gik = "주임";
                                break;
                            case "D":
                                gik = "계장";
                                break;
                            case "E":
                                gik = "대리";
                                break;
                            case "F":
                                gik = "과장";
                                break;
                            case "Q":
                                gik = "팀장";
                                break;
                            case "G":
                                gik = "차장";
                                break;
                            case "H":
                                gik = "부장";
                                break;
                            case "I":
                                gik = "이사";
                                break;
                            case "J":
                                gik = "상무";
                                break;
                            case "L":
                                gik = "전무이사";
                                break;
                            case "M":
                                gik = "사장";
                                break;
                            case "K":
                                gik = "대표이사";
                                break;
                            case "O":
                                gik = "고문";
                                break;
                            case "T":
                                gik = "생산직";
                                break;
                            case "U":
                                gik = "계약직";
                                break;
                            case "R":
                                gik = "실습생";
                                break;

                        }


                        button.Text = gik+ "\n" + reader["name"].ToString();

                        button.Tag = reader["name"].ToString();

                        button.Font = new Font(button.Font.FontFamily, 12, FontStyle.Bold);


                        // 버튼의 크기 설정
                        button.Width = buttonWidth;
                        button.Height = buttonHeight;

                        // 버튼의 행과 열 계산
                        row = i / columns;
                        column = i % columns;

                        // 버튼의 위치 설정
                        button.Top = row * (buttonHeight + verticalSpacing);

                        button.Left = 15 + column * (buttonWidth + horizontalSpacing);


                        button.BackColor = Color.Gainsboro;

                        Controls.Add(button);

                        // 버튼의 이벤트 핸들러 등록 (예: Click 이벤트)
                        button.Click += DynamicButton_Click;
                        i++;
                    }
                    
                }

                sqlServerConnection.Close();

            }


            // for문을 사용하여 동적으로 버튼 생성 및 초기화
            /*
            for (int i = 0; i < buttonCount; i++)
            {

                Button button = new Button();
                button.Name = "prop_button" + i;
                button.Text = "";

                // 버튼의 크기 설정
                button.Width = buttonWidth;
                button.Height = buttonHeight;

                // 버튼의 행과 열 계산
                row = i / columns;
                column = i % columns;

                // 버튼의 위치 설정
                button.Top = row * (buttonHeight + verticalSpacing);

                button.Left = 15 + column * (buttonWidth + horizontalSpacing);


                button.BackColor = Color.Gainsboro;

                Controls.Add(button);

                // 버튼의 이벤트 핸들러 등록 (예: Click 이벤트)
                button.Click += DynamicButton_Click;
            }
            */


        }


        private void DynamicButton_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.Button button = (System.Windows.Forms.Button)sender;
            string buttonValue = button.Tag.ToString();

            // 버튼 클릭 이벤트를 호출하여 선택된 값 전달
            ButtonClicked?.Invoke(this, buttonValue);

            this.Close(); // user_list 폼 닫기


        }

        public void SetData(string data)
        {
            list_type = data;
        }

    }
}
