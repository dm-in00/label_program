using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Google.Protobuf.WellKnownTypes;
using MySql.Data.MySqlClient;
using MySqlX.XDevAPI.Common;
using MySqlX.XDevAPI.Relational;
using static System.Net.Mime.MediaTypeNames;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
using ZXing;
using System.Text.RegularExpressions;
using System.Data.SqlClient;
using System.Reflection;
using System.Web;
using ZXing.QrCode.Internal;
using System.Drawing.Printing;
using System.Globalization;
using System.IO.Ports;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.NetworkInformation;
using Label_program;
using System.Security.Policy;
using System.Threading;


namespace label_program
{
    public partial class Form1 : Form
    {
        string Conn = ConnectionHelper.GetConnectionString("local");
        string Connerp = ConnectionHelper.GetConnectionString("erp");
        private Form2 form2Instance;

        private Form4 form4;

        private Form3 form3;

        private TextBox focusedTextBox;
        private Button clickedButton;
        static SerialPort _serialPort;
        static bool _continue = true;
        Button previousButton = null;
        string weight_type = "1";
        private Panel panel1;
        private List<Label> labels;

        string pro_button_type = "1";
        string prod_area = "";
        string pc_no = "";
        string bottle_count = "";
        string om_code = "";
        string os_no = "";
        private System.Windows.Forms.Timer idleTimer;
        private System.Windows.Forms.Timer idleTimer2;

        string os_type = "";
        private static StringBuilder buffer = new StringBuilder();

        string end_check = "";

        private DateTime old_date;

        public Form1()
        {
            InitializeComponent();
            InitializeDynamicButtons("0");
            WindowState = FormWindowState.Maximized;


            string folderPath = @"barcode_img\"; // 폴더 경로를 지정합니다.

            // 폴더 내의 모든 이미지 파일을 가져옵니다.
            string[] imageFiles = Directory.GetFiles(folderPath, "*.png"); // 이미지 확장자에 맞게 변경

            // 각 이미지 파일을 삭제합니다.
            foreach (string file in imageFiles)
            {
                File.Delete(file);
                Console.WriteLine($"{file} deleted successfully.");
            }

            form3 = new Form3();

            // Form3의 이벤트 핸들러 등록
            form3.ListViewItemClicked += Form3_ListViewItemClicked;
            listView1.ItemSelectionChanged += listView1_ItemSelectionChanged;
            dateTimePicker1.ValueChanged += dateTimePicker1_ValueChanged;
            textBox13.TextChanged += textBox13_TextChanged;

            InitializeNumericKeypad();

            // TextBox에 Enter 이벤트 핸들러 등록
            //textBox12.Enter += TextBox_Enter;
            //textBox13.Enter += TextBox_Enter;
            //textBox14.Enter += TextBox_Enter;
            //textBox15.Enter += TextBox_Enter;
            //textBox16.Enter += TextBox_Enter;
            //textBox17.Enter += TextBox_Enter;
            //textBox18.Enter += TextBox_Enter;
            /*
            textBox15.Enabled = false;
            textBox16.Enabled = false;
            textBox17.Enabled = false;
            textBox18.Enabled = false;
            */

            textBox11.Text = "2";
            textBox5.Enter += TextBox_Enter;

            button15.Text = "1장" + Environment.NewLine + "인쇄";
            button16.Text = "2장" + Environment.NewLine + "인쇄";

            button3.Visible = false;
            button4.Visible = false;
            button8.Visible = false;
            button32.Visible = false;
            button28.Visible = false;
            textBox5.Visible = false;

            // 타이머 초기화
            idleTimer = new System.Windows.Forms.Timer();
            idleTimer.Interval = 300 * 1000; // 300초 (밀리초 단위)
            idleTimer.Tick += IdleTimer_Tick;

            // 타이머 초기화
            idleTimer2 = new System.Windows.Forms.Timer();
            idleTimer2.Interval = 30 * 1000; // 30초 (밀리초 단위)
            idleTimer2.Tick += IdleTimer_Tick2;

            // 폼에 이벤트 핸들러 추가
            this.Load += Form1_Load;
            this.MouseMove += Form1_MouseMove;

            // TextBox에 Leave 이벤트 핸들러 등록
            //textBox13.Leave += TextBox_Leave;
            panel1 = new Panel();

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            this.Text = "일품한우 라벨 프로그램";
            this.ControlBox = false;
            comboBox1.SelectedItem = "일반";

            textBox12.Text = "0.00";

            old_date = dateTimePicker1.Value; // 초기값 설정


            textBox12.ReadOnly = true;
            textBox13.ReadOnly = true;
            textBox14.ReadOnly = true;
            textBox15.ReadOnly = true;
            textBox16.ReadOnly = true;
            textBox17.ReadOnly = true;
            textBox18.ReadOnly = true;
            textBox12.BackColor = Color.White;
            textBox13.BackColor = Color.White;
            textBox14.BackColor = Color.White;
            textBox15.BackColor = Color.White;
            textBox16.BackColor = Color.White;
            textBox17.BackColor = Color.White;
            textBox18.BackColor = Color.White;

            int buttonCount = 80;
            int columns = 10;

            // 버튼의 크기 및 간격 설정
            int buttonWidth = 90;
            int buttonHeight = 50;
            int verticalSpacing = 2;
            int horizontalSpacing = 2;
            checkBox5.Checked = true;
            checkBox7.Checked = true;

            //인터넷 연결 확인
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = ping.Send("8.8.8.8");

                    if (reply.Status == IPStatus.Success)
                    {
                        label4.Text = "ON";
                        label4.BackColor = Color.LightGreen;
                    }
                    else
                    {
                        label4.Text = "OFF";
                        label4.BackColor = Color.Red;
                    }
                }
            }
            catch (PingException)
            {
                label4.Text = "OFF";
                label4.BackColor = Color.Red;
            }

            // for문을 사용하여 동적으로 버튼 생성 및 초기화
            for (int i = 0; i < buttonCount; i++)
            {

                Button button = new Button();
                button.Name = "prop_button" + i;
                button.Text = "";

                // 버튼의 크기 설정
                button.Width = buttonWidth;
                button.Height = buttonHeight;

                // 버튼의 행과 열 계산
                int row = i / columns;
                int column = i % columns;

                // 버튼의 위치 설정
                button.Top = row * (buttonHeight + verticalSpacing);

                button.Left = 15 + column * (buttonWidth + horizontalSpacing);


                button.BackColor = Color.Gainsboro;


                // Panel2에 버튼 추가
                splitContainer2.Panel2.Controls.Add(button);

                // 버튼의 이벤트 핸들러 등록 (예: Click 이벤트)
                button.Click += DynamicButton_Click;
            }

            this.button9.BackColor = Color.YellowGreen;

            list_view_set("", "");

            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = "SELECT pc_no, part from main_setting";

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        pc_no = reader["pc_no"].ToString();
                        prod_area = Convert.ToString((int)reader["part"]);
                    }
                }

                label3.Text = $"{GlobalVariables.user_name}\n{pc_no}번 PC";

                if (prod_area == "3")
                {
                    textBox3.Text = "㈜삼세";

                }
                else if (prod_area == "1")
                {
                    textBox3.Text = "㈜팜스토리 한냉";

                }
                textBox4.Text = "농업회사법인 품 주식회사";

                sqlServerConnection.Close();

            }

            new_scale_conn();

            bottle_setting();

            idleTimer.Start();
            idleTimer2.Start();


        }


        static void WriteLog(string filePath, string message)
        {
            try
            {
                // 로그 파일이 없으면 생성하고 이미 있다면 기존 파일에 이어씁니다.
                using (StreamWriter writer = File.AppendText(filePath))
                {
                    writer.WriteLine(message); // 메시지를 로그 파일에 씁니다.
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"로그를 기록하는 중 오류가 발생했습니다: {ex.Message}");
            }
        }

        private void new_scale_conn()
        {
            weight_type = "1";
            textBox13.ReadOnly = true;
            textBox13.BackColor = Color.White;
            this.button9.BackColor = Color.YellowGreen;
            this.button10.BackColor = Color.Gainsboro;

            // 시리얼 포트 인스턴스 생성
            _serialPort = new SerialPort();

            // 시리얼 포트 설정
            _serialPort.PortName = "COM1";
            _serialPort.BaudRate = 9600;
            _serialPort.DataBits = 8;
            _serialPort.Parity = Parity.None;
            _serialPort.StopBits = StopBits.One;
            _serialPort.Handshake = Handshake.None;

            // DataReceivedHandler 메서드에 현재 폼의 인스턴스를 전달하여 등록
            _serialPort.DataReceived += (s, evt) =>
            {
                try
                {
                    DataReceivedHandler(this, s, evt);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("DataReceivedHandler Error: " + ex.Message);
                }
            };

            _serialPort.ErrorReceived += new SerialErrorReceivedEventHandler(serialPort_ErrorReceived);

            // 시리얼 포트가 이미 열려 있다면 닫기
            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
            }

            try
            {
                // 시리얼 포트 열기
                _serialPort.Open();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                return; // 예외가 발생하면 더 이상 진행하지 않음
            }
        }

        private void list_view_set(string prod_inum, string prod_id)
        {

            new_scale_conn();
            listView1.Items.Clear();
            string om_date = dateTimePicker1.Value.ToString("yyyyMMdd");

            string DB_con = "";
            if (os_type == "2")
            {
                DB_con = Connerp;
            }
            else
            {
                DB_con = Conn;
            }

            using (MySqlConnection conn2 = new MySqlConnection(DB_con))
            {
                conn2.Open();

                DataSet ds = new DataSet();
                string sql = $"select a.prod_id, a.pro_code, b.pro_name, c.co_name, a.prod_weight, a.prod_inum, a.prod_dnum, a.prod_conversion, a.prod_hajaflag from mc_production AS a ";
                sql += $" INNER JOIN mc_product AS b ON a.pro_code = b.pro_code ";
                sql += $" INNER JOIN ba_company AS c ON a.co_code = c.co_code ";
                sql += $" WHERE a.prod_delflag = '0' and a.prod_inum = '{prod_inum}' ";

                if (os_type == "2")
                {
                    sql += $" and (a.prod_conversion = '2' or a.prod_conversion = '3')";
                    sql += $" and a.prod_conversion_date = '{om_date}'";

                }
                else
                {
                    sql += $" and a.prod_date = '{om_date}'";

                }

                MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);


                adpt.Fill(ds, "test1");

                for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    ListViewItem lvi = new ListViewItem();

                    lvi.Text = (i + 1).ToString();

                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_id"].ToString());


                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pro_code"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pro_name"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_name"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_weight"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_dnum"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_inum"].ToString());

                    if (os_type == "2" && ds.Tables[0].Rows[i]["prod_conversion"].ToString() == "3")
                    {
                        lvi.SubItems.Add("완료");

                    }

                    lvi.Tag = ds.Tables[0].Rows[i]["prod_hajaflag"].ToString();


                    if (ds.Tables[0].Rows[i]["prod_id"].ToString() == prod_id || ds.Tables[0].Rows[i]["pro_code"].ToString() == prod_id)
                    {
                        //lvi.Selected = true;
                        lvi.BackColor = Color.LightBlue;
                        lvi.EnsureVisible();
                    }

                    if (ds.Tables[0].Rows[i]["prod_hajaflag"].ToString() == "1")
                    {
                        lvi.BackColor = Color.Tomato;
                    }
                    else
                    {
                        lvi.BackColor = Color.White;

                    }

                    listView1.Items.Add(lvi);
                    listView1.Font = new Font("굴림", 10, FontStyle.Regular);
                    listView1.Columns[3].TextAlign = HorizontalAlignment.Left;

                }

                conn2.Close();

                ImageList imgList = new ImageList();
                imgList.ImageSize = new Size(1, 40);
                listView1.SmallImageList = imgList;
                listView1.GridLines = true;


            }
        }

        private void bottle_setting()
        {
            using (MySqlConnection conn3 = new MySqlConnection(Conn))
            {
                conn3.Open();

                DataSet ds = new DataSet();
                string sql = "select * from bottle_setting ";
                MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn3);


                adpt.Fill(ds, "bottle_setting");

                for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    string bottleWeight = ds.Tables[0].Rows[i]["bottle_weight"].ToString();
                    string bottle_no = ds.Tables[0].Rows[i]["bottle_no"].ToString();

                    switch (bottle_no)
                    {
                        case "1":
                            bottle_weight1.Text = bottleWeight;
                            break;
                        case "2":
                            bottle_weight2.Text = bottleWeight;
                            break;
                        case "3":
                            bottle_weight3.Text = bottleWeight;
                            break;
                        case "4":
                            bottle_weight4.Text = bottleWeight;
                            break;
                        case "5":
                            bottle_weight5.Text = bottleWeight;
                            break;
                        case "6":
                            bottle_weight6.Text = bottleWeight;
                            break;
                        case "7":
                            bottle_weight7.Text = bottleWeight;
                            break;
                    }
                }
                conn3.Close();

            }

        }

        private void Form3_ListViewItemClicked(object sender, ListViewItemEventArgs e)
        {

            string value1 = e.SelectedItem.SubItems[1].Text;//축종

            string value8 = e.SelectedItem.SubItems[8].Text;//축종
            string value9 = e.SelectedItem.SubItems[9].Text;//등급
            string value6 = e.SelectedItem.SubItems[6].Text;//업체코드
            string value7 = e.SelectedItem.SubItems[7].Text;//농가명
            string value3 = e.SelectedItem.SubItems[3].Text;//개체번호
            string value2 = e.SelectedItem.SubItems[2].Text;//최초생산일
            string value12 = e.SelectedItem.SubItems[12].Text;//도체번호
            string value13 = e.SelectedItem.SubItems[13].Text;//무항


            om_code = e.SelectedItem.SubItems[4].Text;//작업지시서 번호
            os_no = e.SelectedItem.SubItems[5].Text;//sub 넘버

            textBox1.Text = value8;
            textBox2.Text = value9;
            textBox15.Text = value6;
            textBox16.Text = value7;
            textBox17.Text = value3;
            textBox18.Text = value12;

            weight_type = "1";

            DateTime dateTime;
            if (DateTime.TryParseExact(value2, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateTime))
            {
                dateTimePicker2.Value = dateTime;
            }
            else
            {
                dateTimePicker2.Value = dateTimePicker1.Value;
            }


            textBox9.Text = "";
            textBox10.Text = "";

            ProductData selectedData = e.SelectedItem.Tag as ProductData;

            // 가져온 데이터가 유효한지 확인
            if (selectedData != null)
            {
                // 예시: 가져온 데이터를 출력
                textBox1.Tag = selectedData.CustomProperty1;
                textBox2.Tag = selectedData.CustomProperty2;
                // ... (필요한 만큼 추가)
            }

            foreach (Control control in splitContainer2.Panel2.Controls)
            {
                if (control is Button && control.Name.Contains("prop_button"))
                {
                    // 버튼의 Text를 지웁니다.
                    ((Button)control).Text = string.Empty;
                    ((Button)control).Tag = string.Empty;
                }
            }

            if (comboBox1.SelectedItem.ToString() == "일반" && value13 == "무항")
            {
                alert_box alert_box = new alert_box("무항생제 라벨용지로 변경해 주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();
            }
            else if (comboBox1.SelectedItem.ToString() == "무항" && value13 == "일반")
            {

                alert_box alert_box = new alert_box("일반 라벨용지로 변경해 주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();
            }


            if (value13 == "무항")
            {
                comboBox1.SelectedItem = "무항";
            }
            else
            {
                comboBox1.SelectedItem = "일반";
            }

            if (value1 == "자체생산")
            {
                os_type = "1";
            }
            else if (value1 == "냉동변환")
            {
                os_type = "2";
            }
            else if (value1 == "제품변환")
            {
                os_type = "3";
            }
            else
            {
                os_type = "1";
            }

            if (os_type == "2")
            {
                EventArgs args = new EventArgs();
                button6_Click(sender, args);
            }
            else
            {
                if (pro_button_type == "1")
                {
                    EventArgs args = new EventArgs();
                    button5_Click(sender, args);
                }
                else if (pro_button_type == "2")
                {
                    EventArgs args = new EventArgs();
                    button6_Click(sender, args);
                }
                else if (pro_button_type == "3")
                {
                    EventArgs args = new EventArgs();
                    button7_Click(sender, args);
                }
            }

            list_view_set(value3, "");

        }

        private void button5_Click(object sender, EventArgs e)
        {
            pro_button_type = "1";
            this.button5.BackColor = Color.YellowGreen;
            this.button6.BackColor = Color.Gainsboro;
            this.button7.BackColor = Color.Gainsboro;
            this.button8.BackColor = Color.Gainsboro;

            foreach (Control control in splitContainer2.Panel2.Controls)
            {
                if (control is Button otherButton && otherButton != clickedButton)
                {
                    otherButton.BackColor = Color.Gainsboro;
                }
            }

            InitializeDynamicButtons("1");

        }

        private void button6_Click(object sender, EventArgs e)
        {
            pro_button_type = "2";
            this.button5.BackColor = Color.Gainsboro;
            this.button6.BackColor = Color.YellowGreen;
            this.button7.BackColor = Color.Gainsboro;
            this.button8.BackColor = Color.Gainsboro;
            foreach (Control control in splitContainer2.Panel2.Controls)
            {
                if (control is Button otherButton && otherButton != clickedButton)
                {
                    otherButton.BackColor = Color.Gainsboro;
                }
            }

            InitializeDynamicButtons("2");
        }

        private void button7_Click(object sender, EventArgs e)
        {
            pro_button_type = "3";
            this.button5.BackColor = Color.Gainsboro;
            this.button6.BackColor = Color.Gainsboro;
            this.button7.BackColor = Color.YellowGreen;
            this.button8.BackColor = Color.Gainsboro;
            foreach (Control control in splitContainer2.Panel2.Controls)
            {
                if (control is Button otherButton && otherButton != clickedButton)
                {
                    otherButton.BackColor = Color.Gainsboro;
                }
            }

            InitializeDynamicButtons("3");
        }

        private void button8_Click(object sender, EventArgs e)
        {
            pro_button_type = "4";
            this.button5.BackColor = Color.Gainsboro;
            this.button6.BackColor = Color.Gainsboro;
            this.button7.BackColor = Color.Gainsboro;
            this.button8.BackColor = Color.YellowGreen;
            foreach (Control control in splitContainer2.Panel2.Controls)
            {
                if (control is Button otherButton && otherButton != clickedButton)
                {
                    otherButton.BackColor = Color.Gainsboro;
                }
            }

            InitializeDynamicButtons("4");
        }


        /*
         private void CreateButtons()
         {
             // 버튼 개수를 지정
             int buttonCount = 5;

             // for문을 사용하여 동적으로 버튼 생성
             for (int i = 0; i < buttonCount; i++)
             {
                 Button button = new Button();
                 button.Name = "dynamicButton" + i;
                 button.Text = "Button " + i;
                 button.Width = 80;
                 button.Height = 30;
                 button.Top = 10 + i * 40;
                 button.Left = 10;

                 // 버튼 이벤트 핸들러 등록
                 button.Click += Button_Click;

                 // 폼에 버튼 추가
                 this.Controls.Add(button);
             }
         }

         private void Button_Click(object sender, EventArgs e)
         {
             // 버튼 클릭 시 실행되는 이벤트 핸들러
             Button clickedButton = (Button)sender;
             MessageBox.Show("Button Clicked: " + clickedButton.Text);
         }
         */

        private void InitializeDynamicButtons(string type)
        {

            if (type != "0")
            {

                using (MySqlConnection conn = new MySqlConnection(Conn))
                {
                    conn.Open();

                    DataSet ds = new DataSet();

                    string sql = "";
                    if (textBox17.Text == "" && (type == "1" || type == "2" || type == "3"))
                    {

                        alert_box alert_box = new alert_box("작업지시서를 먼저 선택해 주세요.");
                        alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                        alert_box.ShowDialog();

                        return;
                    }
                    else
                    {

                        if (type == "1")
                        {
                            sql = $"SELECT p.* from mc_product AS p WHERE p.pro_flag = '1' AND ad_code = '01' AND prop_code != '' AND pd_code = '01' " +
                            $"AND p.md_code = '{textBox1.Tag}' AND p.pc_code = '{textBox2.Tag}' AND cu_code = '01' ORDER BY p.prop_code ASC";
                        }
                        else if (type == "2")
                        {
                            sql = $"SELECT p.* from mc_product AS p WHERE p.pro_flag = '1' AND ad_code = '01' AND prop_code != '' AND pd_code = '01' " +
                            $"AND p.md_code = '{textBox1.Tag}' AND p.pc_code = '{textBox2.Tag}' AND cu_code = '02' ORDER BY p.prop_code ASC";
                        }
                        else if (type == "3")
                        {
                            sql = $"SELECT p.* from mc_product AS p WHERE p.pro_flag = '1' AND ad_code = '01' AND prop_code != '' AND pd_code = '02' " +
                            $"AND p.md_code = '{textBox1.Tag}' AND p.pc_code = '{textBox2.Tag}' ORDER BY p.cu_code ASC, p.prop_code ASC ";
                        }
                        else if (type == "4")
                        {
                            sql = $"SELECT p.* from mc_product AS p WHERE p.pro_flag = '1' AND ad_code = '01' " +
                                $" AND prop_code in ('049', '092', '094', '038', '093') group by p.prop_code ORDER BY p.prop_code ASC";
                        }

                        Console.WriteLine(sql);

                        MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn);
                        adpt.Fill(ds, "mc_product");

                        string bt_name = "";


                        foreach (Control control in splitContainer2.Panel2.Controls)
                        {
                            if (control is Button && control.Name.Contains("prop_button"))
                            {
                                // 버튼의 Text를 지웁니다.
                                ((Button)control).Text = string.Empty;
                                ((Button)control).Tag = string.Empty;
                            }
                        }

                        //받아온 table 전체를 순회
                        for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                        {

                            bt_name = "prop_button" + i;
                            Button foundButton = this.Controls.Find(bt_name, true).FirstOrDefault() as Button;

                            if (foundButton != null)
                            {
                                Tuple<string, string> data;

                                if (type == "4")
                                {
                                    data = Tuple.Create("00000", ds.Tables[0].Rows[i]["pro_labelname01"].ToString());

                                }
                                else
                                {
                                    data = Tuple.Create(ds.Tables[0].Rows[i]["pro_code"].ToString(), ds.Tables[0].Rows[i]["pro_name"].ToString());

                                }

                                if (ds.Tables[0].Rows[i]["cu_code"].ToString() == "02")
                                {
                                    foundButton.ForeColor = Color.Blue;
                                }
                                else
                                {
                                    foundButton.ForeColor = Color.Black;
                                }

                                foundButton.Text = ds.Tables[0].Rows[i]["pro_labelname01"].ToString();
                                foundButton.Font = new Font("Arial", 10, FontStyle.Bold); // Arial 글꼴, 크기 12, 굵은 스타일
                                foundButton.Tag = data;
                            }
                        }
                        conn.Close();
                    }
                }
            }

        }

        private void DynamicButton_Click(object sender, EventArgs e)
        {
            // 동적으로 생성된 버튼의 Click 이벤트 핸들러
            Button clickedButton = (Button)sender;

            // 이전에 클릭한 버튼이 있으면 색상을 원래대로 복원
            if (previousButton != null)
            {
                previousButton.BackColor = Color.Gainsboro;
            }

            // 현재 클릭한 버튼의 색상 변경
            clickedButton.BackColor = Color.YellowGreen;

            // 현재 클릭한 버튼을 이전에 클릭한 버튼으로 설정
            previousButton = clickedButton;


            //버튼 tag에 저장된 값을 들고옴(pro_code, pro_name)
            if (clickedButton.Tag is Tuple<string, string> data)
            {
                clickedButton.BackColor = Color.YellowGreen;

                Tuple<string, string> buttonData = (Tuple<string, string>)clickedButton.Tag;

                // Tuple의 값 출력
                textBox9.Text = buttonData.Item1;
                textBox10.Text = buttonData.Item2;

            }
            else
            {
                textBox9.Text = "";
                textBox10.Text = "";
            }


            if (os_type != "2")
            {
                list_view_search(textBox9.Text);
            }

            if (checkBox7.Checked)
            {
                production_set();
            }

        }

        private void list_view_search(string pro_code)
        {
            foreach (ListViewItem item in listView1.Items)
            {
                if (item.SubItems.Count >= 3 && item.SubItems[2].Text == pro_code)
                {
                    item.BackColor = Color.LightBlue; // 일치하는 항목의 배경색을 LightBlue로 설정합니다.
                    item.EnsureVisible();
                }
                else
                {

                    if (item.Tag.ToString() == "1")
                    {
                        item.BackColor = Color.Tomato;

                    }
                    else
                    {
                        item.BackColor = Color.White; // 일치하지 않는 항목의 배경색을 투명으로 설정합니다.

                    }
                }
            }
        }


        private void button2_Click(object sender, EventArgs e)
        {
            if (form3 != null && !form3.IsDisposed)
            {
                // Form3이 이미 열려 있으면 닫음
                form3.Close();

            }

            string prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");


            form3 = new Form3();
            form3.SetData(prod_date);
            form3.ListViewItemClicked += Form3_ListViewItemClicked;
            form3.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
            form3.Size = new Size(1220, 800); // 너비: 1600, 높이: 1200
            form3.Show();
        }


        private void InitializeNumericKeypad()
        {
            // 0부터 9까지의 버튼에 대해 클릭 이벤트 핸들러 등록
            for (int i = 0; i <= 9; i++)
            {
                string buttonName = "buttonnum" + i;
                Control[] foundControls = Controls.Find(buttonName, true);

                if (foundControls.Length > 0 && foundControls[0] is Button)
                {
                    Button button = foundControls[0] as Button;
                    button.Click += NumericButton_Click;
                }

            }
        }

        private void NumericButton_Click(object sender, EventArgs e)
        {
            clickedButton = sender as Button;

            Console.WriteLine(focusedTextBox + "" + clickedButton);

            if (focusedTextBox != null && clickedButton != null)
            {

                if (focusedTextBox == textBox13 && weight_type == "1")
                {

                }
                else if (focusedTextBox == textBox5)
                {
                    textBox5.Text += clickedButton.Text;
                }
                else
                {
                    focusedTextBox.Text += clickedButton.Text;


                    if (weight_type == "2")
                    {

                        if (double.TryParse(textBox12.Text, out double number12))
                        {
                            // textBox13.Text를 double로 파싱
                            if (double.TryParse(textBox13.Text, out double number13))
                            {
                                // 계산 결과를 textBox14.Text에 출력
                                double sum_weight = number13 - number12;
                                textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                            }

                        }
                    }
                }

                focusedTextBox.Focus();

            }

        }


        private void TextBox_Enter(object sender, EventArgs e)
        {
            if (sender is TextBox textBox)
            {
                focusedTextBox = textBox;
            }
        }

        private void TextBox_Leave(object sender, EventArgs e)
        {
            // 특정 조건을 만족하면 focusedTextBox를 null로 설정하지 않음
            if (sender is TextBox textBox && !ShouldClearFocus(textBox))
            {
                focusedTextBox = null;
            }
        }

        private bool ShouldClearFocus(TextBox textBox)
        {
            // 포커스를 유지할 조건을 정의
            // 예: 특정 TextBox에서 Leave 이벤트를 무시하고 포커스를 유지
            return textBox.Name != "textBoxToKeepFocus";
        }

        private void button14_Click(object sender, EventArgs e)
        {
            clickedButton = sender as Button;

            if (focusedTextBox != null && clickedButton != null)
            {
                if (focusedTextBox.Text.Length > 0)
                {
                    focusedTextBox.Clear();
                    focusedTextBox.Focus();
                }

            }
        }

        private void button23_Click(object sender, EventArgs e)
        {
            clickedButton = sender as Button;

            if (focusedTextBox != null && clickedButton != null)
            {

                if (focusedTextBox == textBox13 && weight_type == "1")
                {

                }
                else
                {
                    focusedTextBox.Text += clickedButton.Text;

                }

                focusedTextBox.Focus();

            }

        }

        private void button25_Click(object sender, EventArgs e)
        {
            clickedButton = sender as Button;

            if (focusedTextBox != null && clickedButton != null)
            {
                if (focusedTextBox.Text.Length > 0)
                {
                    focusedTextBox.Text = focusedTextBox.Text.Remove(focusedTextBox.Text.Length - 1);
                    focusedTextBox.Focus();
                }

            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
            DialogResult result = System.Windows.Forms.MessageBox.Show("프로그램을 종료하시겠습니까?", "종료 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {

                if (_serialPort != null && _serialPort.IsOpen)
                {
                    _serialPort.Close();
                    _serialPort.Dispose(); // 시리얼 포트 리소스 해제
                }

                this.Close();
                System.Windows.Forms.Application.Exit();

            }
        }

        private void button9_Click(object sender, EventArgs e)
        {
            weight_type = "1";
            textBox13.ReadOnly = true;
            textBox13.BackColor = Color.White;
            this.button9.BackColor = Color.YellowGreen;
            this.button10.BackColor = Color.Gainsboro;
        }

        private void button10_Click(object sender, EventArgs e)
        {
            weight_type = "2";
            textBox13.ReadOnly = false;
            textBox13.BackColor = Color.White;
            this.button10.BackColor = Color.YellowGreen;
            this.button9.BackColor = Color.Gainsboro;
        }

        private void bottle_weight1_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight1.Text;
            bottle_count = "1";
            // textBox12.Text를 double로 파싱
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }

        }

        private void bottle_weight2_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight2.Text;
            bottle_count = "2";
            // textBox12.Text를 double로 파싱
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }

        }

        private void bottle_weight3_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight3.Text;
            bottle_count = "3";
            // textBox12.Text를 double로 파싱
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }
        }

        private void bottle_weight4_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight4.Text;
            bottle_count = "4";
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }

        }

        private void bottle_weight5_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight5.Text;
            bottle_count = "5";
            // textBox12.Text를 double로 파싱
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }
        }

        private void bottle_weight6_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight6.Text;
            bottle_count = "6";
            // textBox12.Text를 double로 파싱
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }
        }

        private void bottle_weight7_Click(object sender, EventArgs e)
        {
            textBox12.Text = bottle_weight7.Text;
            bottle_count = "7";
            // textBox12.Text를 double로 파싱
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
                else
                {
                    double sum_weight = 0 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }
            }
            else
            {
                // textBox12.Text를 double로 파싱하는데 실패한 경우
                System.Windows.Forms.MessageBox.Show("숫자 형식의 문자열이 아닙니다.");
            }
        }

        private void button33_Click(object sender, EventArgs e)
        {
            int scrollAmount = 5;

            // 현재 스크롤 위치에서 일정 수치만큼 내리기
            int newTopIndex = Math.Max(0, listView1.TopItem.Index - scrollAmount);
            listView1.TopItem = listView1.Items[newTopIndex];
        }

        private void button34_Click(object sender, EventArgs e)
        {

            int scrollAmount = 5;

            // 현재 스크롤 위치에서 일정 수치만큼 내리기
            listView1.TopItem = listView1.Items[Math.Min(listView1.Items.Count - 1, listView1.TopItem.Index + scrollAmount)];

        }

        private void button100_Click(object sender, EventArgs e)
        {
            dateTimePicker2.Value = dateTimePicker2.Value.AddDays(-1);

        }

        private void button101_Click(object sender, EventArgs e)
        {
            dateTimePicker2.Value = dateTimePicker2.Value.AddDays(1);
        }

        private void button35_Click(object sender, EventArgs e)
        {
            dateTimePicker1.Value = dateTimePicker1.Value.AddDays(-1);

            string da_date = dateTimePicker1.Value.ToString("yyyy-MM-dd");

            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = $"SELECT da_date from ba_dailyend where da_date = '{da_date}' and da_cate = '04' ";

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.HasRows)
                    {
                        end_check = "end";
                    }
                    else
                    {
                        end_check = "";
                    }
                }

                sqlServerConnection.Close();

            }

            Console.WriteLine(da_date + "" + end_check);

            set_order();
            list_view_set("", "");
            textBox15.Text = "";
            textBox16.Text = "";
            textBox17.Text = "";
            textBox18.Text = "";

        }

        private void button36_Click(object sender, EventArgs e)
        {

            dateTimePicker1.Value = dateTimePicker1.Value.AddDays(1);

            string da_date = dateTimePicker1.Value.ToString("yyyy-MM-dd");

            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = $"SELECT da_date from ba_dailyend where da_date = '{da_date}' and da_cate = '04' ";

                Console.WriteLine(query);

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.HasRows)
                    {
                        end_check = "end";
                    }
                    else
                    {
                        end_check = "";
                    }
                }

                sqlServerConnection.Close();

            }

            Console.WriteLine(da_date + "" + end_check);

            set_order();
            list_view_set("", "");
            textBox15.Text = "";
            textBox16.Text = "";
            textBox17.Text = "";
            textBox18.Text = "";

        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {

            string da_date = dateTimePicker1.Value.ToString("yyyy-MM-dd");

            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = $"SELECT da_date from ba_dailyend where da_date = '{da_date}' and da_cate = '04' ";

                Console.WriteLine(query);

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.HasRows)
                    {
                        end_check = "end";
                    }
                    else
                    {
                        end_check = "";
                    }
                }

                sqlServerConnection.Close();

            }

            set_order();
            list_view_set("", "");
            textBox15.Text = "";
            textBox16.Text = "";
            textBox17.Text = "";
            textBox18.Text = "";

        }

        private void set_order()
        {
            string prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");

            using (MySqlConnection mysqlConnection = new MySqlConnection(Connerp))
            using (MySqlConnection mysqlConnection1 = new MySqlConnection(Conn))
            {

                mysqlConnection.Open();
                mysqlConnection1.Open();

                string selectQuery = $" select om_no, om_code, om_odate, om_otime, co_code, co_scode, mm_no, om_memo, bu_code, fa_code, br_code, sp_code, om_method, co_name2 from mc_ordermain ";
                selectQuery += $" where om_odate = '{prod_date}' and prod_area = '{prod_area}' ";

                MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

                using (MySqlDataReader reader = selectCommand.ExecuteReader())
                {
                    if (reader.HasRows)
                    {

                        while (reader.Read())
                        {

                            string om_code = reader.GetString("om_code");

                            // 서브 테이블 삭제
                            string sub_del = $"DELETE FROM mc_ordersub WHERE om_code = '{om_code}' ";
                            using (MySqlCommand sub_del_command = new MySqlCommand(sub_del, mysqlConnection1))
                            {
                                sub_del_command.ExecuteNonQuery();
                            }

                            // 메인 테이블 삭제
                            string main_del = $"DELETE FROM mc_ordermain WHERE om_code = '{om_code}' ";
                            using (MySqlCommand main_del_command = new MySqlCommand(main_del, mysqlConnection1))
                            {
                                main_del_command.ExecuteNonQuery();
                            }

                            StringBuilder values = new StringBuilder();
                            StringBuilder columns = new StringBuilder();

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = reader.GetName(i);
                                string columnValue = "";

                                if (!reader.IsDBNull(i))
                                {
                                    columnValue = reader.GetValue(i).ToString();
                                    columns.Append(columnName + ",");
                                    values.Append("'" + columnValue + "',");
                                }
                            }

                            if (columns.Length > 0)
                            {
                                columns.Length--; // 마지막 쉼표 제거
                                values.Length--; // 마지막 쉼표 제거

                                string insertQuery = $"INSERT INTO mc_ordermain ({columns}) VALUES ({values})";

                                using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                                using (MySqlConnection mysqlConnection2 = new MySqlConnection(Connerp))
                                using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                {
                                    sqlServerConnection.Open();
                                    mysqlConnection2.Open();

                                    insertCommand.ExecuteNonQuery();

                                    string selectQuery2 = $" select om_code, os_no, md_code, pc_code, cc_name, os_num, os_coldweight, os_tailweight, os_weight, os_inum, os_dnum, os_division," +
                                        $" os_age, mm_no, fa_code, os_expiration_date, os_conversion, os_eco_type FROM mc_ordersub where om_code = '{om_code}' ";

                                    MySqlCommand selectCommand2 = new MySqlCommand(selectQuery2, mysqlConnection2);

                                    using (MySqlDataReader reader2 = selectCommand2.ExecuteReader())
                                    {
                                        while (reader2.Read())
                                        {
                                            StringBuilder values2 = new StringBuilder();
                                            StringBuilder columns2 = new StringBuilder();

                                            for (int j = 0; j < reader2.FieldCount; j++)
                                            {
                                                string columnName2 = reader2.GetName(j);
                                                string columnValue2 = "";

                                                if (!reader2.IsDBNull(j))
                                                {
                                                    columnValue2 = reader2.GetValue(j).ToString();
                                                    columns2.Append(columnName2 + ",");
                                                    values2.Append("'" + columnValue2 + "',");
                                                }
                                            }

                                            columns2.Length--; // 마지막 쉼표 제거
                                            values2.Length--; // 마지막 쉼표 제거

                                            string insertQuery2 = $"INSERT INTO mc_ordersub ({columns2}) VALUES ({values2})";

                                            using (MySqlCommand insertCommand2 = new MySqlCommand(insertQuery2, sqlServerConnection))
                                            {
                                                insertCommand2.ExecuteNonQuery();
                                            }
                                        }
                                    }
                                }
                            }

                        }
                    }
                    else
                    {

                    }
                    reader.Close(); // 반복문 종료 후에 reader를 닫음
                }

                mysqlConnection.Close();
                mysqlConnection1.Close();

            }

        }

        private void listView1_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e) //리스트뷰 선택시 색상변경
        {

            if (e.IsSelected)
            {
                // 선택된 항목의 배경색 변경
                e.Item.BackColor = Color.LightBlue;

                //선택시 정중량으로 변경
                weight_type = "2";
                textBox13.ReadOnly = false;
                textBox13.BackColor = Color.White;
                this.button10.BackColor = Color.YellowGreen;
                this.button9.BackColor = Color.Gainsboro;

                // 선택된 열의 2번째 칸(인덱스 1)의 값을 가져오기
                string prod_id = e.Item.SubItems[1].Text;

                using (MySqlConnection conn2 = new MySqlConnection(Conn))
                {
                    conn2.Open();

                    DataSet ds = new DataSet();
                    string sql = "select co_code from mc_production where prod_id = '" + prod_id + "' ";
                    MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);


                    adpt.Fill(ds, "mc_production");

                    if (ds.Tables[0].Rows.Count > 0)
                    {


                        textBox13.Text = e.Item.SubItems[5].Text;
                        textBox14.Text = e.Item.SubItems[5].Text;

                        textBox15.Text = ds.Tables[0].Rows[0]["co_code"].ToString();
                        textBox16.Text = e.Item.SubItems[4].Text;
                        textBox17.Text = e.Item.SubItems[7].Text;
                        textBox18.Text = e.Item.SubItems[6].Text;

                        textBox9.Text = e.Item.SubItems[2].Text;
                        textBox10.Text = e.Item.SubItems[3].Text;


                    }
                    else
                    {
                        using (MySqlConnection conn3 = new MySqlConnection(Connerp))
                        {
                            conn3.Open();

                            DataSet ds2 = new DataSet();
                            string sql2 = "select co_code from mc_production where prod_id = '" + prod_id + "' ";
                            MySqlDataAdapter adpt2 = new MySqlDataAdapter(sql2, conn3);
                            adpt2.Fill(ds2, "mc_production");

                            if (ds2.Tables[0].Rows.Count > 0)
                            {
                                textBox13.Text = e.Item.SubItems[5].Text;
                                textBox14.Text = e.Item.SubItems[5].Text;

                                textBox15.Text = ds2.Tables[0].Rows[0]["co_code"].ToString();
                                textBox16.Text = e.Item.SubItems[4].Text;
                                textBox17.Text = e.Item.SubItems[7].Text;
                                textBox18.Text = e.Item.SubItems[6].Text;

                                textBox9.Text = e.Item.SubItems[2].Text;
                                textBox10.Text = e.Item.SubItems[3].Text;
                            }

                            conn3.Close();

                        }

                    }

                    if (double.TryParse(textBox12.Text, out double number12))
                    {
                        // textBox13.Text를 double로 파싱
                        if (double.TryParse(textBox14.Text, out double number13))
                        {
                            // 계산 결과를 textBox14.Text에 출력
                            double sum_weight = number13 + number12;

                            Invoke((MethodInvoker)delegate
                            {
                                // UI 스레드에서 실행되어야 하는 코드
                                textBox13.Text = sum_weight.ToString("0.00");

                            });
                        }
                    }


                    conn2.Close();


                }

            }
            else
            {
                // 선택 해제된 항목의 배경색 초기화

                if (e.Item.Tag.ToString() == "1") //원래 B급이였던 제품은 B급으로
                {
                    e.Item.BackColor = Color.Tomato;
                }
                else
                {
                    e.Item.BackColor = Color.White;
                }
            }
        }

        private void button22_Click(object sender, EventArgs e) //삭제 버튼
        {

            if (end_check == "end")
            {
                alert_box alert_box = new alert_box("마감된 날짜의 제품은 삭제할 수 없습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;
            }

            if (os_type == "2")
            {

                alert_box alert_box = new alert_box("냉동변환제품은 삭제할 수 없습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;

            }

            if (listView1.SelectedItems.Count > 0)
            {
                ListViewItem selected = listView1.SelectedItems[0];
                // 첫 번째 서브 아이템 (인덱스 0부터 시작)
                string prod_id = selected.SubItems[1].Text;
                string write_name = GlobalVariables.user_name;
                // 선택된 항목에 대한 작업 수행

                DialogResult result = System.Windows.Forms.MessageBox.Show(prod_id + "를 삭제하시겠습니까?", "확인", MessageBoxButtons.OKCancel);
                if (result == DialogResult.OK)
                {

                    using (MySqlConnection erp_connection1 = new MySqlConnection(Connerp)) //본썹
                    {
                        erp_connection1.Open();

                        try
                        {
                            string erp_query = "UPDATE mc_production SET ";
                            erp_query += " prod_delflag = '1' ";
                            erp_query += " where prod_id = @prod_id ";

                            using (MySqlCommand command1 = new MySqlCommand(erp_query, erp_connection1))
                            {

                                command1.Parameters.AddWithValue("@prod_id", prod_id);

                                command1.ExecuteNonQuery();

                                using (MySqlConnection erp_connection2 = new MySqlConnection(Connerp))
                                {

                                    erp_connection2.Open();

                                    string erp_query2 = "UPDATE mc_productionstock SET ";
                                    erp_query2 += " prod_rflag = '8' ";
                                    erp_query2 += " where prod_code = @prod_code ";

                                    using (MySqlCommand command2 = new MySqlCommand(erp_query2, erp_connection2))
                                    {
                                        // 매개변수 추가
                                        command2.Parameters.AddWithValue("@prod_code", prod_id);

                                        command2.ExecuteNonQuery();


                                        using (MySqlConnection erp_connection3 = new MySqlConnection(Connerp)) //본썹
                                        {

                                            erp_connection3.Open();

                                            string erp_query3 = "INSERT INTO mc_productiondelete SET ";
                                            erp_query3 += " prod_id = @prod_id ";
                                            erp_query3 += ", write_name = @write_name ";
                                            erp_query3 += ", write_date = now() ";
                                            erp_query3 += ", server_transfer_fg = 'Y' ";

                                            using (MySqlCommand command3 = new MySqlCommand(erp_query3, erp_connection3))
                                            {
                                                command3.Parameters.AddWithValue("@prod_id", prod_id);
                                                command3.Parameters.AddWithValue("@write_name", write_name);

                                                command3.ExecuteNonQuery();
                                            }
                                            erp_connection3.Close();
                                        }

                                    }
                                    erp_connection2.Close();

                                }

                                erp_connection1.Close();

                            }


                            using (MySqlConnection connection1 = new MySqlConnection(Conn))
                            {

                                connection1.Open();

                                string up_query = "UPDATE mc_production SET ";
                                up_query += " prod_delflag = '1' ";
                                up_query += " where prod_id = @prod_id ";

                                using (MySqlCommand command1 = new MySqlCommand(up_query, connection1))
                                {

                                    command1.Parameters.AddWithValue("@prod_id", prod_id);

                                    command1.ExecuteNonQuery();

                                    using (MySqlConnection connection2 = new MySqlConnection(Conn))
                                    {

                                        connection2.Open();

                                        string up_query2 = "UPDATE mc_productionstock SET ";
                                        up_query2 += " prod_rflag = '8' ";
                                        up_query2 += " where prod_code = @prod_code ";

                                        using (MySqlCommand command2 = new MySqlCommand(up_query2, connection2))
                                        {
                                            // 매개변수 추가
                                            command2.Parameters.AddWithValue("@prod_code", prod_id);

                                            command2.ExecuteNonQuery();

                                        }
                                        connection2.Close();

                                    }

                                }

                                connection1.Close();

                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("트랜잭션 실행 중 예외 발생: " + ex.Message);

                            using (MySqlConnection connection1 = new MySqlConnection(Conn))
                            {

                                connection1.Open();

                                string up_query = "UPDATE mc_production SET ";
                                up_query += " prod_delflag = '1' ";
                                up_query += " where prod_id = @prod_id ";

                                using (MySqlCommand command1 = new MySqlCommand(up_query, connection1))
                                {

                                    command1.Parameters.AddWithValue("@prod_id", prod_id);

                                    command1.ExecuteNonQuery();

                                    using (MySqlConnection connection2 = new MySqlConnection(Conn))
                                    {

                                        connection2.Open();

                                        string up_query2 = "UPDATE mc_productionstock SET ";
                                        up_query2 += " prod_rflag = '8' ";
                                        up_query2 += " where prod_code = @prod_code ";

                                        using (MySqlCommand command2 = new MySqlCommand(up_query2, connection2))
                                        {
                                            // 매개변수 추가
                                            command2.Parameters.AddWithValue("@prod_code", prod_id);

                                            command2.ExecuteNonQuery();

                                            using (MySqlConnection connection3 = new MySqlConnection(Conn)) //본썹
                                            {

                                                connection3.Open();

                                                string up_query3 = "INSERT INTO mc_productiondelete SET ";
                                                up_query3 += " prod_id = @prod_id ";
                                                up_query3 += ", write_name = @write_name ";
                                                up_query3 += ", write_date = now() ";
                                                up_query3 += ", server_transfer_fg = 'N' ";

                                                using (MySqlCommand command3 = new MySqlCommand(up_query3, connection3))
                                                {
                                                    command3.Parameters.AddWithValue("@prod_id", prod_id);
                                                    command3.Parameters.AddWithValue("@write_name", write_name);

                                                    command3.ExecuteNonQuery();
                                                }
                                                connection3.Close();
                                            }

                                        }
                                        connection2.Close();

                                    }

                                }

                                connection1.Close();

                            }
                        }

                        erp_connection1.Close();

                    }
                    list_view_set(textBox17.Text, prod_id);

                }

            }
            else
            {

                alert_box alert_box = new alert_box("삭제할 제품을 선택해 주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;
            }
        }

        private void button29_Click(object sender, EventArgs e)
        {
            production_set();
        }

        private async void production_set()
        {

            if (end_check == "end")
            {
                alert_box alert_box = new alert_box("마감된 날짜는 제품을 생산할 수 없습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;
            }
            string om_date = dateTimePicker1.Value.ToString("yyMMdd");
            string om_date2 = dateTimePicker1.Value.ToString("yyyyMMdd");
            string expiration_date = dateTimePicker2.Value.ToString("yyyyMMdd");
            DateTime period = dateTimePicker2.Value;
            int pe_day = 0;

            string prod_punitcost = "";
            string prod_pcost = "";
            string prod_scost = "";
            string bu_code = "";
            string fa_code = "";
            double prop_dweight = 0;

            string co_code = textBox15.Text;
            string co_code2 = "";
            string prod_labelname = comboBox1.SelectedItem.ToString();
            string cc_name = "";
            string os_age = "";
            string mm_no = "";
            string co_scode = "";
            string sn_number = "";
            string prod_cate = "1";
            string barcode = "";

            string prop_qty = "";
            string prod_qty = "";

            string prod_inum = textBox17.Text;
            string prod_dnum = textBox18.Text;

            string prod_iceflag = "0";
            string prod_conversion = "1";
            string prod_conversion_date = "";

            if (os_type == "3")
            {
                prod_iceflag = "2";
                prod_conversion = "3";
                prod_conversion_date = om_date;
            }

            if (co_code.Length == 4)
            {
                co_code2 = "0000000" + co_code;
            }
            else
            {
                co_code2 = co_code;

            }

            string pro_code = textBox9.Text;

            if (pro_code == "00000")
            {

            }
            else
            {

                if (om_date == "")
                {
                    alert_box alert_box = new alert_box("생산일의 값이 없습니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();

                    return;
                }
                else if (om_code == "")
                {
                    alert_box alert_box = new alert_box("작업지시서를 선택해 주세요.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                else if (pro_code.Length != 5)
                {
                    alert_box alert_box = new alert_box("잘못된 제품코드 입니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                else if (prod_inum.Length != 12)
                {
                    alert_box alert_box = new alert_box("잘못된 개체번호 입니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                else if (co_code2.Length != 11)
                {
                    alert_box alert_box = new alert_box("잘못된 업체코드 입니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                else if (textBox14.Text == "")
                {
                    alert_box alert_box = new alert_box("중량이 없습니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                else if (double.Parse(textBox14.Text) <= 0)
                {
                    alert_box alert_box = new alert_box("중량이 음수입니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                else if (textBox14.Text == "" || textBox14.Text is null)
                {
                    alert_box alert_box = new alert_box("중량이 없습니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
            }

            using (MySqlConnection mysqlConnection = new MySqlConnection(Conn))
            {

                mysqlConnection.Open();

                string selectQuery = $" SELECT p.pro_code, p.pro_samount, p.pro_camount, pp.prop_code, pp.prop_dweight, pe.pe_day, pp.prop_qty, count(prod.pro_code) AS prod_qty ";
                selectQuery += $" FROM mc_product as p ";
                selectQuery += $" INNER join mc_productpart as pp on p.prop_code = pp.prop_code ";
                selectQuery += $" INNER join mc_period as pe on p.pe_code = pe.pe_code ";
                selectQuery += $" LEFT JOIN mc_production AS prod ON p.pro_code = prod.pro_code AND prod.prod_date = '{om_date2}' AND prod.prod_inum = '{prod_inum}' and prod.prod_delflag = '0'";
                selectQuery += $" where p.pro_code = '{pro_code}' ";

                MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

                using (MySqlDataReader reader = selectCommand.ExecuteReader())
                {
                    if (reader.HasRows)
                    {
                        while (reader.Read())
                        {

                            prod_punitcost = reader.GetString("pro_samount");
                            prod_scost = reader.GetString("pro_camount");
                            //prop_dweight = reader.GetDouble("prop_dweight");

                            prop_qty = reader.GetString("prop_qty");
                            prod_qty = reader.GetString("prod_qty");

                            pe_day = reader.GetInt32("pe_day");
                        }
                    }
                    else
                    {
                        alert_box alert_box = new alert_box("제품이 조회되지 않습니다.");
                        alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                        alert_box.ShowDialog();
                        return;
                    }
                }
                mysqlConnection.Clone();

            }

            DateTime newperiod = period.AddDays(pe_day);
            string prod_period = newperiod.ToString("yyyyMMdd");

            if (listView1.SelectedItems.Count > 0 && os_type == "2")
            { //선택된 제품이 있을경우 (냉동변환)

                ListViewItem selected = listView1.SelectedItems[0];
                // 첫 번째 서브 아이템 (인덱스 0부터 시작)
                string prod_id = selected.SubItems[1].Text;

                using (MySqlConnection sqlServerConnection = new MySqlConnection(Connerp))
                {
                    sqlServerConnection.Open();

                    string query = $"SELECT prod_barcode from mc_production where prod_id = '{prod_id}' ";

                    MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {

                        if (reader.Read()) // 데이터가 있는지 확인
                        {
                            barcode = reader["prod_barcode"].ToString();

                            using (MySqlConnection erp_connection1 = new MySqlConnection(Connerp)) //본썹
                            {
                                erp_connection1.Open();

                                try
                                {

                                    string erp_query = "UPDATE mc_production SET ";
                                    erp_query += " pro_code = @pro_code ";
                                    erp_query += ", prod_conversion = '3' ";
                                    erp_query += ", prod_iceflag = '1' ";
                                    erp_query += ", prod_period = @prod_period ";
                                    erp_query += " where prod_id = @prod_id ";

                                    using (MySqlCommand command1 = new MySqlCommand(erp_query, erp_connection1))
                                    {
                                        command1.Parameters.AddWithValue("@pro_code", textBox9.Text);
                                        command1.Parameters.AddWithValue("@prod_period", prod_period);
                                        command1.Parameters.AddWithValue("@prod_id", prod_id);
                                        command1.ExecuteNonQuery();

                                        using (MySqlConnection erp_connection2 = new MySqlConnection(Connerp)) //본썹
                                        {

                                            erp_connection2.Open();

                                            string erp_query2 = "UPDATE mc_productionstock SET ";
                                            erp_query2 += " pro_code = @pro_code ";
                                            erp_query2 += " where prod_code = @prod_code ";

                                            using (MySqlCommand command2 = new MySqlCommand(erp_query2, erp_connection2))
                                            {
                                                command2.Parameters.AddWithValue("@pro_code", textBox9.Text);
                                                command2.Parameters.AddWithValue("@prod_code", prod_id);
                                                command2.ExecuteNonQuery();

                                                using (MySqlConnection erp_connection3 = new MySqlConnection(Connerp)) //본썹
                                                {

                                                    erp_connection3.Open();

                                                    string erp_query3 = "INSERT INTO mc_production_conversion SET ";
                                                    erp_query3 += " mpc_flag = '3' ";
                                                    erp_query3 += ", prod_id = @prod_id ";
                                                    erp_query3 += ", prod_area = @prod_area ";
                                                    erp_query3 += ", prod_barcode = @prod_barcode ";
                                                    erp_query3 += ", prod_iceflag = '1' ";
                                                    erp_query3 += ", prod_conversion_date = @prod_conversion_date ";
                                                    erp_query3 += ", write_date = NOW() ";

                                                    using (MySqlCommand command3 = new MySqlCommand(erp_query3, erp_connection3))
                                                    {
                                                        command3.Parameters.AddWithValue("@prod_id", prod_id);
                                                        command3.Parameters.AddWithValue("@prod_area", prod_area);
                                                        command3.Parameters.AddWithValue("@prod_barcode", barcode);
                                                        command3.Parameters.AddWithValue("@prod_conversion_date", om_date2);

                                                        command3.ExecuteNonQuery();
                                                    }
                                                    erp_connection3.Close();
                                                }

                                            }
                                            erp_connection2.Close();
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    using (MySqlConnection erp_connection3 = new MySqlConnection(Conn)) //본썹
                                    {

                                        erp_connection3.Open();

                                        string erp_query3 = "INSERT INTO mc_production_conversion SET ";
                                        erp_query3 += " mpc_flag = '3' ";
                                        erp_query3 += ", prod_id = @prod_id ";
                                        erp_query3 += ", prod_area = @prod_area ";
                                        erp_query3 += ", prod_barcode = @prod_barcode ";
                                        erp_query3 += ", prod_iceflag = '1' ";
                                        erp_query3 += ", prod_conversion_date = @prod_conversion_date ";
                                        erp_query3 += ", write_date = NOW() ";
                                        erp_query3 += ", server_transfer_fg = 'N' ";

                                        using (MySqlCommand command3 = new MySqlCommand(erp_query3, erp_connection3))
                                        {
                                            command3.Parameters.AddWithValue("@prod_id", prod_id);
                                            command3.Parameters.AddWithValue("@prod_area", prod_area);
                                            command3.Parameters.AddWithValue("@prod_barcode", barcode);
                                            command3.Parameters.AddWithValue("@prod_conversion_date", om_date2);

                                            command3.ExecuteNonQuery();
                                        }
                                        erp_connection3.Close();
                                    }
                                }

                                erp_connection1.Close();
                            }

                            string filePath = @"barcode_img\" + barcode + ".png"; // 확인할 파일 경로

                            if (!File.Exists(filePath)) // 파일이 없으면 생성
                            {
                                // 바코드 생성
                                Bitmap barcodeBitmap = GenerateBarcode(barcode);

                                // 생성된 바코드를 이미지 파일로 저장
                                barcodeBitmap.Save(@"barcode_img\" + barcode + ".png");

                                // 좌우 여백 제거
                                Bitmap trimmedBarcodeBitmap = TrimBarcodeImage(barcodeBitmap);

                                // 좌우 여백이 제거된 바코드를 이미지 파일로 저장
                                trimmedBarcodeBitmap.Save(@"barcode_img\" + barcode + ".png");
                            }


                            string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

                            if (!File.Exists(filePath2))
                            {
                                // 이력번호 코드 생성
                                Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                                prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                                trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                            }

                            string label_type = "1";

                            if (comboBox1.SelectedItem.ToString() == "무항")
                            {
                                label_type = "2";
                            }

                            await PrintLabelsAsync(barcode, label_type, prod_area); //냉동변환 제품변환 프린터
                            checkBox1.Checked = false;

                            weight_type = "1";
                            textBox13.ReadOnly = true;
                            textBox13.BackColor = Color.White;
                            this.button9.BackColor = Color.YellowGreen;
                            this.button10.BackColor = Color.Gainsboro;

                            list_view_set(prod_inum, prod_id);
                        }
                    }

                    sqlServerConnection.Close();
                }



            }
            else if (os_type == "2") //냉동변환은 insert 안되게
            {
                alert_box alert_box = new alert_box("냉동변환은 제품선택후 발행해 주세요");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;
            }
            else //일반 제품생산
            {

                Console.WriteLine(prod_qty + " > " + prop_qty);

                if (int.TryParse(prod_qty, out int prodQtyInt) && int.TryParse(prop_qty, out int propQtyInt))
                {
                    if (prodQtyInt >= propQtyInt && prodQtyInt != 0 && propQtyInt != 0)
                    {
                        alert_box alert_box = new alert_box("생산 수량을 초과했습니다.");
                        alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                        alert_box.ShowDialog();
                        return;
                    }
                    Console.WriteLine(prodQtyInt + " > " + propQtyInt);

                }
                else
                {
                    Console.WriteLine("변환오류");
                }

                using (MySqlConnection mysqlConnection = new MySqlConnection(Conn))
                {

                    mysqlConnection.Open();

                    string selectQuery = $" SELECT om.bu_code, om.fa_code, os.cc_name, os.os_age, os.mm_no, om.co_scode, psn.sn_number, om.om_method FROM mc_ordermain AS om ";
                    selectQuery += $" INNER JOIN mc_ordersub AS os ON om.om_code = os.om_code  ";
                    selectQuery += $" INNER JOIN mc_productserialnumbersub AS psn ON os.mm_no = psn.mm_no and om.fa_code = psn.fa_code AND psn.pro_code = '{pro_code}' ";
                    selectQuery += $" WHERE om.om_code = '{om_code}' AND os.os_no = '{os_no}' ";

                    MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

                    using (MySqlDataReader reader = selectCommand.ExecuteReader())
                    {
                        if (reader.HasRows)
                        {
                            while (reader.Read())
                            {
                                bu_code = reader.GetString("bu_code");
                                fa_code = reader.GetString("fa_code");
                                cc_name = reader.GetString("cc_name");

                                if (reader.GetString("os_age") is null)
                                {
                                    os_age = "0";
                                }
                                else
                                {
                                    os_age = reader.GetString("os_age");
                                }

                                mm_no = reader.GetString("mm_no");
                                co_scode = reader.GetString("co_scode");
                                sn_number = reader.GetString("sn_number");
                            }
                        }
                        else
                        {
                            alert_box alert_box = new alert_box("품목 보고번호가 없습니다.");
                            alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                            alert_box.ShowDialog();

                            return;
                        }
                    }
                    mysqlConnection.Clone();

                }

                // 여기서 속지의 수만큼 for문 예정

                int repeat_count = 1;

                if (textBox5.Visible)
                {
                    if (int.TryParse(textBox5.Text, out repeat_count))
                    {

                    }
                }

                for (int i = 0; i < repeat_count; i++)
                {

                    string prod_id = "";
                    using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                    {
                        sqlServerConnection.Open();

                        string query = $"SELECT prod_id from mc_production where prod_date = '{om_date2}' order by prod_id desc limit 1  ";

                        MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                        object p_num = command.ExecuteScalar();

                        if (p_num != null)
                        {
                            long incrementedNum = long.Parse(p_num.ToString()) + 1;
                            prod_id = incrementedNum.ToString();
                        }
                        else
                        {
                            prod_id = pc_no + "" + om_date2 + "0001";

                        }
                        sqlServerConnection.Close();

                    }

                    string prod_num = "";


                    using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                    {
                        sqlServerConnection.Open();

                        string query = $"SELECT count(pro_code) as cnt from mc_production where prod_date = '{om_date2}' AND pro_code = '{pro_code}'";

                        MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                        object pro_cnt = command.ExecuteScalar();
                        long incrementedNum = long.Parse(pro_cnt.ToString()) + 1;

                        // 4자리 숫자로 고정
                        prod_num = incrementedNum.ToString("D4");

                    }

                    double.TryParse(textBox14.Text, out double prod_weight_old);

                    // prop_dweight를 빼고 prod_weight_old를 계산합니다.
                    double prod_weight_calculated = prod_weight_old - prop_dweight;

                    // 결과를 정수로 변환하고 10을 곱합니다.
                    int weight_result = (int)Math.Floor(prod_weight_calculated * 10);

                    double prod_weight = weight_result / 10.0;

                    // 문자열로 변환하고 4자리로 패딩합니다.
                    string prod_weight2 = weight_result.ToString("D4") + "0";

                    // prod_punitcost와 prod_weight를 곱해서 prod_pcost를 계산합니다.
                    double prod_punitcost_num = Convert.ToDouble(prod_punitcost);
                    double prod_weight_num = Convert.ToDouble(prod_weight);
                    double prod_pcost_num = prod_punitcost_num * prod_weight_num;

                    // prod_pcost_num을 문자열로 변환합니다.
                    prod_pcost = prod_pcost_num.ToString();

                    // 바코드로 변환할 숫자 데이터
                    barcode = pc_no + "0" + om_date + co_code2 + pro_code + prod_weight2 + prod_num + "0";

                    string prod_landr = "1";

                    if (checkBox3.Checked)
                    {
                        prod_landr = "2";
                    }
                    else if (checkBox4.Checked)
                    {
                        prod_landr = "3";
                    }

                    int length = barcode.Length;

                    DateTime currentTime = DateTime.Now;
                    string prod_time = currentTime.ToString("HHmm"); // "HH"는 24시간 형식으로 시간을 나타내며, "mm"은 분을 나타냅니다.

                    if (length == 34)
                    {
                        string prod_hajaflag = "0";

                        if (checkBox1.Checked)
                        {
                            prod_hajaflag = "1";
                        }

                        if (checkBox6.Checked)
                        {
                            prod_cate = "2";
                        }

                        try
                        {
                            using (MySqlConnection erp_connection1 = new MySqlConnection(Connerp)) //본썹
                            {
                                erp_connection1.Open();

                                using (MySqlTransaction transaction = erp_connection1.BeginTransaction())
                                {
                                    try
                                    {
                                        string erp_query = $"INSERT INTO mc_production set ";
                                        erp_query += $" prod_id = '{prod_id}' "; //작업번호
                                        erp_query += $", prod_date = '{om_date2}' "; //작업일
                                        erp_query += $", prod_time = '{prod_time}' "; //작업시간
                                        erp_query += $", prod_cate = '{prod_cate}' "; //자체생산, 임가공
                                        erp_query += $", co_code = '{co_code}' "; //농가코드
                                        erp_query += $", pro_code = '{pro_code}' "; //제품코드
                                        erp_query += $", prod_barcode = '{barcode}' "; //제품바코드
                                        erp_query += $", prod_qty = '1' "; //제품수량
                                        erp_query += $", prod_weight = '{prod_weight}' "; //제품중량
                                        erp_query += $", prod_inum = '{prod_inum}' "; //개체이력번호
                                        erp_query += $", prod_punitcost = '{prod_punitcost}' "; //생산단가
                                        erp_query += $", prod_pcost = '{prod_pcost}' "; //생산금액
                                        erp_query += $", prod_scost = '{prod_scost}' "; //판매단가
                                        erp_query += $", prod_period = '{prod_period}' "; //유통기한
                                        erp_query += $", prod_totlabelflag = '0' "; //합산라벨?
                                        erp_query += $", prod_labelname = '{prod_labelname}' "; //라벨형태(일반, 무항)
                                        erp_query += $", prod_delflag = '0' "; //제품 삭제키
                                        erp_query += $", prod_dnum = '{prod_dnum}' "; //도체번호
                                        erp_query += $", bu_code = '{bu_code}' "; //도축장코드
                                        erp_query += $", fa_code = '{fa_code}' "; //가공공장코드
                                        erp_query += $", prod_iceflag = '{prod_iceflag}' "; //냉동변환여부
                                        erp_query += $", prod_hajaflag = '{prod_hajaflag}' "; //하자여부
                                        erp_query += $", prod_hajaprice = '0' "; //하자예상판매가격
                                        erp_query += $", prod_dunitcost = '0' "; //하자할인단가
                                        erp_query += $", prod_minuscost = '0' "; //하자차감액
                                        erp_query += $", prod_weightclass = '{cc_name}' "; //육량등급
                                        erp_query += $", co_code2 = '{co_scode}' "; //임가공?
                                        erp_query += $", order_mid = '{om_code}' "; //작업지시서 번호
                                        erp_query += $", order_sid = '{os_no}' "; //작업지시서 상세 번호
                                        erp_query += $", prod_age = '{os_age}' "; //개월령
                                        erp_query += $", prod_cc_name = '{cc_name}' "; //육량등급
                                        erp_query += $", mm_no = '{mm_no}' "; //제조원코드
                                        erp_query += $", pro_label_code = '{sn_number}' "; //품목보고번호코드
                                        erp_query += $", prod_area = '{prod_area}' "; //지점
                                        erp_query += $", prod_warehouse = '{prod_area}' "; //보관창고 위치
                                        erp_query += $", prod_conversion = '{prod_conversion}' "; //변경상태 - 1:일반, 2:변경요청, 3:변경완료
                                        erp_query += $", prod_conversion_date = '{prod_conversion_date}' "; //변경요청 일자
                                        erp_query += $", prod_landr = '{prod_landr}' "; //좌우구분 - 1:일반, 2:좌, 3:우
                                        erp_query += $", prod_expiration_date = '{expiration_date}' "; //유효기간 시작 일자(제조일)

                                        using (MySqlCommand command1 = new MySqlCommand(erp_query, erp_connection1, transaction))
                                        {
                                            command1.ExecuteNonQuery();
                                        }

                                        using (MySqlConnection erp_connection2 = new MySqlConnection(Connerp)) //본썹
                                        {
                                            erp_connection2.Open();

                                            string erp_query2 = $"INSERT INTO mc_productionstock set ";
                                            erp_query2 += $" prod_code = '{prod_id}' "; //작업번호
                                            erp_query2 += $", pro_code = '{pro_code}' "; //제품코드
                                            erp_query2 += $", pro_barcode = '{barcode}' "; //제품바코드
                                            erp_query2 += $", prod_totlabel = '0' "; //제품수량
                                            erp_query2 += $", prod_totdetaillabel = '0' "; //제품수량
                                            erp_query2 += $", prod_rflag = '0' "; //제품수량
                                            erp_query2 += $", prod_weight = '{prod_weight}' "; //제품중량
                                            erp_query2 += $", co_code = '{co_code}' "; //제품중량
                                            erp_query2 += $", mm_no = '{mm_no}' "; //제조원코드
                                            erp_query2 += $", fa_code = '{fa_code}' "; //가공공장코드
                                            erp_query2 += $", pro_label_code = '{sn_number}' "; //품목보고번호코드
                                            erp_query2 += $", prod_area = '{prod_area}' "; //지점
                                            erp_query2 += $", prod_warehouse = '{prod_area}' "; //보관창고 위치

                                            using (MySqlCommand command2 = new MySqlCommand(erp_query2, erp_connection2, transaction))
                                            {
                                                command2.ExecuteNonQuery();
                                            }
                                        }

                                        using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                                        {
                                            sqlServerConnection.Open();

                                            string insertQuery = $"INSERT INTO mc_production SET ";
                                            insertQuery += $" prod_id = '{prod_id}' "; //작업번호
                                            insertQuery += $", prod_date = '{om_date2}' "; //작업일
                                            insertQuery += $", prod_time = '{prod_time}' "; //작업시간
                                            insertQuery += $", prod_cate = '{prod_cate}' "; //자체생산, 임가공
                                            insertQuery += $", co_code = '{co_code}' "; //농가코드
                                            insertQuery += $", pro_code = '{pro_code}' "; //제품코드
                                            insertQuery += $", prod_barcode = '{barcode}' "; //제품바코드
                                            insertQuery += $", prod_qty = '1' "; //제품수량
                                            insertQuery += $", prod_weight = '{prod_weight}' "; //제품중량
                                            insertQuery += $", prod_inum = '{prod_inum}' "; //개체이력번호
                                            insertQuery += $", prod_punitcost = '{prod_punitcost}' "; //생산단가
                                            insertQuery += $", prod_pcost = '{prod_pcost}' "; //생산금액
                                            insertQuery += $", prod_scost = '{prod_scost}' "; //판매단가
                                            insertQuery += $", prod_period = '{prod_period}' "; //유통기한
                                            insertQuery += $", prod_totlabelflag = '0' "; //합산라벨?
                                            insertQuery += $", prod_labelname = '{prod_labelname}' "; //라벨형태(일반, 무항)
                                            insertQuery += $", prod_delflag = '0' "; //제품 삭제키
                                            insertQuery += $", prod_dnum = '{prod_dnum}' "; //도체번호
                                            insertQuery += $", bu_code = '{bu_code}' "; //도축장코드
                                            insertQuery += $", fa_code = '{fa_code}' "; //가공공장코드
                                            insertQuery += $", prod_iceflag = '{prod_iceflag}' "; //냉동변환여부
                                            insertQuery += $", prod_hajaflag = '{prod_hajaflag}' "; //하자여부
                                            insertQuery += $", prod_hajaprice = '0' "; //하자예상판매가격
                                            insertQuery += $", prod_dunitcost = '0' "; //하자할인단가
                                            insertQuery += $", prod_minuscost = '0' "; //하자차감액
                                            insertQuery += $", prod_weightclass = '{cc_name}' "; //육량등급
                                            insertQuery += $", co_code2 = '{co_scode}' "; //임가공?
                                            insertQuery += $", order_mid = '{om_code}' "; //작업지시서 번호
                                            insertQuery += $", order_sid = '{os_no}' "; //작업지시서 상세 번호
                                            insertQuery += $", prod_age = '{os_age}' "; //개월령
                                            insertQuery += $", prod_cc_name = '{cc_name}' "; //육량등급
                                            insertQuery += $", mm_no = '{mm_no}' "; //제조원코드
                                            insertQuery += $", pro_label_code = '{sn_number}' "; //품목보고번호코드
                                            insertQuery += $", prod_area = '{prod_area}' "; //지점
                                            insertQuery += $", prod_warehouse = '{prod_area}' "; //보관창고 위치
                                            insertQuery += $", prod_conversion = '{prod_conversion}' "; //변경상태 - 1:일반, 2:변경요청, 3:변경완료
                                            insertQuery += $", prod_conversion_date = '{prod_conversion_date}' "; //변경요청 일자
                                            insertQuery += $", prod_landr = '{prod_landr}' "; //좌우구분 - 1:일반, 2:좌, 3:우
                                            insertQuery += $", prod_expiration_date = '{expiration_date}' "; //유효기간 시작 일자(제조일)

                                            insertQuery += $", server_transfer_fg = 'Y' "; //서버전송상태

                                            using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection, transaction))
                                            {
                                                insertCommand.ExecuteNonQuery();

                                                string insertQuery2 = $"INSERT INTO mc_productionstock SET ";
                                                insertQuery2 += $" prod_code = '{prod_id}' "; //작업번호
                                                insertQuery2 += $", pro_code = '{pro_code}' "; //제품코드
                                                insertQuery2 += $", pro_barcode = '{barcode}' "; //제품바코드
                                                insertQuery2 += $", prod_totlabel = '0' "; //제품수량
                                                insertQuery2 += $", prod_totdetaillabel = '0' "; //제품수량
                                                insertQuery2 += $", prod_rflag = '0' "; //제품수량
                                                insertQuery2 += $", prod_weight = '{prod_weight}' "; //제품중량
                                                insertQuery2 += $", co_code = '{co_code}' "; //제품중량
                                                insertQuery2 += $", mm_no = '{mm_no}' "; //제조원코드
                                                insertQuery2 += $", fa_code = '{fa_code}' "; //가공공장코드
                                                insertQuery2 += $", pro_label_code = '{sn_number}' "; //품목보고번호코드
                                                insertQuery2 += $", prod_area = '{prod_area}' "; //지점
                                                insertQuery2 += $", prod_warehouse = '{prod_area}' "; //보관창고 위치
                                                insertQuery2 += $", server_transfer_fg = 'Y' "; //서버전송상태

                                                using (MySqlCommand insertCommand2 = new MySqlCommand(insertQuery2, sqlServerConnection, transaction))
                                                {
                                                    insertCommand2.ExecuteNonQuery();
                                                }
                                            }
                                        }

                                        transaction.Commit();
                                    }
                                    catch (Exception ex)
                                    {
                                        transaction.Rollback();
                                        throw;
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("본섭 DB연결 Error: " + ex.Message);

                            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                            {
                                sqlServerConnection.Open();

                                using (MySqlTransaction transaction = sqlServerConnection.BeginTransaction())
                                {
                                    try
                                    {
                                        string insertQuery = $"INSERT INTO mc_production SET ";
                                        insertQuery += $" prod_id = '{prod_id}' "; //작업번호
                                        insertQuery += $", prod_date = '{om_date2}' "; //작업일
                                        insertQuery += $", prod_time = '{prod_time}' "; //작업시간
                                        insertQuery += $", prod_cate = '{prod_cate}' "; //자체생산, 임가공
                                        insertQuery += $", co_code = '{co_code}' "; //농가코드
                                        insertQuery += $", pro_code = '{pro_code}' "; //제품코드
                                        insertQuery += $", prod_barcode = '{barcode}' "; //제품바코드
                                        insertQuery += $", prod_qty = '1' "; //제품수량
                                        insertQuery += $", prod_weight = '{prod_weight}' "; //제품중량
                                        insertQuery += $", prod_inum = '{prod_inum}' "; //개체이력번호
                                        insertQuery += $", prod_punitcost = '{prod_punitcost}' "; //생산단가
                                        insertQuery += $", prod_pcost = '{prod_pcost}' "; //생산금액
                                        insertQuery += $", prod_scost = '{prod_scost}' "; //판매단가
                                        insertQuery += $", prod_period = '{prod_period}' "; //유통기한
                                        insertQuery += $", prod_totlabelflag = '0' "; //합산라벨?
                                        insertQuery += $", prod_labelname = '{prod_labelname}' "; //라벨형태(일반, 무항)
                                        insertQuery += $", prod_delflag = '0' "; //제품 삭제키
                                        insertQuery += $", prod_dnum = '{prod_dnum}' "; //도체번호
                                        insertQuery += $", bu_code = '{bu_code}' "; //도축장코드
                                        insertQuery += $", fa_code = '{fa_code}' "; //가공공장코드
                                        insertQuery += $", prod_iceflag = '{prod_iceflag} ' "; //냉동변환여부
                                        insertQuery += $", prod_hajaflag = '{prod_hajaflag}' "; //하자여부
                                        insertQuery += $", prod_hajaprice = '0' "; //하자예상판매가격
                                        insertQuery += $", prod_dunitcost = '0' "; //하자할인단가
                                        insertQuery += $", prod_minuscost = '0' "; //하자차감액
                                        insertQuery += $", prod_weightclass = '{cc_name}' "; //육량등급
                                        insertQuery += $", co_code2 = '{co_scode}' "; //임가공?
                                        insertQuery += $", order_mid = '{om_code}' "; //작업지시서 번호
                                        insertQuery += $", order_sid = '{os_no}' "; //작업지시서 상세 번호
                                        insertQuery += $", prod_age = '{os_age}' "; //개월령
                                        insertQuery += $", prod_cc_name = '{cc_name}' "; //육량등급
                                        insertQuery += $", mm_no = '{mm_no}' "; //제조원코드
                                        insertQuery += $", pro_label_code = '{sn_number}' "; //품목보고번호코드
                                        insertQuery += $", prod_area = '{prod_area}' "; //지점
                                        insertQuery += $", prod_warehouse = '{prod_area}' "; //보관창고 위치
                                        insertQuery += $", prod_conversion = '{prod_conversion}' "; //변경상태 - 1:일반, 2:변경요청, 3:변경완료
                                        insertQuery += $", prod_conversion_date = '{prod_conversion_date}' "; //변경요청 일자
                                        insertQuery += $", prod_landr = '{prod_landr}' "; //좌우구분 - 1:일반, 2:좌, 3:우
                                        insertQuery += $", prod_expiration_date = '{expiration_date}' "; //유효기간 시작 일자(제조일)
                                        insertQuery += $", server_transfer_fg = 'N' "; //서버전송상태

                                        using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection, transaction))
                                        {
                                            insertCommand.ExecuteNonQuery();

                                            string insertQuery2 = $"INSERT INTO mc_productionstock SET ";
                                            insertQuery2 += $" prod_code = '{prod_id}' "; //작업번호
                                            insertQuery2 += $", pro_code = '{pro_code}' "; //제품코드
                                            insertQuery2 += $", pro_barcode = '{barcode}' "; //제품바코드
                                            insertQuery2 += $", prod_totlabel = '0' "; //제품수량
                                            insertQuery2 += $", prod_totdetaillabel = '0' "; //제품수량
                                            insertQuery2 += $", prod_rflag = '0' "; //제품수량
                                            insertQuery2 += $", prod_weight = '{prod_weight}' "; //제품중량
                                            insertQuery2 += $", co_code = '{co_code}' "; //제품중량
                                            insertQuery2 += $", mm_no = '{mm_no}' "; //제조원코드
                                            insertQuery2 += $", fa_code = '{fa_code}' "; //가공공장코드
                                            insertQuery2 += $", pro_label_code = '{sn_number}' "; //품목보고번호코드
                                            insertQuery2 += $", prod_area = '{prod_area}' "; //지점
                                            insertQuery2 += $", prod_warehouse = '{prod_area}' "; //보관창고 위치
                                            insertQuery2 += $", server_transfer_fg = 'N' "; //서버전송상태

                                            using (MySqlCommand insertCommand2 = new MySqlCommand(insertQuery2, sqlServerConnection, transaction))
                                            {
                                                insertCommand2.ExecuteNonQuery();
                                            }
                                        }

                                        transaction.Commit();
                                    }
                                    catch (Exception innerEx)
                                    {

                                        transaction.Rollback();
                                        throw;
                                    }
                                }
                            }
                        }

                        string filePath = @"barcode_img\" + barcode + ".png"; // 확인할 파일 경로

                        if (!File.Exists(filePath))
                        {
                            // 바코드 생성
                            Bitmap barcodeBitmap = GenerateBarcode(barcode);

                            // 생성된 바코드를 이미지 파일로 저장
                            barcodeBitmap.Save(@"barcode_img\" + barcode + ".png");

                            // 좌우 여백 제거
                            Bitmap trimmedBarcodeBitmap = TrimBarcodeImage(barcodeBitmap);

                            // 좌우 여백이 제거된 바코드를 이미지 파일로 저장
                            trimmedBarcodeBitmap.Save(@"barcode_img\" + barcode + ".png");
                        }

                        string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

                        if (!File.Exists(filePath2))
                        {
                            // 이력번호 코드 생성
                            Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                            prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                            Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                            trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                        }

                        string label_type = "1";

                        if (comboBox1.SelectedItem.ToString() == "무항")
                        {
                            label_type = "2";
                        }

                        await PrintLabelsAsync(barcode, label_type, prod_area); //일반 생산 프린터
                        checkBox1.Checked = false;

                        weight_type = "1";
                        textBox13.ReadOnly = true;
                        textBox13.BackColor = Color.White;
                        this.button9.BackColor = Color.YellowGreen;
                        this.button10.BackColor = Color.Gainsboro;

                        list_view_set(prod_inum, prod_id);

                    }
                    else
                    {
                        return;
                    }
                }// 속지 for문 종료
            }
        }

        private static SemaphoreSlim semaphoreSlim = new SemaphoreSlim(1, 1);

        private async Task PrintLabelsAsync(string barcode, string label_type, string prod_area)
        {
            await semaphoreSlim.WaitAsync();
            try
            {
                // 인쇄하려는 Label 리스트와 Panel1 전달
                PrintExample printExample = new PrintExample(barcode, label_type, prod_area, os_type);

                // PrintDocument 인스턴스 생성
                PrintDocument printDocument = printExample.PrintDocument;

                int printerIndex = 1; // 예시로 0번째 프린터 선택

                using (MySqlConnection conn2 = new MySqlConnection(Conn))
                {
                    await conn2.OpenAsync();

                    DataSet ds = new DataSet();
                    string sql = "select print_no from main_setting ";
                    MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);

                    adpt.Fill(ds, "main_setting");

                    int.TryParse(ds.Tables[0].Rows[0]["print_no"].ToString(), out printerIndex);
                }

                // 사용 가능한 프린터 목록 가져오기
                PrinterSettings.StringCollection printers = PrinterSettings.InstalledPrinters;

                // 선택한 프린터 순번이 유효한지 확인
                if (printerIndex >= 0 && printerIndex < printers.Count)
                {
                    printDocument.PrinterSettings.PrinterName = printers[printerIndex];

                    if (label_type == "1")
                    {
                        printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 419, 406);
                    }
                    else if (label_type == "2")
                    {
                        printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 396, 453);
                    }
                    else if (label_type == "3")
                    {
                        printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 100, 100);
                    }
                    if (int.TryParse(textBox11.Text, out int print_count))
                    {
                        for (int i = 0; i < print_count; i++)
                        {
                            printDocument.PrintController = new StandardPrintController();
                            printExample.PrintDocument.Print();
                        }
                    }
                    else
                    {
                        printDocument.PrintController = new StandardPrintController();
                        printExample.PrintDocument.Print();
                    }
                }
                else
                {
                    System.Windows.Forms.MessageBox.Show("해당 프린터 순번을 찾을 수 없습니다.");
                }
            }
            finally
            {
                semaphoreSlim.Release();
            }
        }

        private static DateTime Delay(int MS)
        {
            // Thread 와 Timer보다 효율 적으로 사용할 수 있음.
            DateTime ThisMoment = DateTime.Now;
            TimeSpan duration = new TimeSpan(0, 0, 0, 0, MS);
            DateTime AfterWards = ThisMoment.Add(duration);

            while (AfterWards >= ThisMoment)
            {
                System.Windows.Forms.Application.DoEvents();
                ThisMoment = DateTime.Now;
            }
            return DateTime.Now;
        }
        static Bitmap GenerateBarcode(string barcode)
        {
            BarcodeWriter barcodeWriter = new BarcodeWriter();
            barcodeWriter.Format = BarcodeFormat.CODE_128; // 바코드 형식 선택

            barcodeWriter.Options.Width = 280; // 약 7.5cm

            barcodeWriter.Options.Height = 25; // 약 1.1cm
            barcodeWriter.Options.PureBarcode = true;


            Bitmap barcodeBitmap = barcodeWriter.Write(barcode);
            return barcodeBitmap;
        }

        static Bitmap GenerateBarcode2(string barcode)
        {
            BarcodeWriter barcodeWriter = new BarcodeWriter();
            barcodeWriter.Format = BarcodeFormat.CODE_128; // 바코드 형식 선택

            barcodeWriter.Options.Width = 140; // 약 7.5cm

            barcodeWriter.Options.Height = 16; // 약 1.1cm

            barcodeWriter.Options.PureBarcode = true; //바코드만 나오게 할건지?


            Bitmap barcodeBitmap = barcodeWriter.Write(barcode);
            return barcodeBitmap;
        }


        static Bitmap TrimBarcodeImage(Bitmap originalImage)
        {
            // 좌우 여백 크기
            int leftMargin = 5;
            int rightMargin = 5;

            // 새로운 이미지 생성
            Bitmap trimmedImage = new Bitmap(originalImage.Width - leftMargin - rightMargin, originalImage.Height);

            // 좌우 여백을 제외한 부분을 그림
            using (Graphics g = Graphics.FromImage(trimmedImage))
            {
                g.DrawImage(originalImage, new Rectangle(0, 0, trimmedImage.Width, trimmedImage.Height),
                            new Rectangle(leftMargin, 0, trimmedImage.Width, trimmedImage.Height), GraphicsUnit.Pixel);
            }

            return trimmedImage;
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            // 마우스 이동이 감지되면 타이머를 다시 시작
            idleTimer.Stop();
            idleTimer.Start();
        }

        private void IdleTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = ping.Send("8.8.8.8");

                    if (reply.Status == IPStatus.Success)
                    {

                        try
                        {
                            // MySqlConnection 객체 생성 
                            using (MySqlConnection connection = new MySqlConnection(Connerp))
                            {
                                // 데이터베이스 연결 열기
                                connection.Open();

                                // 연결 확인
                                if (connection.State == System.Data.ConnectionState.Open)
                                {
                                    label4.Text = "ON";
                                    label4.BackColor = Color.LightGreen;
                                }
                                else
                                {

                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("오류 발생: " + ex.Message);
                        }

                    }
                    else
                    {
                        label4.Text = "OFF";
                        label4.BackColor = Color.Red;
                    }
                }
            }
            catch (PingException)
            {
                label4.Text = "OFF";
                label4.BackColor = Color.Red;
            }

            string prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");


            try
            {
                using (MySqlConnection mysqlConnection = new MySqlConnection(Conn))
                {
                    mysqlConnection.Open();

                    string selectQuery = $"SELECT * FROM mc_production WHERE prod_date = '{prod_date}' AND server_transfer_fg = 'N'";

                    using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                    using (MySqlDataReader reader = selectCommand.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            try
                            {
                                using (MySqlConnection erp_connection1 = new MySqlConnection(Connerp))
                                {
                                    erp_connection1.Open();
                                    using (MySqlTransaction transaction = erp_connection1.BeginTransaction())
                                    {
                                        string erp_query = $"INSERT INTO mc_production SET ";
                                        erp_query += $" prod_id = '{reader["prod_id"]}' "; //작업번호
                                        erp_query += $", prod_date = '{reader["prod_date"]}' "; //작업일
                                        erp_query += $", prod_time = '{reader["prod_time"]}' "; //작업시간
                                        erp_query += $", prod_cate = '{reader["prod_cate"]}' "; //자체생산, 임가공
                                        erp_query += $", co_code = '{reader["co_code"]}' "; //농가코드
                                        erp_query += $", pro_code = '{reader["pro_code"]}' "; //제품코드
                                        erp_query += $", prod_barcode = '{reader["prod_barcode"]}' "; //제품바코드
                                        erp_query += $", prod_qty = '1' "; //제품수량
                                        erp_query += $", prod_weight = '{reader["prod_weight"]}' "; //제품중량
                                        erp_query += $", prod_inum = '{reader["prod_inum"]}' "; //개체이력번호
                                        erp_query += $", prod_punitcost = '{reader["prod_punitcost"]}' "; //생산단가
                                        erp_query += $", prod_pcost = '{reader["prod_pcost"]}' "; //생산금액
                                        erp_query += $", prod_scost = '{reader["prod_scost"]}' "; //판매단가
                                        erp_query += $", prod_period = '{reader["prod_period"]}' "; //유통기한
                                        erp_query += $", prod_totlabelflag = '0' "; //합산라벨?
                                        erp_query += $", prod_labelname = '{reader["prod_labelname"]}' "; //라벨형태(일반, 무항)
                                        erp_query += $", prod_delflag = '0' "; //제품 삭제키
                                        erp_query += $", prod_dnum = '{reader["prod_dnum"]}' "; //도체번호
                                        erp_query += $", bu_code = '{reader["bu_code"]}' "; //도축장코드
                                        erp_query += $", fa_code = '{reader["fa_code"]}' "; //가공공장코드
                                        erp_query += $", prod_iceflag = '{reader["prod_iceflag"]}' "; //냉동변환여부
                                        erp_query += $", prod_hajaflag = '{reader["prod_hajaflag"]}' "; //하자여부
                                        erp_query += $", prod_hajaprice = '0' "; //하자예상판매가격
                                        erp_query += $", prod_dunitcost = '0' "; //하자할인단가
                                        erp_query += $", prod_minuscost = '0' "; //하자차감액
                                        erp_query += $", prod_weightclass = '{reader["prod_weightclass"]}' "; //육량등급
                                        erp_query += $", co_code2 = '{reader["co_code2"]}' "; //임가공?
                                        erp_query += $", order_mid = '{reader["order_mid"]}' "; //작업지시서 번호
                                        erp_query += $", order_sid = '{reader["order_sid"]}' "; //작업지시서 상세 번호
                                        erp_query += $", prod_age = '{reader["prod_age"]}' "; //개월령
                                        erp_query += $", prod_cc_name = '{reader["prod_cc_name"]}' "; //육량등급
                                        erp_query += $", mm_no = '{reader["mm_no"]}' "; //제조원코드
                                        erp_query += $", pro_label_code = '{reader["pro_label_code"]}' "; //품목보고번호코드
                                        erp_query += $", prod_area = '{reader["prod_area"]}' "; //지점
                                        erp_query += $", prod_warehouse = '{reader["prod_area"]}' "; //보관창고 위치
                                        erp_query += $", prod_conversion = '{reader["prod_conversion"]}' "; //변경상태 - 1:일반, 2:변경요청, 3:변경완료
                                        erp_query += $", prod_conversion_date = '{reader["prod_conversion_date"]}' "; //변경요청 일자
                                        erp_query += $", prod_landr = '{reader["prod_landr"]}' "; //좌우구분 - 1:일반, 2:좌, 3:우
                                        erp_query += $", prod_expiration_date = '{reader["prod_expiration_date"]}' "; //유효기간 시작 일자(제조일)

                                        using (MySqlCommand command1 = new MySqlCommand(erp_query, erp_connection1, transaction))
                                        {
                                            command1.ExecuteNonQuery();
                                        }

                                        using (MySqlConnection erp_connection2 = new MySqlConnection(Connerp))
                                        {
                                            erp_connection2.Open();

                                            string erp_query2 = $"INSERT INTO mc_productionstock SET ";
                                            erp_query2 += $" prod_code = '{reader["prod_id"]}' "; //작업번호
                                            erp_query2 += $", pro_code = '{reader["pro_code"]}' "; //제품코드
                                            erp_query2 += $", pro_barcode = '{reader["prod_barcode"]}' "; //제품바코드
                                            erp_query2 += $", prod_totlabel = '0' "; //제품수량
                                            erp_query2 += $", prod_totdetaillabel = '0' "; //제품수량
                                            erp_query2 += $", prod_rflag = '0' "; //제품수량
                                            erp_query2 += $", prod_weight = '{reader["prod_weight"]}' "; //제품중량
                                            erp_query2 += $", co_code = '{reader["co_code"]}' "; //제품중량
                                            erp_query2 += $", mm_no = '{reader["mm_no"]}' "; //제조원코드
                                            erp_query2 += $", fa_code = '{reader["fa_code"]}' "; //가공공장코드
                                            erp_query2 += $", pro_label_code = '{reader["pro_label_code"]}' "; //품목보고번호코드
                                            erp_query2 += $", prod_area = '{reader["prod_area"]}' "; //지점
                                            erp_query2 += $", prod_warehouse = '{reader["prod_area"]}' "; //보관창고 위치

                                            using (MySqlCommand command2 = new MySqlCommand(erp_query2, erp_connection2, transaction))
                                            {
                                                command2.ExecuteNonQuery();

                                                using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                                                {
                                                    sqlServerConnection.Open();

                                                    string updateQuery = $"UPDATE mc_production SET server_transfer_fg = 'Y' WHERE prod_id = '{reader["prod_id"]}'";
                                                    using (MySqlCommand updateCommand = new MySqlCommand(updateQuery, sqlServerConnection))
                                                    {
                                                        updateCommand.ExecuteNonQuery();

                                                        string updateQuery2 = $"UPDATE mc_productionstock SET server_transfer_fg = 'Y' WHERE prod_code = '{reader["prod_id"]}'";
                                                        using (MySqlCommand updateCommand2 = new MySqlCommand(updateQuery2, sqlServerConnection))
                                                        {
                                                            updateCommand2.ExecuteNonQuery();
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        transaction.Commit();
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error: {ex.Message}");
                                // 트랜잭션 롤백을 포함한 추가적인 예외 처리 로직 추가 가능
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                // 상위 레벨 예외 처리 로직 추가 가능
            }

            using (MySqlConnection mysqlConnection = new MySqlConnection(Conn))
            {

                mysqlConnection.Open();

                string selectQuery = $" SELECT * FROM mc_productiondelete where write_date >= '{prod_date} 00:00:00' and server_transfer_fg = 'N'  ";

                MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

                using (MySqlDataReader reader = selectCommand.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        using (MySqlConnection erp_connection1 = new MySqlConnection(Connerp)) //본썹
                        {
                            erp_connection1.Open();

                            string erp_query = $"UPDATE mc_production SET ";
                            erp_query += $" prod_delfalg = '1' ";
                            erp_query += $" where '{reader["prod_id"]}' ";

                            using (MySqlCommand command1 = new MySqlCommand(erp_query, erp_connection1))
                            {
                                command1.ExecuteNonQuery();

                                using (MySqlConnection erp_connection2 = new MySqlConnection(Connerp)) //본썹
                                {

                                    erp_connection2.Open();

                                    string erp_query2 = $"UPDATE INTO mc_productionstock SET ";
                                    erp_query2 += $" prod_rflag = '8' "; //작업번호
                                    erp_query2 += $" where '{reader["prod_code"]}' "; //제품코드

                                    using (MySqlCommand command2 = new MySqlCommand(erp_query2, erp_connection2))
                                    {
                                        command2.ExecuteNonQuery();

                                        //제품 insert
                                        using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                                        {
                                            sqlServerConnection.Open();

                                            string insertQuery = $"UPDATE mc_production SET ";
                                            insertQuery += $" server_transfer_fg = 'Y' "; //작업번호
                                            insertQuery += $" WHERE prod_id = '{reader["prod_id"]}' "; //작업일

                                            using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                            {

                                                insertCommand.ExecuteNonQuery();

                                            }
                                            sqlServerConnection.Close();
                                        }
                                    }

                                    erp_connection2.Close();
                                }
                            }
                            erp_connection1.Close();
                        }
                    }

                }

                mysqlConnection.Close();

            }

            Console.WriteLine("타이머 동작");
            if (weight_type == "1")
            {
                new_scale_conn();
            }
            idleTimer.Start();
        }

        private void IdleTimer_Tick2(object sender, EventArgs e)
        {
            Console.WriteLine("타이머 동작2");
            if (weight_type == "1")
            {
                new_scale_conn();
            }
            idleTimer2.Start();
        }

        void serialPort_ErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            Console.WriteLine("Serial port error received: " + e.EventType);

            try
            {
                // 오류 발생 시 포트 재연결 시도
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }
                _serialPort.Open();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while reopening port: " + ex.Message);
            }

        }

        private static void DataReceivedHandler(Form1 form, object sender, SerialDataReceivedEventArgs e)
        {
            SerialPort serialPort = (SerialPort)sender;
            string receivedData = serialPort.ReadExisting();

            // 받은 데이터를 버퍼에 추가
            buffer.Append(receivedData);

            string logFilePath = "log.txt"; // 로그 파일 경로

            // 로그를 작성할 내용
            string logMessage = $"[{DateTime.Now}] input data : {receivedData}";

            // 로그를 파일에 쓰기
            //WriteLog(logFilePath, logMessage);

            // 버퍼에서 한 줄씩 데이터를 처리
            while (buffer.ToString().Contains("\n"))
            {
                int endIndex = buffer.ToString().IndexOf("\n");
                string line = buffer.ToString().Substring(0, endIndex);

                // 한 줄을 처리하는 로직을 여기에 추가
                ProcessLine(line, form);

                // 처리한 줄을 버퍼에서 제거
                buffer.Remove(0, endIndex + 1);
            }

        }

        private static void ProcessLine(string line, Form1 form)
        {

            string logFilePath = "log.txt"; // 로그 파일 경로
            string logMessage = $"[{DateTime.Now}] low log : {line}";
            //WriteLog(logFilePath, logMessage);

            // 한 줄씩 받은 데이터를 처리하는 로직을 여기에 작성
            string weight_data = "";

            if (line.Length == 22) //데이터가 22바이트일경우
            {

                char[] charArray = line.ToCharArray();
                int i = 0;
                foreach (char c in charArray)
                {
                    if (i == 6 || i == 7 || i == 8 || i == 17)
                    {

                    }
                    else
                    {
                        weight_data += c;
                    }
                    i++;
                }

            }
            else if (line.Length == 18) //데이터가 18바이트일경우
            {
                weight_data = line;
            }
            else
            {
                weight_data = line;
            }

            try
            {
                // weight_data 문자열의 길이가 충분한지 확인
                if (weight_data.Length >= 14)
                {
                    // Substring 메서드를 사용하여 일부 문자열을 추출

                    weight_data = weight_data.Substring(8, 6).Trim();

                    if (form.weight_type == "1")
                    {

                        if (double.TryParse(form.textBox12.Text, out double number12))
                        {
                            // textBox13.Text를 double로 파싱
                            if (double.TryParse(weight_data, out double number13))
                            {
                                // 계산 결과를 textBox14.Text에 출력
                                double sum_weight = number13 - number12;

                                form.Invoke((MethodInvoker)delegate
                                {
                                    // UI 스레드에서 실행되어야 하는 코드
                                    form.textBox13.Text = weight_data;
                                    form.textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시

                                });
                            }
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                // 예외가 발생했을 때 실행되는 코드 블록
                // 예외 처리 로직을 여기에 작성합니다.
                System.Windows.Forms.MessageBox.Show("예외가 발생했습니다: " + ex.Message);
            }

        }

        private void button11_Click(object sender, EventArgs e)
        {

            Console.WriteLine(comboBox1.SelectedItem.ToString());

            if (form2Instance == null || form2Instance.IsDisposed)
            {
                // Form2 인스턴스 생성 및 선택된 값 전달
                form2Instance = new Form2(comboBox1.SelectedItem.ToString());
                // Form2의 ButtonClicked 이벤트 핸들러 등록
                form2Instance.ButtonClicked += Form2_ButtonClicked;
                // Form2의 ComboBoxValueChanged 이벤트 핸들러 등록
                form2Instance.ComboBox4SelectedIndexChanged += Form2_ComboBoxValueChanged;
                form2Instance.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.

                // Form2를 보여줌
                form2Instance.Show();
            }
            else
            {
                // Form3이 이미 열려 있다면 해당 Form을 활성화
                form2Instance.WindowState = FormWindowState.Normal;
                form2Instance.Focus();
            }

        }

        private void Form2_ButtonClicked(object sender, EventArgs e)
        {
            // Form2를 닫고 새로운 Form2를 엽니다.
            form2Instance.Close();
            form2Instance = new Form2("2");
            form2Instance.ButtonClicked += Form2_ButtonClicked;
            form2Instance.ComboBox4SelectedIndexChanged += Form2_ComboBoxValueChanged;
            form2Instance.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.

            // Form2를 다시 보여줌
            form2Instance.Show();
        }

        private void Form2_ComboBoxValueChanged(object sender, string selectedValue)
        {
            // 선택된 값과 함께 Form2를 닫고 다시 엽니다.
            form2Instance.Close();
            form2Instance = new Form2(selectedValue);
            form2Instance.ButtonClicked += Form2_ButtonClicked;
            form2Instance.ComboBox4SelectedIndexChanged += Form2_ComboBoxValueChanged;
            form2Instance.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.

            form2Instance.Show();
        }

        private void button30_Click(object sender, EventArgs e)
        {
            string bottle_weight = textBox12.Text;
            string new_weight = textBox13.Text;

            if (bottle_weight == "")
            {
                alert_box alert_box = new alert_box("교체하실 용기 중량을 선택해 주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;

            }
            else if (new_weight == "")
            {
                alert_box alert_box = new alert_box(" 중량이 없습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                alert_box.ShowDialog();

                return;

            }
            else
            {
                DialogResult result = System.Windows.Forms.MessageBox.Show(bottle_weight + "를 " + new_weight + "로 교체하시겠습니까?", "확인", MessageBoxButtons.OKCancel);
                if (result == DialogResult.OK)
                {
                    using (MySqlConnection connection = new MySqlConnection(Conn))
                    {

                        connection.Open();

                        string query = "UPDATE bottle_setting SET bottle_weight = @new_weight WHERE bottle_no = @bottle_count";

                        using (MySqlCommand command = new MySqlCommand(query, connection))
                        {

                            // 매개변수 추가
                            command.Parameters.AddWithValue("@bottle_count", bottle_count);
                            command.Parameters.AddWithValue("@new_weight", new_weight);
                            command.ExecuteNonQuery();
                            bottle_setting();
                        }
                        connection.Close();

                    }
                }
            }


        }

        private void button31_Click(object sender, EventArgs e)
        {
            textBox11.Focus();

        }

        private async void button26_Click(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
            {
                ListViewItem selected = listView1.SelectedItems[0];
                // 첫 번째 서브 아이템 (인덱스 0부터 시작)
                string prod_id = selected.SubItems[1].Text;
                string om_date = dateTimePicker1.Value.ToString("yyMMdd");
                string om_date2 = dateTimePicker1.Value.ToString("yyyyMMdd");
                DateTime period = dateTimePicker2.Value;
                int pe_day = 0;

                string co_code = textBox15.Text;
                string co_code2 = "";
                string prod_labelname = comboBox1.SelectedItem.ToString();
                string barcode = "";

                string prod_inum = textBox17.Text;
                string prod_dnum = textBox18.Text;

                if (co_code.Length == 4)
                {
                    co_code2 = "0000000" + co_code;
                }
                else
                {
                    co_code2 = co_code;

                }
                string pro_code = textBox9.Text;
                string dbcon = Conn;

                if (os_type == "2")
                {
                    dbcon = Connerp;
                }

                using (MySqlConnection sqlServerConnection = new MySqlConnection(dbcon))
                {
                    sqlServerConnection.Open();

                    string query = $"SELECT prod_barcode from mc_production where prod_id = '{prod_id}' ";

                    MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read()) // 데이터가 있는지 확인
                        {
                            barcode = reader["prod_barcode"].ToString();

                            using (MySqlConnection mysqlConnection = new MySqlConnection(dbcon))
                            {

                                mysqlConnection.Open();

                                string selectQuery = $" SELECT p.pro_code, p.pro_samount, p.pro_camount, pp.prop_code, pp.prop_dweight, pe.pe_day ";
                                selectQuery += $" FROM mc_product as p ";
                                selectQuery += $" inner join mc_productpart as pp on p.prop_code = pp.prop_code ";
                                selectQuery += $" inner join mc_period as pe on p.pe_code = pe.pe_code ";
                                selectQuery += $" where p.pro_code = '{pro_code}' ";

                                MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

                                using (MySqlDataReader reader2 = selectCommand.ExecuteReader())
                                {
                                    while (reader2.Read())
                                    {
                                        pe_day = reader2.GetInt32("pe_day");
                                    }
                                }
                                mysqlConnection.Clone();

                            }

                            string filePath = @"barcode_img\" + barcode + ".png"; // 확인할 파일 경로

                            if (!File.Exists(filePath)) // 파일이 없으면 생성
                            {
                                // 바코드 생성
                                Bitmap barcodeBitmap = GenerateBarcode(barcode);

                                // 생성된 바코드를 이미지 파일로 저장
                                barcodeBitmap.Save(@"barcode_img\" + barcode + ".png");

                                // 좌우 여백 제거
                                Bitmap trimmedBarcodeBitmap = TrimBarcodeImage(barcodeBitmap);

                                // 좌우 여백이 제거된 바코드를 이미지 파일로 저장
                                trimmedBarcodeBitmap.Save(@"barcode_img\" + barcode + ".png");
                            }


                            string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

                            if (!File.Exists(filePath2))
                            {
                                // 이력번호 코드 생성
                                Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                                prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                                trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                            }

                            string label_type = "1";

                            if (comboBox1.SelectedItem.ToString() == "무항")
                            {
                                label_type = "2";
                            }

                            await PrintLabelsAsync(barcode, label_type, prod_area); //재발행
                            checkBox1.Checked = false;

                            new_scale_conn();

                        }
                    }

                    sqlServerConnection.Close();
                }
            }
            else
            {
                System.Windows.Forms.MessageBox.Show("항목을 선택해주세요.", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void checkBox3_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox3.Checked)
            {
                checkBox4.Checked = false;
                checkBox5.Checked = false;
            }

        }

        private void checkBox4_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox4.Checked)
            {
                checkBox3.Checked = false;
                checkBox5.Checked = false;
            }
        }

        private void checkBox5_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox5.Checked)
            {
                checkBox3.Checked = false;
                checkBox4.Checked = false;
            }
        }

        private void textBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            // 입력된 키가 숫자가 아닌 경우에만 이벤트를 취소합니다.
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true; // 이벤트를 취소합니다.
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using (Form4 form4 = new Form4())
            {
                form4.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.

                form4.ShowDialog(); // Form4를 모달로 엽니다.

                // Form4가 닫힌 후에 Form4의 값을 가져옵니다.
                string serch_barcode = form4.serch_barcode;
                string serch_date = form4.serch_date;

                if (serch_barcode != "" && serch_date != "")
                {
                    list_view_set2(serch_date, serch_barcode);
                }
                // 가져온 값(textBoxValue)을 사용하여 Form1에서 필요한 작업을 수행합니다.
                // 예를 들어, 다른 컨트롤에 표시하거나 다른 처리를 수행할 수 있습니다.
            }
        }

        private void list_view_set2(string serch_date, string serch_barcode)
        {
            listView1.Items.Clear();

            using (MySqlConnection conn2 = new MySqlConnection(Connerp))
            {
                conn2.Open();

                DataSet ds = new DataSet();
                string sql = $"select a.prod_id, a.pro_code, b.pro_name, c.co_name, a.prod_weight, a.prod_inum, a.prod_dnum, a.prod_conversion, a.prod_hajaflag from mc_production AS a ";
                sql += $" INNER JOIN mc_product AS b ON a.pro_code = b.pro_code ";
                sql += $" INNER JOIN ba_company AS c ON a.co_code = c.co_code ";
                sql += $" WHERE a.prod_delflag = '0' and a.prod_date = '{serch_date}' and a.prod_barcode like '%{serch_barcode}%' ";

                MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);


                adpt.Fill(ds, "test1");

                for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    ListViewItem lvi = new ListViewItem();

                    lvi.Text = (i + 1).ToString();

                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_id"].ToString());


                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pro_code"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pro_name"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_name"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_weight"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_dnum"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_inum"].ToString());

                    if (os_type == "2" && ds.Tables[0].Rows[i]["prod_conversion"].ToString() == "3")
                    {
                        lvi.SubItems.Add("완료");

                    }

                    if (ds.Tables[0].Rows[i]["prod_hajaflag"].ToString() == "1")
                    {
                        lvi.BackColor = Color.Tomato;
                    }
                    else
                    {
                        lvi.BackColor = Color.White;

                    }

                    lvi.Tag = ds.Tables[0].Rows[i]["prod_hajaflag"].ToString();
                    listView1.Items.Add(lvi);
                    listView1.Font = new Font("굴림", 10, FontStyle.Regular);
                    listView1.Columns[3].TextAlign = HorizontalAlignment.Left;

                }

                conn2.Close();

                ImageList imgList = new ImageList();
                imgList.ImageSize = new Size(1, 40);
                listView1.SmallImageList = imgList;
                listView1.GridLines = true;


            }
        }

        private void textBox13_TextChanged(object sender, EventArgs e)
        {
            if (double.TryParse(textBox12.Text, out double number12))
            {
                // textBox13.Text를 double로 파싱
                if (double.TryParse(textBox13.Text, out double number13))
                {
                    // 계산 결과를 textBox14.Text에 출력
                    double sum_weight = number13 - number12;
                    textBox14.Text = sum_weight.ToString("0.00");  // 결과를 소수점 2자리까지 표시
                }

            }
        }

        private void button15_Click(object sender, EventArgs e)
        {
            textBox11.Text = "1";
        }

        private void button16_Click(object sender, EventArgs e)
        {
            textBox11.Text = "2";
        }

        private void button27_Click(object sender, EventArgs e)
        {
            textBox5.Visible = !textBox5.Visible;
            textBox5.Focus();
        }

    }
}
