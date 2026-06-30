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
using System.Management;
using System.Runtime.InteropServices;
using System.Collections;
using ZXing.Common;
using Org.BouncyCastle.Asn1.X509;



namespace label_program
{
    public partial class Form1 : Form
    {
        string Conn = ConnectionHelper.GetConnectionString("local");

        private Form2 form2Instance;

        private Form4 form4;

        private Form3 form3;
        private Form5 form5;
        private TextBox focusedTextBox;
        private Button clickedButton;
        static SerialPort _serialPort;
        static bool _continue = true;
        Button previousButton = null;
        string weight_type = "1";
        private Panel panel1;
        private List<Label> labels;
        string logFilePath = "log.txt"; // 로그 파일 경로

        string pro_button_type = "1";
        string prod_area = "";
        string pc_no = "";
        string bottle_count = "";
        string om_code = "";
        string os_no = "";
        double old_weight = 0.00;

        private System.Windows.Forms.Timer idleTimer;
        private System.Windows.Forms.Timer idleTimer2;
        string prod_id_set = "";

        string os_type = "";
        private static StringBuilder buffer = new StringBuilder();
        private System.Windows.Forms.ImageList dummyImageList;

        string end_check = "";

        private DateTime old_date;

        private Panel container3;
        private Panel panel2;

        private const int LVM_GETHEADER = 0x101F;
        private const int WM_SETFONT = 0x30;
        private const int HDM_LAYOUT = 0x1207;
        private PrintDocument printDocument = new PrintDocument();

        private DateTime lastScaleReceivedTime = DateTime.Now;
        private System.Windows.Forms.Timer scaleWatchTimer;
        private bool isReconnectingScale = false;

        public Form1()
        {

            this.AutoScaleMode = AutoScaleMode.None;


            InitializeComponent();
            InitializeDynamicButtons("0");
            WindowState = FormWindowState.Maximized;

            dummyImageList = new ImageList();
            dummyImageList.ImageSize = new System.Drawing.Size(1, 16);
            listView1.SmallImageList = dummyImageList;

            printDocument.DefaultPageSettings = new PageSettings();
            printDocument.PrinterSettings = new PrinterSettings();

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

            // ListView 설정
            listView1.OwnerDraw = true;

            listView1.View = View.Details;
            listView1.Columns.Add("NO", 37);
            listView1.Columns.Add("가공번호", 130);
            listView1.Columns.Add("품목", 58);
            listView1.Columns.Add("품목명", 200);
            listView1.Columns.Add("중량", 50);
            listView1.Columns.Add("농가명", 102);
            listView1.Columns.Add("품목번호", 80);
            listView1.Columns.Add("개체번호", 130);
            listView1.Columns.Add("비고", 47);

            for (int i = 0; i < 10; i++)
            {
                listView1.Items.Add(new ListViewItem(new[] { $"Item {i + 1} - 1", $"Item {i + 1} - 2", $"Item {i + 1} - 3" }));
            }

            listView1.DrawColumnHeader += ListView1_DrawColumnHeader;
            SetHeaderHeight(listView1, 80);

            listView1.DrawItem += ListView1_DrawItem;
            listView1.DrawSubItem += ListView1_DrawSubItem;
            
            listView1.ItemSelectionChanged += listView1_ItemSelectionChanged;
            //listView1.ColumnClick += new ColumnClickEventHandler(ListView1_ColumnClick);
            
            // DoubleClick 이벤트 핸들러 등록
            listView1.DoubleClick += ListView_DoubleClick;

            label21.Click += (sender, e) => Label_Click(sender, e, 0);
            label22.Click += (sender, e) => Label_Click(sender, e, 1);
            label23.Click += (sender, e) => Label_Click(sender, e, 2);
            label24.Click += (sender, e) => Label_Click(sender, e, 3);
            label25.Click += (sender, e) => Label_Click(sender, e, 5);
            label26.Click += (sender, e) => Label_Click(sender, e, 4);
            label27.Click += (sender, e) => Label_Click(sender, e, 6);
            label28.Click += (sender, e) => Label_Click(sender, e, 7);
            label29.Click += (sender, e) => Label_Click(sender, e, 8);

            label21.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 0);
            label22.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 1);
            label23.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 2);
            label24.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 3);
            label25.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 5);
            label26.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 4);
            label27.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 6);
            label28.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 7);
            label29.DoubleClick += (sender, e) => Label_DoubleClick(sender, e, 8);

            // Form3의 이벤트 핸들러 등록
            form3.ListViewItemClicked += Form3_ListViewItemClicked;

            dateTimePicker1.ValueChanged += dateTimePicker1_ValueChanged;
            textBox13.TextChanged += textBox13_TextChanged;

            InitializeNumericKeypad();

            textBox11.Enter += TextBox_Enter;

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
            idleTimer2.Interval = 180 * 1000; // 60초 (밀리초 단위)
            idleTimer2.Tick += IdleTimer_Tick2;

            scaleWatchTimer = new System.Windows.Forms.Timer();
            scaleWatchTimer.Interval = 500; // 0.5초마다 체크
            scaleWatchTimer.Tick += ScaleWatchTimer_Tick;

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

            checkBox6.Enabled = false;

            splitContainer1.Location = new Point(937, 0);
            splitContainer1.Width = 378;
            splitContainer1.Height = 923;

            splitContainer1.SplitterDistance = 250; // 왼쪽 패널의 너비를 200으로 설정

            splitContainer2.Location = new Point(0, 0);
            splitContainer2.Width = 935;
            splitContainer2.Height = 550;

            splitContainer2.SplitterDistance = 110; // 왼쪽 패널의 너비를 200으로 설정

            splitContainer3.Location = new Point(0, 560);
            splitContainer3.Width = 935;
            splitContainer3.Height = 400;

            splitContainer3.SplitterDistance = 80; // 왼쪽 패널의 너비를 200으로 설정

            listView1.Size = new Size(850, 280); // 너비: 300,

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
            int buttonHeight = 52;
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
            string com_name = "";

            using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
            {
                sqlServerConnection.Open();

                string query = "SELECT pc_no, part, com_type from main_setting";

                MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        pc_no = reader["pc_no"].ToString();
                        prod_area = Convert.ToString((int)reader["part"]);

                        if (reader["com_type"].ToString() == "2")
                        {
                            com_name = "주식회사";
                        }
                        else
                        {
                            com_name = "농업회사";
                        }
                    }
                }
                
                label3.Text = $"{com_name}\n{pc_no}번 PC";

                if (prod_area == "3")
                {
                    textBox3.Text = "㈜삼세";

                }
                else if (prod_area == "1")
                {
                    textBox3.Text = "㈜팜스토리 한냉";

                }
                textBox4.Text = "농업회사법인품";

                sqlServerConnection.Close();

            }

            //new_scale_conn();

            bottle_setting();

            idleTimer.Start();
            idleTimer2.Start();
            lastScaleReceivedTime = DateTime.Now;
            scaleWatchTimer.Start();

        }

        private void ListView1_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            e.DrawDefault = false; // 기본 그리기를 막음

            using (Font headerFont = new Font("굴림", 12, FontStyle.Bold))
            {
                Rectangle bounds = e.Bounds;

                // 헤더 배경 그리기
                e.Graphics.FillRectangle(Brushes.LightGray, bounds);
                e.Graphics.DrawRectangle(Pens.Black, bounds);

                // 첫 번째 줄 텍스트
                string[] headerTextLines = e.Header.Text.Split(new string[] { " - " }, StringSplitOptions.None);
                string headerTextLine1 = headerTextLines.Length > 0 ? headerTextLines[0] : string.Empty;
                string headerTextLine2 = headerTextLines.Length > 1 ? headerTextLines[1] : string.Empty;

                // 텍스트 측정
                Size textSize1 = TextRenderer.MeasureText(headerTextLine1, headerFont);
                Size textSize2 = TextRenderer.MeasureText(headerTextLine2, headerFont);

                // 첫 번째 줄 텍스트가 실제로 그려질 영역 계산
                Rectangle textBounds1 = new Rectangle(
                    bounds.Left + 2,
                    bounds.Top + 5, // 첫 번째 줄 위치
                    bounds.Width - 4,
                    textSize1.Height
                );

                // 두 번째 줄 텍스트가 실제로 그려질 영역 계산
                Rectangle textBounds2 = new Rectangle(
                    bounds.Left + 2,
                    bounds.Top + textSize1.Height + 5, // 두 번째 줄 위치
                    bounds.Width - 4,
                    textSize2.Height
                );

                // 텍스트 그리기
                TextRenderer.DrawText(e.Graphics, headerTextLine1, headerFont, textBounds1, Color.Black, TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(e.Graphics, headerTextLine2, headerFont, textBounds2, Color.Black, TextFormatFlags.HorizontalCenter);
            }
        }

        private void SetHeaderHeight(ListView listView, int height)
        {
            IntPtr headerHandle = SendMessage(listView.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
            if (headerHandle != IntPtr.Zero)
            {
                RECT rect = new RECT();
                SendMessage(headerHandle, HDM_LAYOUT, IntPtr.Zero, ref rect);

                rect.bottom = height;

                SendMessage(headerHandle, HDM_LAYOUT, IntPtr.Zero, ref rect);
                InvalidateRect(headerHandle, IntPtr.Zero, true);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        private void ListView1_DrawItem(object sender, DrawListViewItemEventArgs e)
        {
            e.DrawDefault = true;
        }

        private void ListView1_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            e.DrawDefault = true;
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

            try
            {
                WriteLog(logFilePath,
                    $"[{DateTime.Now}] 저울 포트 재연결 시도");

                if (_serialPort != null)
                {
                    try
                    {
                        _serialPort.DataReceived -= SerialPort_DataReceived;
                        _serialPort.ErrorReceived -= serialPort_ErrorReceived;

                        WriteLog(logFilePath,
                            $"[{DateTime.Now}] 이벤트 해제 완료");

                        if (_serialPort.IsOpen)
                        {
                            WriteLog(logFilePath,
                                $"[{DateTime.Now}] 기존 포트 닫기 시도");

                            _serialPort.Close();

                            WriteLog(logFilePath,
                                $"[{DateTime.Now}] 기존 포트 닫기 완료");
                        }

                        _serialPort.Dispose();
                        _serialPort = null;

                        WriteLog(logFilePath,
                            $"[{DateTime.Now}] 기존 포트 Dispose 완료");

                        Thread.Sleep(300);
                    }
                    catch (Exception ex)
                    {
                        WriteLog(logFilePath,
                            $"[{DateTime.Now}] 기존 포트 종료 실패 : {ex}");
                    }
                }

                _serialPort = new SerialPort();

                _serialPort.PortName = "COM1";
                _serialPort.BaudRate = 9600;
                _serialPort.DataBits = 8;
                _serialPort.Parity = Parity.None;
                _serialPort.StopBits = StopBits.One;
                _serialPort.Handshake = Handshake.None;

                _serialPort.DataReceived += SerialPort_DataReceived;
                _serialPort.ErrorReceived += serialPort_ErrorReceived;

                WriteLog(logFilePath,
                    $"[{DateTime.Now}] 포트 Open 시도 : {_serialPort.PortName}");

                _serialPort.Open();

                lastScaleReceivedTime = DateTime.Now;

                WriteLog(logFilePath,
                    $"[{DateTime.Now}] 포트 Open 성공");
            }
            catch (UnauthorizedAccessException ex)
            {
                textBox13.Text = "0.00";
                textBox14.Text = "0.00";

                WriteLog(logFilePath,
                    $"[{DateTime.Now}] 포트 권한 오류 : {ex.Message}");
            }
            catch (IOException ex)
            {
                textBox13.Text = "0.00";
                textBox14.Text = "0.00";

                WriteLog(logFilePath,
                    $"[{DateTime.Now}] IO 오류 : {ex.Message}");
            }
            catch (Exception ex)
            {
                textBox13.Text = "0.00";
                textBox14.Text = "0.00";

                WriteLog(logFilePath,
                    $"[{DateTime.Now}] 저울 연결 실패 : {ex}");
            }
        }


        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                DataReceivedHandler(this, sender, e);
            }
            catch (Exception ex)
            {
                Invoke((MethodInvoker)delegate
                {
                    textBox13.Text = "0.00";
                    textBox14.Text = "0.00";
                });

                WriteLog(logFilePath, $"[{DateTime.Now}] 저울 오류 1 : {ex}");
            }
        }

        public class ListViewItemComparer2 : IComparer
        {
            private int col; // 정렬할 열의 인덱스

            public ListViewItemComparer2()
            {
                col = 0; // 기본적으로 첫 번째 열을 기준으로 정렬
            }

            public ListViewItemComparer2(int column)
            {
                col = column; // 주어진 열을 기준으로 정렬
            }

            public int Compare(object x, object y)
            {
                // ListView의 ListViewItem으로 변환
                ListViewItem itemX = (ListViewItem)x;
                ListViewItem itemY = (ListViewItem)y;

                // 정렬할 열의 값을 가져와서 숫자로 변환하여 비교
                int valueX, valueY;
                if (!int.TryParse(itemX.SubItems[col].Text, out valueX))
                    return 0; // 숫자로 변환할 수 없으면 기본적으로 같은 것으로 간주

                if (!int.TryParse(itemY.SubItems[col].Text, out valueY))
                    return 0; // 숫자로 변환할 수 없으면 기본적으로 같은 것으로 간주

                // 숫자를 기준으로 오름차순으로 비교
                return valueX.CompareTo(valueY);
            }
        }

        private void list_view_set(string prod_inum, string prod_id)
        {
            /*
            if (weight_type != "2")
            {
                new_scale_conn();
            }
            */
            listView1.Items.Clear();

            listView1.ListViewItemSorter = new ListViewItemComparer2(0); // 첫 번째 열을 기준으로 정렬

            // 정렬 적용
            listView1.Sort();

            string om_date = dateTimePicker1.Value.ToString("yyyyMMdd");

            string DB_con = os_type == "2" ? ConnectionHelper.GetConnectionString("erp") : Conn;
            //string DB_con = ConnectionHelper.GetConnectionString("erp");

            using (MySqlConnection conn2 = new MySqlConnection(DB_con))
            {
                conn2.Open();

                DataSet ds = new DataSet();
                string sql = "select a.prod_id, a.pro_code, b.pro_name, c.co_name, a.prod_weight, a.prod_inum, a.prod_barcode, a.prod_conversion, a.prod_hajaflag " +
                             "from mc_production AS a " +
                             "INNER JOIN mc_product AS b ON a.pro_code = b.pro_code " +
                             "INNER JOIN ba_company AS c ON a.co_code = c.co_code " +
                             "WHERE a.prod_delflag = '0' ";
                
                if (os_type == "2" || os_type == "3")
                {
                    sql += "and (a.prod_conversion = '2' or a.prod_conversion = '3') and a.prod_conversion_date = @om_date and prod_inum = @prod_inum ";
                }
                else
                {
                    sql += "and (a.prod_conversion = '1') and a.prod_date = @om_date and prod_inum = @prod_inum and prod_iceflag = '0' ";
                }
                sql += "order by a.prod_id desc";

                MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);
                adpt.SelectCommand.Parameters.AddWithValue("@prod_inum", prod_inum);
                adpt.SelectCommand.Parameters.AddWithValue("@om_date", om_date);

                adpt.Fill(ds, "test1");

                for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    ListViewItem lvi = new ListViewItem((i + 1).ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_id"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pro_code"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pro_name"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_weight"].ToString());
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_name"].ToString());

                    string prod_barcode = ds.Tables[0].Rows[i]["prod_barcode"].ToString();

                    string result = prod_barcode.Substring(prod_barcode.Length - 5, 4);

                    lvi.SubItems.Add(result);

                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_inum"].ToString());

                    if (os_type == "2" && ds.Tables[0].Rows[i]["prod_conversion"].ToString() == "3")
                    {
                        lvi.SubItems.Add("완료");
                    }

                    lvi.Tag = ds.Tables[0].Rows[i]["prod_hajaflag"].ToString();

                    if (ds.Tables[0].Rows[i]["prod_hajaflag"].ToString() == "1")
                    {
                        lvi.BackColor = Color.Tomato;
                    }
                    else
                    {
                        lvi.BackColor = Color.White;
                    }

                    if (ds.Tables[0].Rows[i]["prod_id"].ToString() == prod_id || ds.Tables[0].Rows[i]["pro_code"].ToString() == prod_id)
                    {
                        lvi.EnsureVisible();

                        //lvi.Selected = true; // 항목 선택
                        lvi.BackColor = Color.LightBlue;


                    }

                    listView1.Items.Add(lvi);
                }

                conn2.Close();

                // ImageList를 사용하여 항목 높이 설정
                ImageList imgList = new ImageList();
                imgList.ImageSize = new Size(1, 40); // 원하는 높이로 설정
                listView1.SmallImageList = imgList;

                listView1.GridLines = true;
                listView1.Font = new Font("굴림", 10, FontStyle.Regular);
                listView1.Columns[3].TextAlign = HorizontalAlignment.Left;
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
            prod_id_set = "";
            string value1 = e.SelectedItem.SubItems[1].Text;//축종

            string value8 = e.SelectedItem.SubItems[8].Text;//축종
            string value9 = e.SelectedItem.SubItems[9].Text;//등급
            string value6 = e.SelectedItem.SubItems[6].Text;//업체코드
            string value7 = e.SelectedItem.SubItems[7].Text;//농가명
            string value3 = e.SelectedItem.SubItems[3].Text;//개체번호
            string value2 = e.SelectedItem.SubItems[2].Text;//최초생산일
            string value12 = e.SelectedItem.SubItems[12].Text;//도체번호
            string value13 = e.SelectedItem.SubItems[13].Text;//무항


            om_code = e.SelectedItem.SubItems[4].Text;//작업지시서1 번호
            os_no = e.SelectedItem.SubItems[5].Text;//sub 넘버

            Console.WriteLine("작업지시서 : "+om_code + " - " + os_no);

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
            else if (value1 == "임가공")
            {
                os_type = "4";
            }
            else
            {
                os_type = "1";
            }

            if (os_type == "2")
            {
                EventArgs args = new EventArgs();
                button6_Click(sender, args);

                weight_type = "2";
                textBox13.ReadOnly = false;
                textBox13.BackColor = Color.White;
                this.button10.BackColor = Color.YellowGreen;
                this.button9.BackColor = Color.Gainsboro;
                textBox13.Focus();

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

        private void InitializeDynamicButtons(string type)
        {

            if (type != "0")
            {

                using (MySqlConnection conn = new MySqlConnection(Conn))
                {
                    conn.Open();

                    DataSet ds = new DataSet();

                    string sql = "";
                    if (textBox17.Text == "" && (type == "1" || type == "2" || type == "3") && textBox2.Text != "가공품")
                    {

                        alert_box alert_box = new alert_box("작업지시서를 먼저 선택해 주세요.");
                        alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                        alert_box.ShowDialog();

                        return;
                    }
                    else
                    {
                        if (textBox2.Text == "재공품")
                        {
                            sql = $"SELECT p.* from mc_product AS p WHERE p.pro_flag = '1' AND pd_code = '05' AND p.md_code = '{textBox1.Tag}' ORDER BY p.prop_code ASC ";
                        }
                        else if(textBox2.Text == "가공품"){
                            sql = $"SELECT p.* from mc_product AS p WHERE p.pro_flag = '1' AND pd_code = '04' AND p.md_code = '{textBox1.Tag}' ORDER BY p.prop_code ASC ";
                        }
                        else
                        {
                            if (type == "1")
                            {
                                sql = $"SELECT p.* from mc_product AS p " +
                                    $" inner join mc_productpart AS pp ON p.prop_code = pp.prop_code " +
                                    $" WHERE p.pro_flag = '1' AND p.ad_code = '01' AND p.prop_code != '' AND p.pd_code = '01' AND pp.prop_flag = '1' " +
                                    $" AND p.md_code = '{textBox1.Tag}' AND p.pc_code = '{textBox2.Tag}' AND p.cu_code = '01' ORDER BY p.prop_code ASC ";
                            }
                            else if (type == "2")
                            {
                                sql = $"SELECT p.* from mc_product AS p " +
                                    $" inner join mc_productpart AS pp ON p.prop_code = pp.prop_code " +
                                    $" WHERE p.pro_flag = '1' AND p.ad_code = '01' AND p.prop_code != '' AND p.pd_code = '01' AND pp.prop_flag = '1' " +
                                    $" AND p.md_code = '{textBox1.Tag}' AND p.pc_code = '{textBox2.Tag}' AND p.cu_code = '02' ORDER BY p.prop_code ASC ";
                            }
                            else if (type == "3")
                            {
                                sql = $"SELECT p.* from mc_product AS p " +
                                    $" inner join mc_productpart AS pp ON p.prop_code = pp.prop_code " +
                                    $" WHERE p.pro_flag = '1' AND p.ad_code = '01' AND p.prop_code != '' AND p.pd_code = '02' AND pp.prop_flag = '1' " +
                                    $" AND p.md_code = '{textBox1.Tag}' AND p.pc_code = '{textBox2.Tag}' ORDER BY p.cu_code ASC, p.prop_code ASC ";
                            }
                            else if (type == "4")
                            {
                                sql = $"SELECT p.* from mc_product AS p " +
                                    $" inner join mc_productpart AS pp ON p.prop_code = pp.prop_code " +
                                    $" WHERE p.pro_flag = '1' AND p.ad_code = '01' AND pp.prop_flag = '1' " +
                                    $" AND p.prop_code in ('049', '092', '094', '038', '093') group by p.prop_code ORDER BY p.prop_code ASC ";
                            }
                        }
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

            Console.WriteLine("작업지시서 번호: " + om_code + " - " + os_no);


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
            //new_scale_conn();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            weight_type = "2";
            textBox13.ReadOnly = false;
            textBox13.BackColor = Color.White;
            this.button10.BackColor = Color.YellowGreen;
            this.button9.BackColor = Color.Gainsboro;
            textBox13.Focus();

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

            this.bottle_weight1.BackColor = Color.YellowGreen;
            this.bottle_weight2.BackColor = Color.Gainsboro;
            this.bottle_weight3.BackColor = Color.Gainsboro;
            this.bottle_weight4.BackColor = Color.Gainsboro;
            this.bottle_weight5.BackColor = Color.Gainsboro;
            this.bottle_weight6.BackColor = Color.Gainsboro;
            this.bottle_weight7.BackColor = Color.Gainsboro;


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

            this.bottle_weight1.BackColor = Color.Gainsboro;
            this.bottle_weight2.BackColor = Color.YellowGreen;
            this.bottle_weight3.BackColor = Color.Gainsboro;
            this.bottle_weight4.BackColor = Color.Gainsboro;
            this.bottle_weight5.BackColor = Color.Gainsboro;
            this.bottle_weight6.BackColor = Color.Gainsboro;
            this.bottle_weight7.BackColor = Color.Gainsboro;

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

            this.bottle_weight1.BackColor = Color.Gainsboro;
            this.bottle_weight2.BackColor = Color.Gainsboro;
            this.bottle_weight3.BackColor = Color.YellowGreen;
            this.bottle_weight4.BackColor = Color.Gainsboro;
            this.bottle_weight5.BackColor = Color.Gainsboro;
            this.bottle_weight6.BackColor = Color.Gainsboro;
            this.bottle_weight7.BackColor = Color.Gainsboro;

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
            this.bottle_weight1.BackColor = Color.Gainsboro;
            this.bottle_weight2.BackColor = Color.Gainsboro;
            this.bottle_weight3.BackColor = Color.Gainsboro;
            this.bottle_weight4.BackColor = Color.YellowGreen;
            this.bottle_weight5.BackColor = Color.Gainsboro;
            this.bottle_weight6.BackColor = Color.Gainsboro;
            this.bottle_weight7.BackColor = Color.Gainsboro;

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

            this.bottle_weight1.BackColor = Color.Gainsboro;
            this.bottle_weight2.BackColor = Color.Gainsboro;
            this.bottle_weight3.BackColor = Color.Gainsboro;
            this.bottle_weight4.BackColor = Color.Gainsboro;
            this.bottle_weight5.BackColor = Color.YellowGreen;
            this.bottle_weight6.BackColor = Color.Gainsboro;
            this.bottle_weight7.BackColor = Color.Gainsboro;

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

            this.bottle_weight1.BackColor = Color.Gainsboro;
            this.bottle_weight2.BackColor = Color.Gainsboro;
            this.bottle_weight3.BackColor = Color.Gainsboro;
            this.bottle_weight4.BackColor = Color.Gainsboro;
            this.bottle_weight5.BackColor = Color.Gainsboro;
            this.bottle_weight6.BackColor = Color.YellowGreen;
            this.bottle_weight7.BackColor = Color.Gainsboro;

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

            this.bottle_weight1.BackColor = Color.Gainsboro;
            this.bottle_weight2.BackColor = Color.Gainsboro;
            this.bottle_weight3.BackColor = Color.Gainsboro;
            this.bottle_weight4.BackColor = Color.Gainsboro;
            this.bottle_weight5.BackColor = Color.Gainsboro;
            this.bottle_weight6.BackColor = Color.Gainsboro;
            this.bottle_weight7.BackColor = Color.YellowGreen;

        }

        private void button33_Click(object sender, EventArgs e)
        {
            int scrollAmount = 5;

            if (listView1.Columns.Count > 0)
            {
                // 현재 스크롤 위치에서 일정 수치만큼 내리기
                int newTopIndex = Math.Max(0, listView1.TopItem.Index - scrollAmount);
                listView1.TopItem = listView1.Items[newTopIndex];
            }
        }

        private void button34_Click(object sender, EventArgs e)
        {

            int scrollAmount = 5;

            if (listView1.Columns.Count > 0)
            {
                // 현재 스크롤 위치에서 일정 수치만큼 내리기
                listView1.TopItem = listView1.Items[Math.Min(listView1.Items.Count - 1, listView1.TopItem.Index + scrollAmount)];
            }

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

            try
            {
                using (MySqlConnection mysqlConnection = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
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
                                    using (MySqlConnection mysqlConnection2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                                    using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                    {
                                        sqlServerConnection.Open();
                                        mysqlConnection2.Open();

                                        insertCommand.ExecuteNonQuery();

                                        string selectQuery2 = $" select om_code, os_no, md_code, pc_code, cc_name, os_num, os_coldweight, os_tailweight, os_weight, os_inum, os_dnum, os_division," +
                                            $" os_age, mm_no, fa_code, os_expiration_date, os_conversion, os_eco_type, os_meatcolor, os_texture FROM mc_ordersub where om_code = '{om_code}' ";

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
            catch (Exception ex)
            {
                // 로그를 작성할 내용
                string logMessage = $"[{DateTime.Now}] set_order 오류 : {ex} ";

                // 로그를 파일에 쓰기
                WriteLog(logFilePath, logMessage);
            }

        }

        private void listView1_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e) //리스트뷰 선택시 색상변경
        {

            if (e.IsSelected)
            {
                // 선택된 항목의 배경색 변경
                e.Item.BackColor = Color.LightBlue;

                //선택시 정중량으로 변경
                /*
                weight_type = "2";
                textBox13.ReadOnly = false;
                textBox13.BackColor = Color.White;
                this.button10.BackColor = Color.YellowGreen;
                this.button9.BackColor = Color.Gainsboro;
                */

                // 선택된 열의 2번째 칸(인덱스 1)의 값을 가져오기
                string prod_id = e.Item.SubItems[1].Text;

                prod_id_set = prod_id;

                using (MySqlConnection conn2 = new MySqlConnection(Conn))
                {
                    conn2.Open();

                    DataSet ds = new DataSet();
                    string sql = "select co_code, prod_dnum from mc_production where prod_id = '" + prod_id + "' ";
                    MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);


                    adpt.Fill(ds, "mc_production");

                    if (ds.Tables[0].Rows.Count > 0)
                    {

                        if (weight_type == "2") { 
                            textBox13.Text = e.Item.SubItems[4].Text;
                            textBox14.Text = e.Item.SubItems[4].Text;
                        }

                        textBox15.Text = ds.Tables[0].Rows[0]["co_code"].ToString();
                        textBox16.Text = e.Item.SubItems[5].Text;
                        textBox17.Text = e.Item.SubItems[7].Text;
                        textBox18.Text = ds.Tables[0].Rows[0]["prod_dnum"].ToString();

                        textBox9.Text = e.Item.SubItems[2].Text;
                        textBox10.Text = e.Item.SubItems[3].Text;


                    }
                    else
                    {
                        try
                        {
                            using (MySqlConnection conn3 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                            {
                                conn3.Open();

                                DataSet ds2 = new DataSet();
                                string sql2 = "select co_code, prod_dnum from mc_production where prod_id = '" + prod_id + "' ";
                                MySqlDataAdapter adpt2 = new MySqlDataAdapter(sql2, conn3);
                                adpt2.Fill(ds2, "mc_production");

                                if (ds2.Tables[0].Rows.Count > 0)
                                {
                                    if (weight_type == "2")
                                    {
                                        textBox13.Text = e.Item.SubItems[4].Text;
                                        textBox14.Text = e.Item.SubItems[4].Text;
                                    }

                                    textBox15.Text = ds2.Tables[0].Rows[0]["co_code"].ToString();
                                    textBox16.Text = e.Item.SubItems[5].Text;
                                    textBox17.Text = e.Item.SubItems[7].Text;
                                    textBox18.Text = ds2.Tables[0].Rows[0]["prod_dnum"].ToString();

                                    textBox9.Text = e.Item.SubItems[2].Text;
                                    textBox10.Text = e.Item.SubItems[3].Text;
                                }

                                conn3.Close();

                            }
                        }
                        catch (Exception ex)
                        {
                            // 로그를 작성할 내용
                            string logMessage = $"[{DateTime.Now}] listView1_ItemSelectionChanged오류 : {ex} ";

                            // 로그를 파일에 쓰기
                            WriteLog(logFilePath, logMessage);
                        }

                    }
                    if (weight_type == "2")
                    {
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

        private void ListView_DoubleClick(object sender, EventArgs e)
        {
            ListView lv = sender as ListView;

            string prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");


            if (lv.SelectedItems.Count > 0)
            {
                // 선택된 항목의 서브 항목이 충분히 있는지 확인합니다.
                if (lv.SelectedItems[0].SubItems.Count > 7)
                {
                    string selectedText = lv.SelectedItems[0].SubItems[7].Text;

                    // Form5 인스턴스를 생성하고 설정합니다.
                    Form5 form5 = new Form5(selectedText, prod_date);
                    form5.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    form5.Size = new Size(1220, 800); // 너비: 1220, 높이: 800
                    form5.Show();
                }
                else
                {
                    MessageBox.Show("선택된 항목에 충분한 서브 항목이 없습니다.");
                }
            }
        }

        private void button22_Click(object sender, EventArgs e) //삭제 버튼
        {
            if (end_check == "end")
            {
                alert_box alert_box = new alert_box("마감된 날짜의 제품은 삭제할 수 없습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen;
                alert_box.ShowDialog();
                return;
            }

            if (os_type == "2")
            {
                alert_box alert_box = new alert_box("냉동변환제품은 삭제할 수 없습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen;
                alert_box.ShowDialog();
                return;
            }

            if (!(listView1.SelectedItems.Count > 0 || prod_id_set != ""))
            {
                alert_box alert_box = new alert_box("삭제할 제품을 선택해 주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen;
                alert_box.ShowDialog();
                return;
            }

            string prod_id = "";

            if (listView1.SelectedItems.Count > 0)
            {
                ListViewItem selected = listView1.SelectedItems[0];
                prod_id = selected.SubItems[1].Text;
            }
            else
            {
                prod_id = prod_id_set;
            }

            string write_name = GlobalVariables.user_name;

            using (CustomMessageBoxForm customMessageBox = new CustomMessageBoxForm(prod_id + "를 삭제하시겠습니까?"))
            {
                customMessageBox.StartPosition = FormStartPosition.CenterScreen;
                DialogResult result = customMessageBox.ShowDialog();

                if (result != DialogResult.OK)
                    return;
            }

            bool erpSuccess = false;   // A 서버
            bool erpSuccess2 = false;  // B 서버
            string erpErrorMessage = "";
            string erpErrorMessage2 = "";

            // 1. A 서버 먼저 한 connection / 한 transaction 으로 처리
            try
            {
                using (MySqlConnection erpConn = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                {
                    erpConn.Open();

                    using (MySqlTransaction erpTran = erpConn.BeginTransaction())
                    {
                        try
                        {
                            string erp_query1 = @"
                            UPDATE mc_production
                               SET prod_delflag = '1'
                             WHERE prod_id = @prod_id";

                            using (MySqlCommand cmd1 = new MySqlCommand(erp_query1, erpConn, erpTran))
                            {
                                cmd1.Parameters.AddWithValue("@prod_id", prod_id);
                                cmd1.ExecuteNonQuery();
                            }

                            string erp_query2 = @"
                            UPDATE mc_productionstock
                               SET prod_rflag = '8'
                             WHERE prod_code = @prod_code";

                            using (MySqlCommand cmd2 = new MySqlCommand(erp_query2, erpConn, erpTran))
                            {
                                cmd2.Parameters.AddWithValue("@prod_code", prod_id);
                                cmd2.ExecuteNonQuery();
                            }

                            string erp_query3 = @"
                            INSERT INTO mc_productiondelete
                            SET prod_id = @prod_id,
                                write_name = @write_name,
                                write_date = NOW(),
                                server_transfer_fg = 'Y'";

                            using (MySqlCommand cmd3 = new MySqlCommand(erp_query3, erpConn, erpTran))
                            {
                                cmd3.Parameters.AddWithValue("@prod_id", prod_id);
                                cmd3.Parameters.AddWithValue("@write_name", write_name);
                                cmd3.ExecuteNonQuery();
                            }

                            erpTran.Commit();
                            erpSuccess = true;
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                erpTran.Rollback();
                            }
                            catch { }

                            erpSuccess = false;
                            erpErrorMessage = ex.ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                erpSuccess = false;
                erpErrorMessage = ex.ToString();
            }

            // 2. B 서버도 한 connection / 한 transaction 으로 처리
            try
            {
                using (MySqlConnection erpConn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp2")))
                {
                    erpConn2.Open();

                    using (MySqlTransaction erpTran2 = erpConn2.BeginTransaction())
                    {
                        try
                        {
                            string erp2_query1 = @"
                            UPDATE mc_production2
                               SET prod_delflag = '1'
                             WHERE prod_id = @prod_id";

                            using (MySqlCommand cmd1 = new MySqlCommand(erp2_query1, erpConn2, erpTran2))
                            {
                                cmd1.Parameters.AddWithValue("@prod_id", prod_id);
                                cmd1.ExecuteNonQuery();
                            }

                            string erp2_query2 = @"
                            UPDATE mc_productionstock2
                               SET prod_rflag = '8'
                             WHERE prod_code = @prod_code";

                            using (MySqlCommand cmd2 = new MySqlCommand(erp2_query2, erpConn2, erpTran2))
                            {
                                cmd2.Parameters.AddWithValue("@prod_code", prod_id);
                                cmd2.ExecuteNonQuery();
                            }

                            string erp2_query3 = @"
                            INSERT INTO mc_productiondelete
                            SET prod_id = @prod_id,
                                write_name = @write_name,
                                write_date = NOW(),
                                server_transfer_fg = 'Y'";

                            using (MySqlCommand cmd3 = new MySqlCommand(erp2_query3, erpConn2, erpTran2))
                            {
                                cmd3.Parameters.AddWithValue("@prod_id", prod_id);
                                cmd3.Parameters.AddWithValue("@write_name", write_name);
                                cmd3.ExecuteNonQuery();
                            }

                            erpTran2.Commit();
                            erpSuccess2 = true;
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                erpTran2.Rollback();
                            }
                            catch { }

                            erpSuccess2 = false;
                            erpErrorMessage2 = ex.ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                erpSuccess2 = false;
                erpErrorMessage2 = ex.ToString();
            }

            try
            {
                // 3. 로컬은 무조건 한 connection / 한 transaction 으로 처리
                //    A/B 서버 성공 여부에 따라 server_transfer_fg, server_transfer_fg2 저장
                using (MySqlConnection localConn = new MySqlConnection(Conn))
                {
                    localConn.Open();

                    using (MySqlTransaction localTran = localConn.BeginTransaction())
                    {
                        try
                        {
                            string local_query1 = @"
                            UPDATE mc_production
                               SET prod_delflag = '1'
                             WHERE prod_id = @prod_id";

                            using (MySqlCommand cmd1 = new MySqlCommand(local_query1, localConn, localTran))
                            {
                                cmd1.Parameters.AddWithValue("@prod_id", prod_id);
                                cmd1.ExecuteNonQuery();
                            }

                            string local_query2 = @"
                            UPDATE mc_productionstock
                               SET prod_rflag = '8'
                             WHERE prod_code = @prod_code";

                            using (MySqlCommand cmd2 = new MySqlCommand(local_query2, localConn, localTran))
                            {
                                cmd2.Parameters.AddWithValue("@prod_code", prod_id);
                                cmd2.ExecuteNonQuery();
                            }

                            string local_query3 = @"
                            INSERT INTO mc_productiondelete
                            SET prod_id = @prod_id,
                                write_name = @write_name,
                                write_date = NOW(),
                                server_transfer_fg = @server_transfer_fg,
                                server_transfer_fg2 = @server_transfer_fg2";

                            using (MySqlCommand cmd3 = new MySqlCommand(local_query3, localConn, localTran))
                            {
                                cmd3.Parameters.AddWithValue("@prod_id", prod_id);
                                cmd3.Parameters.AddWithValue("@write_name", write_name);
                                cmd3.Parameters.AddWithValue("@server_transfer_fg", erpSuccess ? "Y" : "N");
                                cmd3.Parameters.AddWithValue("@server_transfer_fg2", erpSuccess2 ? "Y" : "N");
                                cmd3.ExecuteNonQuery();
                            }

                            localTran.Commit();
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                localTran.Rollback();
                            }
                            catch { }

                            throw new Exception("로컬 삭제 처리 실패", ex);
                        }
                    }
                }

                // 4. A/B 둘 중 하나라도 실패했으면 로그 남기고 로컬에는 N으로 남겨둠
                if (!erpSuccess)
                {
                    string logMessage = $"[{DateTime.Now}] A서버 삭제 실패 / prod_id={prod_id} / {erpErrorMessage}";
                    WriteLog(logFilePath, logMessage);
                }

                if (!erpSuccess2)
                {
                    string logMessage = $"[{DateTime.Now}] B서버 삭제 실패 / prod_id={prod_id} / {erpErrorMessage2}";
                    WriteLog(logFilePath, logMessage);
                }

            }
            catch (Exception ex)
            {
                string logMessage = $"[{DateTime.Now}] 삭제버튼 오류 / prod_id={prod_id} / {ex}";
                WriteLog(logFilePath, logMessage);

                alert_box alert_box = new alert_box("삭제 처리 중 오류가 발생했습니다.");
                alert_box.StartPosition = FormStartPosition.CenterScreen;
                alert_box.ShowDialog();

                return;
            }

            weight_type = "1";
            textBox13.ReadOnly = true;
            textBox13.BackColor = Color.White;
            this.button9.BackColor = Color.YellowGreen;
            this.button10.BackColor = Color.Gainsboro;

            list_view_set(textBox17.Text, prod_id);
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
                prod_conversion_date = om_date2;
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
                else if (double.Parse(textBox14.Text) < 0.1)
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

            try
            {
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
                    mysqlConnection.Close();

                }
            }
            catch (Exception ex)
            {
                // 로그를 작성할 내용
                string logMessage = $"[{DateTime.Now}] 제품 기초정보 오류 : {ex} ";

                // 로그를 파일에 쓰기
                WriteLog(logFilePath, logMessage);
            }

            DateTime newperiod = period.AddDays(pe_day-1);
            string prod_period = newperiod.ToString("yyyyMMdd");

            if (listView1.SelectedItems.Count > 0 && os_type == "2")
            { //선택된 제품이 있을경우 (냉동변환)

                ListViewItem selected = listView1.SelectedItems[0];
                // 첫 번째 서브 아이템 (인덱스 0부터 시작)
                string prod_id = selected.SubItems[1].Text;

                try
                {
                    using (MySqlConnection sqlServerConnection = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                    {
                        sqlServerConnection.Open();

                        string query = $"SELECT prod_barcode from mc_production where prod_id = '{prod_id}' ";

                        MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.Read()) // 데이터가 있는지 확인
                            {
                                barcode = reader["prod_barcode"].ToString();

                                bool erpSuccess = false;   // A 서버
                                bool erpSuccess2 = false;  // B 서버
                                string erpErrorMessage = "";
                                string erpErrorMessage2 = "";

                                // 1. A 서버 처리
                                try
                                {
                                    using (MySqlConnection erpConn = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                                    {
                                        erpConn.Open();

                                        using (MySqlTransaction erpTran = erpConn.BeginTransaction())
                                        {
                                            try
                                            {
                                                string erp_query1 = @"
                                                UPDATE mc_production SET
                                                    pro_code = @pro_code,
                                                    prod_conversion = '3',
                                                    prod_iceflag = '1',
                                                    prod_period = @prod_period
                                                WHERE prod_id = @prod_id";

                                                using (MySqlCommand command1 = new MySqlCommand(erp_query1, erpConn, erpTran))
                                                {
                                                    command1.Parameters.AddWithValue("@pro_code", textBox9.Text);
                                                    command1.Parameters.AddWithValue("@prod_period", prod_period);
                                                    command1.Parameters.AddWithValue("@prod_id", prod_id);
                                                    command1.ExecuteNonQuery();
                                                }

                                                string erp_query2 = @"
                                                UPDATE mc_productionstock SET
                                                    pro_code = @pro_code
                                                WHERE prod_code = @prod_code";

                                                using (MySqlCommand command2 = new MySqlCommand(erp_query2, erpConn, erpTran))
                                                {
                                                    command2.Parameters.AddWithValue("@pro_code", textBox9.Text);
                                                    command2.Parameters.AddWithValue("@prod_code", prod_id);
                                                    command2.ExecuteNonQuery();
                                                }

                                                string erp_query3 = @"
                                                INSERT INTO mc_production_conversion SET
                                                    mpc_flag = '3',
                                                    prod_id = @prod_id,
                                                    prod_area = @prod_area,
                                                    prod_barcode = @prod_barcode,
                                                    prod_iceflag = '1',
                                                    prod_conversion_date = @prod_conversion_date,
                                                    write_date = NOW()";

                                                using (MySqlCommand command3 = new MySqlCommand(erp_query3, erpConn, erpTran))
                                                {
                                                    command3.Parameters.AddWithValue("@prod_id", prod_id);
                                                    command3.Parameters.AddWithValue("@prod_area", prod_area);
                                                    command3.Parameters.AddWithValue("@prod_barcode", barcode);
                                                    command3.Parameters.AddWithValue("@prod_conversion_date", om_date2);
                                                    command3.ExecuteNonQuery();
                                                }

                                                erpTran.Commit();
                                                erpSuccess = true;
                                            }
                                            catch (Exception ex)
                                            {
                                                try
                                                {
                                                    erpTran.Rollback();
                                                }
                                                catch { }

                                                erpSuccess = false;
                                                erpErrorMessage = ex.ToString();
                                            }
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    erpSuccess = false;
                                    erpErrorMessage = ex.ToString();
                                }

                                // 2. B 서버 처리
                                try
                                {
                                    using (MySqlConnection erpConn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp2")))
                                    {
                                        erpConn2.Open();

                                        using (MySqlTransaction erpTran2 = erpConn2.BeginTransaction())
                                        {
                                            try
                                            {
                                                string erp2_query1 = @"
                                                UPDATE mc_production2 SET
                                                    pro_code = @pro_code,
                                                    prod_conversion = '3',
                                                    prod_iceflag = '1',
                                                    prod_period = @prod_period
                                                WHERE prod_id = @prod_id";

                                                using (MySqlCommand command1 = new MySqlCommand(erp2_query1, erpConn2, erpTran2))
                                                {
                                                    command1.Parameters.AddWithValue("@pro_code", textBox9.Text);
                                                    command1.Parameters.AddWithValue("@prod_period", prod_period);
                                                    command1.Parameters.AddWithValue("@prod_id", prod_id);
                                                    command1.ExecuteNonQuery();
                                                }

                                                string erp2_query2 = @"
                                                UPDATE mc_productionstock2 SET
                                                    pro_code = @pro_code
                                                WHERE prod_code = @prod_code";

                                                using (MySqlCommand command2 = new MySqlCommand(erp2_query2, erpConn2, erpTran2))
                                                {
                                                    command2.Parameters.AddWithValue("@pro_code", textBox9.Text);
                                                    command2.Parameters.AddWithValue("@prod_code", prod_id);
                                                    command2.ExecuteNonQuery();
                                                }

                                                string erp2_query3 = @"
                                                INSERT INTO mc_production_conversion SET
                                                    mpc_flag = '3',
                                                    prod_id = @prod_id,
                                                    prod_area = @prod_area,
                                                    prod_barcode = @prod_barcode,
                                                    prod_iceflag = '1',
                                                    prod_conversion_date = @prod_conversion_date,
                                                    write_date = NOW()";

                                                using (MySqlCommand command3 = new MySqlCommand(erp2_query3, erpConn2, erpTran2))
                                                {
                                                    command3.Parameters.AddWithValue("@prod_id", prod_id);
                                                    command3.Parameters.AddWithValue("@prod_area", prod_area);
                                                    command3.Parameters.AddWithValue("@prod_barcode", barcode);
                                                    command3.Parameters.AddWithValue("@prod_conversion_date", om_date2);
                                                    command3.ExecuteNonQuery();
                                                }

                                                erpTran2.Commit();
                                                erpSuccess2 = true;
                                            }
                                            catch (Exception ex)
                                            {
                                                try
                                                {
                                                    erpTran2.Rollback();
                                                }
                                                catch { }

                                                erpSuccess2 = false;
                                                erpErrorMessage2 = ex.ToString();
                                            }
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    erpSuccess2 = false;
                                    erpErrorMessage2 = ex.ToString();
                                }

                                // 3. 실패 로그만 남김
                                if (!erpSuccess)
                                {
                                    string logMessage = $"[{DateTime.Now}] A 서버 변환 실패 / prod_id={prod_id} / {erpErrorMessage}";
                                    WriteLog(logFilePath, logMessage);
                                }

                                if (!erpSuccess2)
                                {
                                    string logMessage = $"[{DateTime.Now}] B 서버 변환 실패 / prod_id={prod_id} / {erpErrorMessage2}";
                                    WriteLog(logFilePath, logMessage);
                                }

                                // 4. 둘 중 하나라도 실패하면 안내만 표시
                                if (!erpSuccess || !erpSuccess2)
                                {
                                    alert_box alert_box = new alert_box("서버 반영 중 일부가 실패했습니다. 필요하면 다시 실행해 주세요.");
                                    alert_box.StartPosition = FormStartPosition.CenterScreen;
                                    alert_box.ShowDialog();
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

                                    // 바코드 생성
                                    Bitmap barcodeBitmap_length = GenerateBarcode_length(barcode);

                                    // 생성된 바코드를 이미지 파일로 저장
                                    barcodeBitmap_length.Save(@"barcode_img\" + barcode + "_length.png");

                                    // 좌우 여백 제거
                                    Bitmap trimmedBarcodeBitmap_length = TrimBarcodeImage(barcodeBitmap_length);

                                    // 좌우 여백이 제거된 바코드를 이미지 파일로 저장
                                    trimmedBarcodeBitmap_length.Save(@"barcode_img\" + barcode + "_length.png");
                                }


                                string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

                                if (prod_inum != "")
                                {
                                    if (!File.Exists(filePath2))
                                    {
                                        // 이력번호 코드 생성
                                        Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                                        prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                        Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                                        trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                    }
                                }
                                string label_type = "1";

                                if (comboBox1.SelectedItem.ToString() == "무항")
                                {
                                    label_type = "2";
                                }

                                await PrintLabelsAsync(barcode, label_type, prod_area, "conversion"); //냉동변환 제품변환 프린터
                                checkBox1.Checked = false;
                                /*
                                weight_type = "1";
                                textBox13.ReadOnly = true;
                                textBox13.BackColor = Color.White;
                                this.button9.BackColor = Color.YellowGreen;
                                this.button10.BackColor = Color.Gainsboro;
                                */
                                list_view_set(prod_inum, prod_id);
                            }
                        }

                        sqlServerConnection.Close();
                    }

                }
                catch (Exception ex)
                {
                    // 로그를 작성할 내용
                    string logMessage = $"[{DateTime.Now}] 냉동변환 오류 : {ex} ";

                    // 로그를 파일에 쓰기
                    WriteLog(logFilePath, logMessage);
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
                try
                {
                    if (int.TryParse(prod_qty, out int prodQtyInt) && int.TryParse(prop_qty, out int propQtyInt))
                    {
                        if (prodQtyInt >= propQtyInt && prodQtyInt != 0 && propQtyInt != 0)
                        {
                            alert_box alert_box = new alert_box("생산 수량을 초과했습니다.");
                            alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                            alert_box.ShowDialog();

                            string logMessage = $"[{DateTime.Now}] error : 수량 초과 오류";
                            // 로그를 파일에 쓰기
                            WriteLog(logFilePath, logMessage);

                            return;
                        }
                        Console.WriteLine(prodQtyInt + " > " + propQtyInt);

                    }
                    else
                    {
                        string logMessage = $"[{DateTime.Now}] error : 수량 카운트 오류";
                        // 로그를 파일에 쓰기
                        WriteLog(logFilePath, logMessage);
                        return;

                    }
                }
                catch (Exception ex)
                {
                    // 로그를 작성할 내용
                    string logMessage = $"[{DateTime.Now}] 수량카운트 오류 : {ex.Message}";

                    // 로그를 파일에 쓰기
                    WriteLog(logFilePath, logMessage);
                    return;
                }

                if (textBox2.Text == "재공품")
                {
                    try
                    {
                        using (MySqlConnection productConnection = new MySqlConnection(Conn))
                        {

                            productConnection.Open();

                            string selectQuery = $" SELECT om.bu_code, om.fa_code, os.cc_name, os.os_age, os.mm_no, om.co_scode, om.om_method FROM mc_ordermain AS om ";
                            selectQuery += $" INNER JOIN mc_ordersub AS os ON om.om_code = os.om_code  ";
                            selectQuery += $" WHERE om.om_code = '{om_code}' AND os.os_no = '{os_no}' ";

                            MySqlCommand productCommand = new MySqlCommand(selectQuery, productConnection);


                            using (MySqlDataReader pro_row = productCommand.ExecuteReader())
                            {
                                if (pro_row.HasRows)
                                {
                                    while (pro_row.Read())
                                    {
                                        bu_code = pro_row.GetString("bu_code");
                                        fa_code = pro_row.GetString("fa_code");
                                        cc_name = pro_row.GetString("cc_name");

                                        if (pro_row.GetString("os_age") is null)
                                        {
                                            os_age = "0";
                                        }
                                        else
                                        {
                                            os_age = pro_row.GetString("os_age");
                                        }

                                        mm_no = pro_row.GetString("mm_no");
                                        co_scode = pro_row.GetString("co_scode");
                                    }
                                }
                            }

                            productConnection.Close();

                        }
                    }
                    catch (Exception ex)
                    {

                        // 로그를 작성할 내용
                        string logMessage = $"[{DateTime.Now}] DB 연결오류 : {ex.Message}";

                        // 로그를 파일에 쓰기
                        WriteLog(logFilePath, logMessage);
                        return;

                    }
                }
                else{ 

                    try
                    {
                        using (MySqlConnection productConnection = new MySqlConnection(Conn))
                        {

                            productConnection.Open();

                            string selectQuery = $" SELECT om.bu_code, om.fa_code, os.cc_name, os.os_age, os.mm_no, om.co_scode, psn.sn_number, om.om_method FROM mc_ordermain AS om ";
                            selectQuery += $" INNER JOIN mc_ordersub AS os ON om.om_code = os.om_code  ";
                            selectQuery += $" INNER JOIN mc_productserialnumbersub AS psn ON os.mm_no = psn.mm_no and om.fa_code = psn.fa_code AND psn.pro_code = '{pro_code}' ";
                            selectQuery += $" WHERE om.om_code = '{om_code}' AND os.os_no = '{os_no}' ";

                            MySqlCommand productCommand = new MySqlCommand(selectQuery, productConnection);


                            using (MySqlDataReader pro_row = productCommand.ExecuteReader())
                            {
                                if (pro_row.HasRows)
                                {
                                    while (pro_row.Read())
                                    {
                                        bu_code = pro_row.GetString("bu_code");
                                        fa_code = pro_row.GetString("fa_code");
                                        cc_name = pro_row.GetString("cc_name");

                                        if (pro_row.GetString("os_age") is null)
                                        {
                                            os_age = "0";
                                        }
                                        else
                                        {
                                            os_age = pro_row.GetString("os_age");
                                        }

                                        mm_no = pro_row.GetString("mm_no");
                                        co_scode = pro_row.GetString("co_scode");
                                        sn_number = pro_row.GetString("sn_number");
                                    }
                                }
                                else
                                {
                                    alert_box alert_box = new alert_box("지시서: " + om_code + "-" + os_no + " 제품: " + pro_code + " 품목 보고번호가 없습니다.");
                                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                                    alert_box.ShowDialog();

                                    string check_cnt1 = "";
                                    string check_cnt2 = "";

                                    using (MySqlConnection checkcon = new MySqlConnection(Conn))
                                    {
                                        checkcon.Open();

                                        string checksql = $" SELECT count(*) as cnt FROM mc_ordermain AS om ";
                                        checksql += $" INNER JOIN mc_ordersub AS os ON om.om_code = os.om_code  ";
                                        checksql += $" WHERE om.om_code = '{om_code}' AND os.os_no = '{os_no}' ";

                                        MySqlCommand checkCommand = new MySqlCommand(checksql, checkcon);


                                        using (MySqlDataReader check_row = checkCommand.ExecuteReader())
                                        {
                                            while (check_row.Read())
                                            {
                                                check_cnt1 = check_row.GetString("cnt");
                                            }
                                        }
                                    }

                                    using (MySqlConnection checkcon2 = new MySqlConnection(Conn))
                                    {
                                        checkcon2.Open();

                                        string checksql2 = $" SELECT count(*) as cnt FROM mc_productserialnumbersub ";
                                        checksql2 += $" WHERE pro_code = '{pro_code}'  ";

                                        MySqlCommand checkCommand2 = new MySqlCommand(checksql2, checkcon2);

                                        using (MySqlDataReader check_row2 = checkCommand2.ExecuteReader())
                                        {
                                            while (check_row2.Read())
                                            {
                                                check_cnt2 = check_row2.GetString("cnt");
                                            }
                                        }
                                    }

                                    // 로그를 작성할 내용
                                    string logMessage = $"[{DateTime.Now}] 품목 보고번호 오류 : {selectQuery} cnt1 : {check_cnt1} cnt2 : {check_cnt2}";

                                    // 로그를 파일에 쓰기
                                    WriteLog(logFilePath, logMessage);

                                    return;
                                }
                            }

                            productConnection.Close();

                        }
                    }
                    catch (Exception ex)
                    {

                        // 로그를 작성할 내용
                        string logMessage = $"[{DateTime.Now}] 품목 보고번호 DB 연결오류 : {ex.Message}";

                        // 로그를 파일에 쓰기
                        WriteLog(logFilePath, logMessage);
                        return;

                    }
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

                    if (old_weight == prod_weight && weight_type == "1")
                    {
                        alert_box alert_box = new alert_box("이전 중량과 같습니다. 확인해 주십시오.");
                        alert_box.StartPosition = FormStartPosition.CenterScreen;
                        alert_box.ShowDialog();
                    }

                    old_weight = prod_weight;

                    // 문자열로 변환하고 4자리로 패딩합니다.
                    string prod_weight2 = weight_result.ToString("D4") + "0";

                    // prod_punitcost와 prod_weight를 곱해서 prod_pcost를 계산합니다.
                    double prod_punitcost_num = Convert.ToDouble(prod_punitcost);
                    double prod_weight_num = Convert.ToDouble(prod_weight);
                    double prod_pcost_num = prod_punitcost_num * prod_weight_num;

                    // prod_pcost_num을 문자열로 변환합니다.
                    prod_pcost = prod_pcost_num.ToString();

                    // 바코드로 변환할 숫자 데이터
                    //barcode = pc_no + "0" + om_date + co_code2 + pro_code + prod_weight2 + prod_num + "0";

                    if(GlobalVariables.com_type == "2"){
                        barcode = pc_no + "0" + om_date + co_code2 + pro_code + prod_weight2 + prod_num + "1";
                    }
                    else
                    {
                        barcode = pc_no + "0" + om_date + co_code2 + pro_code + prod_weight2 + prod_num + "0";
                    }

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

                    prod_id_set = prod_id;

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

                        bool erpSuccess = false;   // A 서버
                        bool erpSuccess2 = false;  // B 서버
                        string erpErrorMessage = "";
                        string erpErrorMessage2 = "";

                        // 1. A 서버 등록
                        try
                        {
                            using (MySqlConnection erpConn = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                            {
                                erpConn.Open();

                                using (MySqlTransaction erpTran = erpConn.BeginTransaction())
                                {
                                    try
                                    {
                                        string erp_query1 = @"
                                        INSERT INTO mc_production SET
                                            prod_id = @prod_id,
                                            prod_date = @prod_date,
                                            prod_time = @prod_time,
                                            prod_cate = @prod_cate,
                                            co_code = @co_code,
                                            pro_code = @pro_code,
                                            prod_barcode = @prod_barcode,
                                            prod_qty = '1',
                                            prod_weight = @prod_weight,
                                            prod_inum = @prod_inum,
                                            prod_punitcost = @prod_punitcost,
                                            prod_pcost = @prod_pcost,
                                            prod_scost = @prod_scost,
                                            prod_period = @prod_period,
                                            prod_totlabelflag = '0',
                                            prod_labelname = @prod_labelname,
                                            prod_delflag = '0',
                                            prod_dnum = @prod_dnum,
                                            bu_code = @bu_code,
                                            fa_code = @fa_code,
                                            prod_iceflag = @prod_iceflag,
                                            prod_hajaflag = @prod_hajaflag,
                                            prod_hajaprice = '0',
                                            prod_dunitcost = '0',
                                            prod_minuscost = '0',
                                            prod_weightclass = @prod_weightclass,
                                            co_code2 = @co_code2,
                                            order_mid = @order_mid,
                                            order_sid = @order_sid,
                                            prod_age = @prod_age,
                                            prod_cc_name = @prod_cc_name,
                                            mm_no = @mm_no,
                                            pro_label_code = @pro_label_code,
                                            prod_area = @prod_area,
                                            prod_warehouse = @prod_warehouse,
                                            prod_conversion = @prod_conversion,
                                            prod_conversion_date = @prod_conversion_date,
                                            prod_landr = @prod_landr,
                                            prod_expiration_date = @prod_expiration_date";

                                        using (MySqlCommand cmd1 = new MySqlCommand(erp_query1, erpConn, erpTran))
                                        {
                                            cmd1.Parameters.AddWithValue("@prod_id", prod_id);
                                            cmd1.Parameters.AddWithValue("@prod_date", om_date2);
                                            cmd1.Parameters.AddWithValue("@prod_time", prod_time);
                                            cmd1.Parameters.AddWithValue("@prod_cate", prod_cate);
                                            cmd1.Parameters.AddWithValue("@co_code", co_code);
                                            cmd1.Parameters.AddWithValue("@pro_code", pro_code);
                                            cmd1.Parameters.AddWithValue("@prod_barcode", barcode);
                                            cmd1.Parameters.AddWithValue("@prod_weight", prod_weight);
                                            cmd1.Parameters.AddWithValue("@prod_inum", prod_inum);
                                            cmd1.Parameters.AddWithValue("@prod_punitcost", prod_punitcost);
                                            cmd1.Parameters.AddWithValue("@prod_pcost", prod_pcost);
                                            cmd1.Parameters.AddWithValue("@prod_scost", prod_scost);
                                            cmd1.Parameters.AddWithValue("@prod_period", prod_period);
                                            cmd1.Parameters.AddWithValue("@prod_labelname", prod_labelname);
                                            cmd1.Parameters.AddWithValue("@prod_dnum", prod_dnum);
                                            cmd1.Parameters.AddWithValue("@bu_code", bu_code);
                                            cmd1.Parameters.AddWithValue("@fa_code", fa_code);
                                            cmd1.Parameters.AddWithValue("@prod_iceflag", prod_iceflag);
                                            cmd1.Parameters.AddWithValue("@prod_hajaflag", prod_hajaflag);
                                            cmd1.Parameters.AddWithValue("@prod_weightclass", cc_name);
                                            cmd1.Parameters.AddWithValue("@co_code2", co_scode);
                                            cmd1.Parameters.AddWithValue("@order_mid", om_code);
                                            cmd1.Parameters.AddWithValue("@order_sid", os_no);
                                            cmd1.Parameters.AddWithValue("@prod_age", os_age);
                                            cmd1.Parameters.AddWithValue("@prod_cc_name", cc_name);
                                            cmd1.Parameters.AddWithValue("@mm_no", mm_no);
                                            cmd1.Parameters.AddWithValue("@pro_label_code", sn_number);
                                            cmd1.Parameters.AddWithValue("@prod_area", prod_area);
                                            cmd1.Parameters.AddWithValue("@prod_warehouse", prod_area);
                                            cmd1.Parameters.AddWithValue("@prod_conversion", prod_conversion);
                                            cmd1.Parameters.AddWithValue("@prod_conversion_date", prod_conversion_date);
                                            cmd1.Parameters.AddWithValue("@prod_landr", prod_landr);
                                            cmd1.Parameters.AddWithValue("@prod_expiration_date", expiration_date);
                                            cmd1.ExecuteNonQuery();
                                        }

                                        string erp_query2 = @"
                                        INSERT INTO mc_productionstock SET
                                            prod_code = @prod_code,
                                            pro_code = @pro_code,
                                            pro_barcode = @pro_barcode,
                                            prod_totlabel = '0',
                                            prod_totdetaillabel = '0',
                                            prod_rflag = '0',
                                            prod_rdate = '',
                                            prod_bdate = '',
                                            prod_sdate = '',
                                            prod_weight = @prod_weight,
                                            co_code = @co_code,
                                            mm_no = @mm_no,
                                            fa_code = @fa_code,
                                            pro_label_code = @pro_label_code,
                                            prod_area = @prod_area,
                                            prod_warehouse = @prod_warehouse";

                                        using (MySqlCommand cmd2 = new MySqlCommand(erp_query2, erpConn, erpTran))
                                        {
                                            cmd2.Parameters.AddWithValue("@prod_code", prod_id);
                                            cmd2.Parameters.AddWithValue("@pro_code", pro_code);
                                            cmd2.Parameters.AddWithValue("@pro_barcode", barcode);
                                            cmd2.Parameters.AddWithValue("@prod_weight", prod_weight);
                                            cmd2.Parameters.AddWithValue("@co_code", co_code);
                                            cmd2.Parameters.AddWithValue("@mm_no", mm_no);
                                            cmd2.Parameters.AddWithValue("@fa_code", fa_code);
                                            cmd2.Parameters.AddWithValue("@pro_label_code", sn_number);
                                            cmd2.Parameters.AddWithValue("@prod_area", prod_area);
                                            cmd2.Parameters.AddWithValue("@prod_warehouse", prod_area);
                                            cmd2.ExecuteNonQuery();
                                        }

                                        erpTran.Commit();
                                        erpSuccess = true;
                                    }
                                    catch (Exception ex)
                                    {
                                        try
                                        {
                                            erpTran.Rollback();
                                        }
                                        catch { }

                                        erpSuccess = false;
                                        erpErrorMessage = ex.ToString();
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            erpSuccess = false;
                            erpErrorMessage = ex.ToString();
                        }

                        // 2. B 서버 등록
                        try
                        {
                            using (MySqlConnection erpConn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp2")))
                            {
                                erpConn2.Open();

                                using (MySqlTransaction erpTran2 = erpConn2.BeginTransaction())
                                {
                                    try
                                    {
                                        string erp2_query1 = @"
                                        INSERT INTO mc_production2 SET
                                            prod_id = @prod_id,
                                            prod_date = @prod_date,
                                            prod_time = @prod_time,
                                            prod_cate = @prod_cate,
                                            co_code = @co_code,
                                            pro_code = @pro_code,
                                            prod_barcode = @prod_barcode,
                                            prod_qty = '1',
                                            prod_weight = @prod_weight,
                                            prod_inum = @prod_inum,
                                            prod_punitcost = @prod_punitcost,
                                            prod_pcost = @prod_pcost,
                                            prod_scost = @prod_scost,
                                            prod_period = @prod_period,
                                            prod_totlabelflag = '0',
                                            prod_labelname = @prod_labelname,
                                            prod_delflag = '0',
                                            prod_dnum = @prod_dnum,
                                            bu_code = @bu_code,
                                            fa_code = @fa_code,
                                            prod_iceflag = @prod_iceflag,
                                            prod_hajaflag = @prod_hajaflag,
                                            prod_hajaprice = '0',
                                            prod_dunitcost = '0',
                                            prod_minuscost = '0',
                                            prod_weightclass = @prod_weightclass,
                                            co_code2 = @co_code2,
                                            order_mid = @order_mid,
                                            order_sid = @order_sid,
                                            prod_age = @prod_age,
                                            prod_cc_name = @prod_cc_name,
                                            mm_no = @mm_no,
                                            pro_label_code = @pro_label_code,
                                            prod_area = @prod_area,
                                            prod_warehouse = @prod_warehouse,
                                            prod_conversion = @prod_conversion,
                                            prod_conversion_date = @prod_conversion_date,
                                            prod_landr = @prod_landr,
                                            prod_expiration_date = @prod_expiration_date";

                                        using (MySqlCommand cmd1 = new MySqlCommand(erp2_query1, erpConn2, erpTran2))
                                        {
                                            cmd1.Parameters.AddWithValue("@prod_id", prod_id);
                                            cmd1.Parameters.AddWithValue("@prod_date", om_date2);
                                            cmd1.Parameters.AddWithValue("@prod_time", prod_time);
                                            cmd1.Parameters.AddWithValue("@prod_cate", prod_cate);
                                            cmd1.Parameters.AddWithValue("@co_code", co_code);
                                            cmd1.Parameters.AddWithValue("@pro_code", pro_code);
                                            cmd1.Parameters.AddWithValue("@prod_barcode", barcode);
                                            cmd1.Parameters.AddWithValue("@prod_weight", prod_weight);
                                            cmd1.Parameters.AddWithValue("@prod_inum", prod_inum);
                                            cmd1.Parameters.AddWithValue("@prod_punitcost", prod_punitcost);
                                            cmd1.Parameters.AddWithValue("@prod_pcost", prod_pcost);
                                            cmd1.Parameters.AddWithValue("@prod_scost", prod_scost);
                                            cmd1.Parameters.AddWithValue("@prod_period", prod_period);
                                            cmd1.Parameters.AddWithValue("@prod_labelname", prod_labelname);
                                            cmd1.Parameters.AddWithValue("@prod_dnum", prod_dnum);
                                            cmd1.Parameters.AddWithValue("@bu_code", bu_code);
                                            cmd1.Parameters.AddWithValue("@fa_code", fa_code);
                                            cmd1.Parameters.AddWithValue("@prod_iceflag", prod_iceflag);
                                            cmd1.Parameters.AddWithValue("@prod_hajaflag", prod_hajaflag);
                                            cmd1.Parameters.AddWithValue("@prod_weightclass", cc_name);
                                            cmd1.Parameters.AddWithValue("@co_code2", co_scode);
                                            cmd1.Parameters.AddWithValue("@order_mid", om_code);
                                            cmd1.Parameters.AddWithValue("@order_sid", os_no);
                                            cmd1.Parameters.AddWithValue("@prod_age", os_age);
                                            cmd1.Parameters.AddWithValue("@prod_cc_name", cc_name);
                                            cmd1.Parameters.AddWithValue("@mm_no", mm_no);
                                            cmd1.Parameters.AddWithValue("@pro_label_code", sn_number);
                                            cmd1.Parameters.AddWithValue("@prod_area", prod_area);
                                            cmd1.Parameters.AddWithValue("@prod_warehouse", prod_area);
                                            cmd1.Parameters.AddWithValue("@prod_conversion", prod_conversion);
                                            cmd1.Parameters.AddWithValue("@prod_conversion_date", prod_conversion_date);
                                            cmd1.Parameters.AddWithValue("@prod_landr", prod_landr);
                                            cmd1.Parameters.AddWithValue("@prod_expiration_date", expiration_date);
                                            cmd1.ExecuteNonQuery();
                                        }

                                        string erp2_query2 = @"
                                        INSERT INTO mc_productionstock2 SET
                                            prod_code = @prod_code,
                                            pro_code = @pro_code,
                                            pro_barcode = @pro_barcode,
                                            prod_totlabel = '0',
                                            prod_totdetaillabel = '0',
                                            prod_rflag = '0',
                                            prod_rdate = '',
                                            prod_bdate = '',
                                            prod_sdate = '',
                                            prod_weight = @prod_weight,
                                            co_code = @co_code,
                                            mm_no = @mm_no,
                                            fa_code = @fa_code,
                                            pro_label_code = @pro_label_code,
                                            prod_area = @prod_area,
                                            prod_warehouse = @prod_warehouse";

                                        using (MySqlCommand cmd2 = new MySqlCommand(erp2_query2, erpConn2, erpTran2))
                                        {
                                            cmd2.Parameters.AddWithValue("@prod_code", prod_id);
                                            cmd2.Parameters.AddWithValue("@pro_code", pro_code);
                                            cmd2.Parameters.AddWithValue("@pro_barcode", barcode);
                                            cmd2.Parameters.AddWithValue("@prod_weight", prod_weight);
                                            cmd2.Parameters.AddWithValue("@co_code", co_code);
                                            cmd2.Parameters.AddWithValue("@mm_no", mm_no);
                                            cmd2.Parameters.AddWithValue("@fa_code", fa_code);
                                            cmd2.Parameters.AddWithValue("@pro_label_code", sn_number);
                                            cmd2.Parameters.AddWithValue("@prod_area", prod_area);
                                            cmd2.Parameters.AddWithValue("@prod_warehouse", prod_area);
                                            cmd2.ExecuteNonQuery();
                                        }

                                        erpTran2.Commit();
                                        erpSuccess2 = true;
                                    }
                                    catch (Exception ex)
                                    {
                                        try
                                        {
                                            erpTran2.Rollback();
                                        }
                                        catch { }

                                        erpSuccess2 = false;
                                        erpErrorMessage2 = ex.ToString();
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            erpSuccess2 = false;
                            erpErrorMessage2 = ex.ToString();
                        }

                        // 3. 로컬 등록은 항상 수행
                        try
                        {
                            using (MySqlConnection localConn = new MySqlConnection(Conn))
                            {
                                localConn.Open();

                                using (MySqlTransaction localTran = localConn.BeginTransaction())
                                {
                                    try
                                    {
                                        string local_query1 = @"
                                        INSERT INTO mc_production SET
                                            prod_id = @prod_id,
                                            prod_date = @prod_date,
                                            prod_time = @prod_time,
                                            prod_cate = @prod_cate,
                                            co_code = @co_code,
                                            pro_code = @pro_code,
                                            prod_barcode = @prod_barcode,
                                            prod_qty = '1',
                                            prod_weight = @prod_weight,
                                            prod_inum = @prod_inum,
                                            prod_punitcost = @prod_punitcost,
                                            prod_pcost = @prod_pcost,
                                            prod_scost = @prod_scost,
                                            prod_period = @prod_period,
                                            prod_totlabelflag = '0',
                                            prod_labelname = @prod_labelname,
                                            prod_delflag = '0',
                                            prod_dnum = @prod_dnum,
                                            bu_code = @bu_code,
                                            fa_code = @fa_code,
                                            prod_iceflag = @prod_iceflag,
                                            prod_hajaflag = @prod_hajaflag,
                                            prod_hajaprice = '0',
                                            prod_dunitcost = '0',
                                            prod_minuscost = '0',
                                            prod_weightclass = @prod_weightclass,
                                            co_code2 = @co_code2,
                                            order_mid = @order_mid,
                                            order_sid = @order_sid,
                                            prod_age = @prod_age,
                                            prod_cc_name = @prod_cc_name,
                                            mm_no = @mm_no,
                                            pro_label_code = @pro_label_code,
                                            prod_area = @prod_area,
                                            prod_warehouse = @prod_warehouse,
                                            prod_conversion = @prod_conversion,
                                            prod_conversion_date = @prod_conversion_date,
                                            prod_landr = @prod_landr,
                                            prod_expiration_date = @prod_expiration_date,
                                            server_transfer_fg = @server_transfer_fg,
                                            server_transfer_fg2 = @server_transfer_fg2";

                                        using (MySqlCommand cmd1 = new MySqlCommand(local_query1, localConn, localTran))
                                        {
                                            cmd1.Parameters.AddWithValue("@prod_id", prod_id);
                                            cmd1.Parameters.AddWithValue("@prod_date", om_date2);
                                            cmd1.Parameters.AddWithValue("@prod_time", prod_time);
                                            cmd1.Parameters.AddWithValue("@prod_cate", prod_cate);
                                            cmd1.Parameters.AddWithValue("@co_code", co_code);
                                            cmd1.Parameters.AddWithValue("@pro_code", pro_code);
                                            cmd1.Parameters.AddWithValue("@prod_barcode", barcode);
                                            cmd1.Parameters.AddWithValue("@prod_weight", prod_weight);
                                            cmd1.Parameters.AddWithValue("@prod_inum", prod_inum);
                                            cmd1.Parameters.AddWithValue("@prod_punitcost", prod_punitcost);
                                            cmd1.Parameters.AddWithValue("@prod_pcost", prod_pcost);
                                            cmd1.Parameters.AddWithValue("@prod_scost", prod_scost);
                                            cmd1.Parameters.AddWithValue("@prod_period", prod_period);
                                            cmd1.Parameters.AddWithValue("@prod_labelname", prod_labelname);
                                            cmd1.Parameters.AddWithValue("@prod_dnum", prod_dnum);
                                            cmd1.Parameters.AddWithValue("@bu_code", bu_code);
                                            cmd1.Parameters.AddWithValue("@fa_code", fa_code);
                                            cmd1.Parameters.AddWithValue("@prod_iceflag", prod_iceflag);
                                            cmd1.Parameters.AddWithValue("@prod_hajaflag", prod_hajaflag);
                                            cmd1.Parameters.AddWithValue("@prod_weightclass", cc_name);
                                            cmd1.Parameters.AddWithValue("@co_code2", co_scode);
                                            cmd1.Parameters.AddWithValue("@order_mid", om_code);
                                            cmd1.Parameters.AddWithValue("@order_sid", os_no);
                                            cmd1.Parameters.AddWithValue("@prod_age", os_age);
                                            cmd1.Parameters.AddWithValue("@prod_cc_name", cc_name);
                                            cmd1.Parameters.AddWithValue("@mm_no", mm_no);
                                            cmd1.Parameters.AddWithValue("@pro_label_code", sn_number);
                                            cmd1.Parameters.AddWithValue("@prod_area", prod_area);
                                            cmd1.Parameters.AddWithValue("@prod_warehouse", prod_area);
                                            cmd1.Parameters.AddWithValue("@prod_conversion", prod_conversion);
                                            cmd1.Parameters.AddWithValue("@prod_conversion_date", prod_conversion_date);
                                            cmd1.Parameters.AddWithValue("@prod_landr", prod_landr);
                                            cmd1.Parameters.AddWithValue("@prod_expiration_date", expiration_date);
                                            cmd1.Parameters.AddWithValue("@server_transfer_fg", erpSuccess ? "Y" : "N");
                                            cmd1.Parameters.AddWithValue("@server_transfer_fg2", erpSuccess2 ? "Y" : "N");
                                            cmd1.ExecuteNonQuery();
                                        }

                                        string local_query2 = @"
                                        INSERT INTO mc_productionstock SET
                                            prod_code = @prod_code,
                                            pro_code = @pro_code,
                                            pro_barcode = @pro_barcode,
                                            prod_totlabel = '0',
                                            prod_totdetaillabel = '0',
                                            prod_rflag = '0',
                                            prod_rdate = '',
                                            prod_bdate = '',
                                            prod_sdate = '',
                                            prod_weight = @prod_weight,
                                            co_code = @co_code,
                                            mm_no = @mm_no,
                                            fa_code = @fa_code,
                                            pro_label_code = @pro_label_code,
                                            prod_area = @prod_area,
                                            prod_warehouse = @prod_warehouse,
                                            server_transfer_fg = @server_transfer_fg,
                                            server_transfer_fg2 = @server_transfer_fg2";

                                        using (MySqlCommand cmd2 = new MySqlCommand(local_query2, localConn, localTran))
                                        {
                                            cmd2.Parameters.AddWithValue("@prod_code", prod_id);
                                            cmd2.Parameters.AddWithValue("@pro_code", pro_code);
                                            cmd2.Parameters.AddWithValue("@pro_barcode", barcode);
                                            cmd2.Parameters.AddWithValue("@prod_weight", prod_weight);
                                            cmd2.Parameters.AddWithValue("@co_code", co_code);
                                            cmd2.Parameters.AddWithValue("@mm_no", mm_no);
                                            cmd2.Parameters.AddWithValue("@fa_code", fa_code);
                                            cmd2.Parameters.AddWithValue("@pro_label_code", sn_number);
                                            cmd2.Parameters.AddWithValue("@prod_area", prod_area);
                                            cmd2.Parameters.AddWithValue("@prod_warehouse", prod_area);
                                            cmd2.Parameters.AddWithValue("@server_transfer_fg", erpSuccess ? "Y" : "N");
                                            cmd2.Parameters.AddWithValue("@server_transfer_fg2", erpSuccess2 ? "Y" : "N");
                                            cmd2.ExecuteNonQuery();
                                        }

                                        localTran.Commit();
                                    }
                                    catch (Exception ex)
                                    {
                                        try
                                        {
                                            localTran.Rollback();
                                        }
                                        catch { }

                                        throw new Exception("로컬 등록 처리 실패", ex);
                                    }
                                }
                            }

                            if (!erpSuccess)
                            {
                                string logMessage = $"[{DateTime.Now}] A서버 등록 실패 / prod_id={prod_id} / {erpErrorMessage}";
                                WriteLog(logFilePath, logMessage);
                            }

                            if (!erpSuccess2)
                            {
                                string logMessage = $"[{DateTime.Now}] B서버 등록 실패 / prod_id={prod_id} / {erpErrorMessage2}";
                                WriteLog(logFilePath, logMessage);
                            }
                        }
                        catch (Exception ex)
                        {
                            string logMessage = $"[{DateTime.Now}] 등록 오류 / prod_id={prod_id} / {ex}";
                            WriteLog(logFilePath, logMessage);
                            throw;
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

                            // 바코드 생성
                            Bitmap barcodeBitmap_length = GenerateBarcode_length(barcode);

                            // 생성된 바코드를 이미지 파일로 저장
                            barcodeBitmap_length.Save(@"barcode_img\" + barcode + "_length.png");

                            // 좌우 여백 제거
                            Bitmap trimmedBarcodeBitmap_length = TrimBarcodeImage(barcodeBitmap_length);

                            // 좌우 여백이 제거된 바코드를 이미지 파일로 저장
                            trimmedBarcodeBitmap_length.Save(@"barcode_img\" + barcode + "_length.png");

                        }

                        string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

                        if (prod_inum != "")
                        {

                            if (!File.Exists(filePath2))
                            {
                                // 이력번호 코드 생성
                                Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                                prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                                trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                            }
                        }
                        string label_type = "1";

                        if (comboBox1.SelectedItem.ToString() == "무항")
                        {
                            label_type = "2";
                        }

                        await PrintLabelsAsync(barcode, label_type, prod_area, "common"); //일반 생산 프린터
                        checkBox1.Checked = false;

                        /*weight_type = "1";
                        textBox13.ReadOnly = true;
                        textBox13.BackColor = Color.White;
                        this.button9.BackColor = Color.YellowGreen;
                        this.button10.BackColor = Color.Gainsboro;
                        */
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

        private async Task PrintLabelsAsync(string barcode, string label_type, string prod_area, string print_type)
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
                    else
                    {
                        label_type = "1";
                        printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 419, 406);
                    }

                    if (int.TryParse(textBox11.Text, out int print_count))
                    {
                        if (print_type == "reissue")
                        {
                            print_count = 1;
                        }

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

            barcodeWriter.Options.Height = 35; // 약 1.1cm
            barcodeWriter.Options.PureBarcode = true;


            Bitmap barcodeBitmap = barcodeWriter.Write(barcode);
            barcodeBitmap.SetResolution(1000, 1000); // 300 DPI로 설정

            return barcodeBitmap;
        }


        static Bitmap GenerateBarcode_length(string barcode)
        {
            BarcodeWriter barcodeWriter = new BarcodeWriter();
            barcodeWriter.Format = BarcodeFormat.CODE_128; // 바코드 형식 선택

            barcodeWriter.Options.Width = 280; // 약 7.5cm

            barcodeWriter.Options.Height = 35; // 약 1.1cm
            barcodeWriter.Options.PureBarcode = true;


            Bitmap barcodeBitmap = barcodeWriter.Write(barcode);
            barcodeBitmap.SetResolution(1000, 1000); // 300 DPI로 설정

            return barcodeBitmap;
        }


        static Bitmap GenerateBarcode2(string barcode)
        {

            BarcodeWriter barcodeWriter = new BarcodeWriter();
            barcodeWriter.Format = BarcodeFormat.CODE_128; // 바코드 형식 선택

            barcodeWriter.Options.Width = 80; // 약 7.5cm

            barcodeWriter.Options.Height = 20; // 약 1.1cm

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
                            using (MySqlConnection connection = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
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

            //생산된 제품 누락 검사
            try
            {
                using (MySqlConnection mysqlConnection = new MySqlConnection(Conn))
                {
                    mysqlConnection.Open();

                    string selectQuery = @"
                    SELECT *
                    FROM mc_production
                    WHERE prod_date = @prod_date
                      AND (server_transfer_fg = 'N' OR server_transfer_fg2 = 'N')";

                    using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                    {
                        selectCommand.Parameters.AddWithValue("@prod_date", prod_date);

                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string prodId = reader["prod_id"].ToString();
                                string transferFgA = reader["server_transfer_fg"].ToString();
                                string transferFgB = reader["server_transfer_fg2"].ToString();

                                try
                                {
                                    bool erpSuccessA = false;
                                    bool erpSuccessB = false;

                                    // A 서버 재시도
                                    if (transferFgA == "N")
                                    {
                                        try
                                        {
                                            using (MySqlConnection erpConn = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                                            {
                                                erpConn.Open();

                                                using (MySqlTransaction erpTran = erpConn.BeginTransaction())
                                                {
                                                    try
                                                    {
                                                        string erpQuery1 = @"
                                                        INSERT INTO mc_production SET
                                                            prod_id = @prod_id,
                                                            prod_date = @prod_date,
                                                            prod_time = @prod_time,
                                                            prod_cate = @prod_cate,
                                                            co_code = @co_code,
                                                            pro_code = @pro_code,
                                                            prod_barcode = @prod_barcode,
                                                            prod_qty = '1',
                                                            prod_weight = @prod_weight,
                                                            prod_inum = @prod_inum,
                                                            prod_punitcost = @prod_punitcost,
                                                            prod_pcost = @prod_pcost,
                                                            prod_scost = @prod_scost,
                                                            prod_period = @prod_period,
                                                            prod_totlabelflag = '0',
                                                            prod_labelname = @prod_labelname,
                                                            prod_delflag = '0',
                                                            prod_dnum = @prod_dnum,
                                                            bu_code = @bu_code,
                                                            fa_code = @fa_code,
                                                            prod_iceflag = @prod_iceflag,
                                                            prod_hajaflag = @prod_hajaflag,
                                                            prod_hajaprice = '0',
                                                            prod_dunitcost = '0',
                                                            prod_minuscost = '0',
                                                            prod_weightclass = @prod_weightclass,
                                                            co_code2 = @co_code2,
                                                            order_mid = @order_mid,
                                                            order_sid = @order_sid,
                                                            prod_age = @prod_age,
                                                            prod_cc_name = @prod_cc_name,
                                                            mm_no = @mm_no,
                                                            pro_label_code = @pro_label_code,
                                                            prod_area = @prod_area,
                                                            prod_warehouse = @prod_warehouse,
                                                            prod_conversion = @prod_conversion,
                                                            prod_conversion_date = @prod_conversion_date,
                                                            prod_landr = @prod_landr,
                                                            prod_expiration_date = @prod_expiration_date";

                                                        using (MySqlCommand command1 = new MySqlCommand(erpQuery1, erpConn, erpTran))
                                                        {
                                                            command1.Parameters.AddWithValue("@prod_id", reader["prod_id"]);
                                                            command1.Parameters.AddWithValue("@prod_date", reader["prod_date"]);
                                                            command1.Parameters.AddWithValue("@prod_time", reader["prod_time"]);
                                                            command1.Parameters.AddWithValue("@prod_cate", reader["prod_cate"]);
                                                            command1.Parameters.AddWithValue("@co_code", reader["co_code"]);
                                                            command1.Parameters.AddWithValue("@pro_code", reader["pro_code"]);
                                                            command1.Parameters.AddWithValue("@prod_barcode", reader["prod_barcode"]);
                                                            command1.Parameters.AddWithValue("@prod_weight", reader["prod_weight"]);
                                                            command1.Parameters.AddWithValue("@prod_inum", reader["prod_inum"]);
                                                            command1.Parameters.AddWithValue("@prod_punitcost", reader["prod_punitcost"]);
                                                            command1.Parameters.AddWithValue("@prod_pcost", reader["prod_pcost"]);
                                                            command1.Parameters.AddWithValue("@prod_scost", reader["prod_scost"]);
                                                            command1.Parameters.AddWithValue("@prod_period", reader["prod_period"]);
                                                            command1.Parameters.AddWithValue("@prod_labelname", reader["prod_labelname"]);
                                                            command1.Parameters.AddWithValue("@prod_dnum", reader["prod_dnum"]);
                                                            command1.Parameters.AddWithValue("@bu_code", reader["bu_code"]);
                                                            command1.Parameters.AddWithValue("@fa_code", reader["fa_code"]);
                                                            command1.Parameters.AddWithValue("@prod_iceflag", reader["prod_iceflag"]);
                                                            command1.Parameters.AddWithValue("@prod_hajaflag", reader["prod_hajaflag"]);
                                                            command1.Parameters.AddWithValue("@prod_weightclass", reader["prod_weightclass"]);
                                                            command1.Parameters.AddWithValue("@co_code2", reader["co_code2"]);
                                                            command1.Parameters.AddWithValue("@order_mid", reader["order_mid"]);
                                                            command1.Parameters.AddWithValue("@order_sid", reader["order_sid"]);
                                                            command1.Parameters.AddWithValue("@prod_age", reader["prod_age"]);
                                                            command1.Parameters.AddWithValue("@prod_cc_name", reader["prod_cc_name"]);
                                                            command1.Parameters.AddWithValue("@mm_no", reader["mm_no"]);
                                                            command1.Parameters.AddWithValue("@pro_label_code", reader["pro_label_code"]);
                                                            command1.Parameters.AddWithValue("@prod_area", reader["prod_area"]);
                                                            command1.Parameters.AddWithValue("@prod_warehouse", reader["prod_area"]);
                                                            command1.Parameters.AddWithValue("@prod_conversion", reader["prod_conversion"]);
                                                            command1.Parameters.AddWithValue("@prod_conversion_date", reader["prod_conversion_date"]);
                                                            command1.Parameters.AddWithValue("@prod_landr", reader["prod_landr"]);
                                                            command1.Parameters.AddWithValue("@prod_expiration_date", reader["prod_expiration_date"]);
                                                            command1.ExecuteNonQuery();
                                                        }

                                                        string erpQuery2 = @"
                                                        INSERT INTO mc_productionstock SET
                                                            prod_code = @prod_code,
                                                            pro_code = @pro_code,
                                                            pro_barcode = @pro_barcode,
                                                            prod_totlabel = '0',
                                                            prod_totdetaillabel = '0',
                                                            prod_rflag = '0',
                                                            prod_rdate = '',
                                                            prod_bdate = '',
                                                            prod_sdate = '',
                                                            prod_weight = @prod_weight,
                                                            co_code = @co_code,
                                                            mm_no = @mm_no,
                                                            fa_code = @fa_code,
                                                            pro_label_code = @pro_label_code,
                                                            prod_area = @prod_area,
                                                            prod_warehouse = @prod_warehouse";

                                                        using (MySqlCommand command2 = new MySqlCommand(erpQuery2, erpConn, erpTran))
                                                        {
                                                            command2.Parameters.AddWithValue("@prod_code", reader["prod_id"]);
                                                            command2.Parameters.AddWithValue("@pro_code", reader["pro_code"]);
                                                            command2.Parameters.AddWithValue("@pro_barcode", reader["prod_barcode"]);
                                                            command2.Parameters.AddWithValue("@prod_weight", reader["prod_weight"]);
                                                            command2.Parameters.AddWithValue("@co_code", reader["co_code"]);
                                                            command2.Parameters.AddWithValue("@mm_no", reader["mm_no"]);
                                                            command2.Parameters.AddWithValue("@fa_code", reader["fa_code"]);
                                                            command2.Parameters.AddWithValue("@pro_label_code", reader["pro_label_code"]);
                                                            command2.Parameters.AddWithValue("@prod_area", reader["prod_area"]);
                                                            command2.Parameters.AddWithValue("@prod_warehouse", reader["prod_area"]);
                                                            command2.ExecuteNonQuery();
                                                        }

                                                        erpTran.Commit();
                                                        erpSuccessA = true;
                                                    }
                                                    catch (Exception ex)
                                                    {
                                                        try
                                                        {
                                                            erpTran.Rollback();
                                                        }
                                                        catch { }

                                                        erpSuccessA = false;
                                                        string logMessage = $"[{DateTime.Now}] A 서버 등록 재시도 오류 / prod_id={prodId} / {ex}";
                                                        WriteLog(logFilePath, logMessage);
                                                    }
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            erpSuccessA = false;
                                            string logMessage = $"[{DateTime.Now}] A 서버 연결 오류 / prod_id={prodId} / {ex}";
                                            WriteLog(logFilePath, logMessage);
                                        }
                                    }
                                    else
                                    {
                                        erpSuccessA = true;
                                    }

                                    // B 서버 재시도
                                    if (transferFgB == "N")
                                    {
                                        try
                                        {
                                            using (MySqlConnection erpConn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp2")))
                                            {
                                                erpConn2.Open();

                                                using (MySqlTransaction erpTran2 = erpConn2.BeginTransaction())
                                                {
                                                    try
                                                    {
                                                        string erpQuery1_2 = @"
                                                        INSERT INTO mc_production2 SET
                                                            prod_id = @prod_id,
                                                            prod_date = @prod_date,
                                                            prod_time = @prod_time,
                                                            prod_cate = @prod_cate,
                                                            co_code = @co_code,
                                                            pro_code = @pro_code,
                                                            prod_barcode = @prod_barcode,
                                                            prod_qty = '1',
                                                            prod_weight = @prod_weight,
                                                            prod_inum = @prod_inum,
                                                            prod_punitcost = @prod_punitcost,
                                                            prod_pcost = @prod_pcost,
                                                            prod_scost = @prod_scost,
                                                            prod_period = @prod_period,
                                                            prod_totlabelflag = '0',
                                                            prod_labelname = @prod_labelname,
                                                            prod_delflag = '0',
                                                            prod_dnum = @prod_dnum,
                                                            bu_code = @bu_code,
                                                            fa_code = @fa_code,
                                                            prod_iceflag = @prod_iceflag,
                                                            prod_hajaflag = @prod_hajaflag,
                                                            prod_hajaprice = '0',
                                                            prod_dunitcost = '0',
                                                            prod_minuscost = '0',
                                                            prod_weightclass = @prod_weightclass,
                                                            co_code2 = @co_code2,
                                                            order_mid = @order_mid,
                                                            order_sid = @order_sid,
                                                            prod_age = @prod_age,
                                                            prod_cc_name = @prod_cc_name,
                                                            mm_no = @mm_no,
                                                            pro_label_code = @pro_label_code,
                                                            prod_area = @prod_area,
                                                            prod_warehouse = @prod_warehouse,
                                                            prod_conversion = @prod_conversion,
                                                            prod_conversion_date = @prod_conversion_date,
                                                            prod_landr = @prod_landr,
                                                            prod_expiration_date = @prod_expiration_date";

                                                        using (MySqlCommand command1 = new MySqlCommand(erpQuery1_2, erpConn2, erpTran2))
                                                        {
                                                            command1.Parameters.AddWithValue("@prod_id", reader["prod_id"]);
                                                            command1.Parameters.AddWithValue("@prod_date", reader["prod_date"]);
                                                            command1.Parameters.AddWithValue("@prod_time", reader["prod_time"]);
                                                            command1.Parameters.AddWithValue("@prod_cate", reader["prod_cate"]);
                                                            command1.Parameters.AddWithValue("@co_code", reader["co_code"]);
                                                            command1.Parameters.AddWithValue("@pro_code", reader["pro_code"]);
                                                            command1.Parameters.AddWithValue("@prod_barcode", reader["prod_barcode"]);
                                                            command1.Parameters.AddWithValue("@prod_weight", reader["prod_weight"]);
                                                            command1.Parameters.AddWithValue("@prod_inum", reader["prod_inum"]);
                                                            command1.Parameters.AddWithValue("@prod_punitcost", reader["prod_punitcost"]);
                                                            command1.Parameters.AddWithValue("@prod_pcost", reader["prod_pcost"]);
                                                            command1.Parameters.AddWithValue("@prod_scost", reader["prod_scost"]);
                                                            command1.Parameters.AddWithValue("@prod_period", reader["prod_period"]);
                                                            command1.Parameters.AddWithValue("@prod_labelname", reader["prod_labelname"]);
                                                            command1.Parameters.AddWithValue("@prod_dnum", reader["prod_dnum"]);
                                                            command1.Parameters.AddWithValue("@bu_code", reader["bu_code"]);
                                                            command1.Parameters.AddWithValue("@fa_code", reader["fa_code"]);
                                                            command1.Parameters.AddWithValue("@prod_iceflag", reader["prod_iceflag"]);
                                                            command1.Parameters.AddWithValue("@prod_hajaflag", reader["prod_hajaflag"]);
                                                            command1.Parameters.AddWithValue("@prod_weightclass", reader["prod_weightclass"]);
                                                            command1.Parameters.AddWithValue("@co_code2", reader["co_code2"]);
                                                            command1.Parameters.AddWithValue("@order_mid", reader["order_mid"]);
                                                            command1.Parameters.AddWithValue("@order_sid", reader["order_sid"]);
                                                            command1.Parameters.AddWithValue("@prod_age", reader["prod_age"]);
                                                            command1.Parameters.AddWithValue("@prod_cc_name", reader["prod_cc_name"]);
                                                            command1.Parameters.AddWithValue("@mm_no", reader["mm_no"]);
                                                            command1.Parameters.AddWithValue("@pro_label_code", reader["pro_label_code"]);
                                                            command1.Parameters.AddWithValue("@prod_area", reader["prod_area"]);
                                                            command1.Parameters.AddWithValue("@prod_warehouse", reader["prod_area"]);
                                                            command1.Parameters.AddWithValue("@prod_conversion", reader["prod_conversion"]);
                                                            command1.Parameters.AddWithValue("@prod_conversion_date", reader["prod_conversion_date"]);
                                                            command1.Parameters.AddWithValue("@prod_landr", reader["prod_landr"]);
                                                            command1.Parameters.AddWithValue("@prod_expiration_date", reader["prod_expiration_date"]);
                                                            command1.ExecuteNonQuery();
                                                        }

                                                        string erpQuery2_2 = @"
                                                        INSERT INTO mc_productionstock2 SET
                                                            prod_code = @prod_code,
                                                            pro_code = @pro_code,
                                                            pro_barcode = @pro_barcode,
                                                            prod_totlabel = '0',
                                                            prod_totdetaillabel = '0',
                                                            prod_rflag = '0',
                                                            prod_rdate = '',
                                                            prod_bdate = '',
                                                            prod_sdate = '',
                                                            prod_weight = @prod_weight,
                                                            co_code = @co_code,
                                                            mm_no = @mm_no,
                                                            fa_code = @fa_code,
                                                            pro_label_code = @pro_label_code,
                                                            prod_area = @prod_area,
                                                            prod_warehouse = @prod_warehouse";

                                                        using (MySqlCommand command2 = new MySqlCommand(erpQuery2_2, erpConn2, erpTran2))
                                                        {
                                                            command2.Parameters.AddWithValue("@prod_code", reader["prod_id"]);
                                                            command2.Parameters.AddWithValue("@pro_code", reader["pro_code"]);
                                                            command2.Parameters.AddWithValue("@pro_barcode", reader["prod_barcode"]);
                                                            command2.Parameters.AddWithValue("@prod_weight", reader["prod_weight"]);
                                                            command2.Parameters.AddWithValue("@co_code", reader["co_code"]);
                                                            command2.Parameters.AddWithValue("@mm_no", reader["mm_no"]);
                                                            command2.Parameters.AddWithValue("@fa_code", reader["fa_code"]);
                                                            command2.Parameters.AddWithValue("@pro_label_code", reader["pro_label_code"]);
                                                            command2.Parameters.AddWithValue("@prod_area", reader["prod_area"]);
                                                            command2.Parameters.AddWithValue("@prod_warehouse", reader["prod_area"]);
                                                            command2.ExecuteNonQuery();
                                                        }

                                                        erpTran2.Commit();
                                                        erpSuccessB = true;
                                                    }
                                                    catch (Exception ex)
                                                    {
                                                        try
                                                        {
                                                            erpTran2.Rollback();
                                                        }
                                                        catch { }

                                                        erpSuccessB = false;
                                                        string logMessage = $"[{DateTime.Now}] B 서버 등록 재시도 오류 / prod_id={prodId} / {ex}";
                                                        WriteLog(logFilePath, logMessage);
                                                    }
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            erpSuccessB = false;
                                            string logMessage = $"[{DateTime.Now}] B 서버 연결 오류 / prod_id={prodId} / {ex}";
                                            WriteLog(logFilePath, logMessage);
                                        }
                                    }
                                    else
                                    {
                                        erpSuccessB = true;
                                    }

                                    if (erpSuccessA || erpSuccessB)
                                    {
                                        using (MySqlConnection localUpdateConn = new MySqlConnection(Conn))
                                        {
                                            localUpdateConn.Open();

                                            if (transferFgA == "N" && erpSuccessA)
                                            {
                                                string updateQueryA1 = @"
                                                UPDATE mc_production
                                                   SET server_transfer_fg = 'Y'
                                                 WHERE prod_id = @prod_id
                                                   AND server_transfer_fg = 'N'";

                                                using (MySqlCommand updateCommandA1 = new MySqlCommand(updateQueryA1, localUpdateConn))
                                                {
                                                    updateCommandA1.Parameters.AddWithValue("@prod_id", prodId);
                                                    updateCommandA1.ExecuteNonQuery();
                                                }

                                                string updateQueryA2 = @"
                                                UPDATE mc_productionstock
                                                   SET server_transfer_fg = 'Y'
                                                 WHERE prod_code = @prod_id
                                                   AND server_transfer_fg = 'N'";

                                                using (MySqlCommand updateCommandA2 = new MySqlCommand(updateQueryA2, localUpdateConn))
                                                {
                                                    updateCommandA2.Parameters.AddWithValue("@prod_id", prodId);
                                                    updateCommandA2.ExecuteNonQuery();
                                                }
                                            }

                                            if (transferFgB == "N" && erpSuccessB)
                                            {
                                                string updateQueryB1 = @"
                                                UPDATE mc_production
                                                   SET server_transfer_fg2 = 'Y'
                                                 WHERE prod_id = @prod_id
                                                   AND server_transfer_fg2 = 'N'";

                                                using (MySqlCommand updateCommandB1 = new MySqlCommand(updateQueryB1, localUpdateConn))
                                                {
                                                    updateCommandB1.Parameters.AddWithValue("@prod_id", prodId);
                                                    updateCommandB1.ExecuteNonQuery();
                                                }

                                                string updateQueryB2 = @"
                                                UPDATE mc_productionstock
                                                   SET server_transfer_fg2 = 'Y'
                                                 WHERE prod_code = @prod_id
                                                   AND server_transfer_fg2 = 'N'";

                                                using (MySqlCommand updateCommandB2 = new MySqlCommand(updateQueryB2, localUpdateConn))
                                                {
                                                    updateCommandB2.Parameters.AddWithValue("@prod_id", prodId);
                                                    updateCommandB2.ExecuteNonQuery();
                                                }
                                            }
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    string logMessage = $"[{DateTime.Now}] 등록 크론 오류 / prod_id={prodId} / {ex}";
                                    WriteLog(logFilePath, logMessage);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                string logMessage = $"[{DateTime.Now}] 등록 크론 외부 오류: {ex}";
                WriteLog(logFilePath, logMessage);
            }


            //삭제 제품 누락 검사
            try
            {
                using (MySqlConnection mysqlConnection = new MySqlConnection(Conn))
                {
                    mysqlConnection.Open();

                    string selectQuery = @"
                    SELECT prod_id, server_transfer_fg, server_transfer_fg2
                    FROM mc_productiondelete
                    WHERE write_date >= @prod_date
                      AND (server_transfer_fg = 'N' OR server_transfer_fg2 = 'N')";

                    using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                    {
                        selectCommand.Parameters.AddWithValue("@prod_date", prod_date + " 00:00:00");

                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string prodId = reader["prod_id"].ToString();
                                string transferFgA = reader["server_transfer_fg"].ToString();
                                string transferFgB = reader["server_transfer_fg2"].ToString();

                                try
                                {
                                    bool erpSuccessA = false;
                                    bool erpSuccessB = false;

                                    // A 서버 재시도
                                    if (transferFgA == "N")
                                    {
                                        try
                                        {
                                            using (MySqlConnection erpConn = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                                            {
                                                erpConn.Open();

                                                using (MySqlTransaction erpTran = erpConn.BeginTransaction())
                                                {
                                                    try
                                                    {
                                                        string erpQuery1 = @"
                                                        UPDATE mc_production
                                                           SET prod_delflag = '1'
                                                         WHERE prod_id = @prod_id";

                                                        using (MySqlCommand command1 = new MySqlCommand(erpQuery1, erpConn, erpTran))
                                                        {
                                                            command1.Parameters.AddWithValue("@prod_id", prodId);
                                                            command1.ExecuteNonQuery();
                                                        }

                                                        string erpQuery2 = @"
                                                        UPDATE mc_productionstock
                                                           SET prod_rflag = '8'
                                                         WHERE prod_code = @prod_code";

                                                        using (MySqlCommand command2 = new MySqlCommand(erpQuery2, erpConn, erpTran))
                                                        {
                                                            command2.Parameters.AddWithValue("@prod_code", prodId);
                                                            command2.ExecuteNonQuery();
                                                        }

                                                        erpTran.Commit();
                                                        erpSuccessA = true;
                                                    }
                                                    catch (Exception ex)
                                                    {
                                                        try
                                                        {
                                                            erpTran.Rollback();
                                                        }
                                                        catch { }

                                                        erpSuccessA = false;
                                                        string logMessage = $"[{DateTime.Now}] A 서버 재시도 오류 / prod_id={prodId} / {ex}";
                                                        WriteLog(logFilePath, logMessage);
                                                    }
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            erpSuccessA = false;
                                            string logMessage = $"[{DateTime.Now}] A 서버 연결 오류 / prod_id={prodId} / {ex}";
                                            WriteLog(logFilePath, logMessage);
                                        }
                                    }
                                    else
                                    {
                                        erpSuccessA = true;
                                    }

                                    // B 서버 재시도
                                    if (transferFgB == "N")
                                    {
                                        try
                                        {
                                            using (MySqlConnection erpConn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp2")))
                                            {
                                                erpConn2.Open();

                                                using (MySqlTransaction erpTran2 = erpConn2.BeginTransaction())
                                                {
                                                    try
                                                    {
                                                        string erpQuery1_2 = @"
                                                        UPDATE mc_production2
                                                           SET prod_delflag = '1'
                                                         WHERE prod_id = @prod_id";

                                                        using (MySqlCommand command1 = new MySqlCommand(erpQuery1_2, erpConn2, erpTran2))
                                                        {
                                                            command1.Parameters.AddWithValue("@prod_id", prodId);
                                                            command1.ExecuteNonQuery();
                                                        }

                                                        string erpQuery2_2 = @"
                                                        UPDATE mc_productionstock2
                                                           SET prod_rflag = '8'
                                                         WHERE prod_code = @prod_code";

                                                        using (MySqlCommand command2 = new MySqlCommand(erpQuery2_2, erpConn2, erpTran2))
                                                        {
                                                            command2.Parameters.AddWithValue("@prod_code", prodId);
                                                            command2.ExecuteNonQuery();
                                                        }

                                                        erpTran2.Commit();
                                                        erpSuccessB = true;
                                                    }
                                                    catch (Exception ex)
                                                    {
                                                        try
                                                        {
                                                            erpTran2.Rollback();
                                                        }
                                                        catch { }

                                                        erpSuccessB = false;
                                                        string logMessage = $"[{DateTime.Now}] B 서버 재시도 오류 / prod_id={prodId} / {ex}";
                                                        WriteLog(logFilePath, logMessage);
                                                    }
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            erpSuccessB = false;
                                            string logMessage = $"[{DateTime.Now}] B 서버 연결 오류 / prod_id={prodId} / {ex}";
                                            WriteLog(logFilePath, logMessage);
                                        }
                                    }
                                    else
                                    {
                                        erpSuccessB = true;
                                    }

                                    // 로컬 상태 업데이트
                                    if (erpSuccessA || erpSuccessB)
                                    {
                                        using (MySqlConnection localUpdateConn = new MySqlConnection(Conn))
                                        {
                                            localUpdateConn.Open();

                                            if (transferFgA == "N" && erpSuccessA)
                                            {
                                                string updateQueryA = @"
                                                UPDATE mc_productiondelete
                                                   SET server_transfer_fg = 'Y'
                                                 WHERE prod_id = @prod_id
                                                   AND server_transfer_fg = 'N'";

                                                using (MySqlCommand updateCommandA = new MySqlCommand(updateQueryA, localUpdateConn))
                                                {
                                                    updateCommandA.Parameters.AddWithValue("@prod_id", prodId);
                                                    updateCommandA.ExecuteNonQuery();
                                                }
                                            }

                                            if (transferFgB == "N" && erpSuccessB)
                                            {
                                                string updateQueryB = @"
                                                UPDATE mc_productiondelete
                                                   SET server_transfer_fg2 = 'Y'
                                                 WHERE prod_id = @prod_id
                                                   AND server_transfer_fg2 = 'N'";

                                                using (MySqlCommand updateCommandB = new MySqlCommand(updateQueryB, localUpdateConn))
                                                {
                                                    updateCommandB.Parameters.AddWithValue("@prod_id", prodId);
                                                    updateCommandB.ExecuteNonQuery();
                                                }
                                            }
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    string logMessage = $"[{DateTime.Now}] 크론 삭제 오류 / prod_id={prodId} / {ex}";
                                    WriteLog(logFilePath, logMessage);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                string logMessage = $"[{DateTime.Now}] 크론 삭제오류2: {ex}";
                WriteLog(logFilePath, logMessage);
            }
            /*
            if (weight_type == "1")
            {
                new_scale_conn();
            }
            */
            idleTimer.Start();
        }

        private void IdleTimer_Tick2(object sender, EventArgs e)
        {
            Console.WriteLine("타이머 동작2");
            /*
            if (weight_type == "1")
            {
                new_scale_conn();
            }
            */
            idleTimer2.Start();
        }

        private void ScaleWatchTimer_Tick(object sender, EventArgs e)
        {
            if (weight_type != "1") return;
            if (isReconnectingScale) return;

            if ((DateTime.Now - lastScaleReceivedTime).TotalSeconds >= 2)
            {
                isReconnectingScale = true;

                try
                {
                    WriteLog(logFilePath,
                        $"[{DateTime.Now}] 저울 수신 2초 이상 없음. 재연결 시작");

                    textBox13.Text = "0.00";
                    textBox14.Text = "0.00";

                    buffer.Clear();

                    new_scale_conn();

                    lastScaleReceivedTime = DateTime.Now;
                }
                catch (Exception ex)
                {
                    WriteLog(logFilePath,
                        $"[{DateTime.Now}] 재연결 처리 실패 : {ex}");
                }
                finally
                {
                    isReconnectingScale = false;
                }
            }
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
                    System.Threading.Thread.Sleep(100); // 약간의 대기 시간 (선택사항)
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

            if (!string.IsNullOrEmpty(receivedData))
            {
                form.lastScaleReceivedTime = DateTime.Now;
            }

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
            if (listView1.SelectedItems.Count > 0 || prod_id_set != "")
            {
                string prod_id = "";

                if (listView1.SelectedItems.Count > 0)
                {
                    ListViewItem selected = listView1.SelectedItems[0];
                    prod_id = selected.SubItems[1].Text;
                }
                else
                {
                    prod_id = prod_id_set;
                }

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
                    dbcon = ConnectionHelper.GetConnectionString("erp");
                }
                dbcon = ConnectionHelper.GetConnectionString("erp");

                using (MySqlConnection sqlServerConnection = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
                {
                    sqlServerConnection.Open();

                    string query = $"SELECT prod_barcode from mc_production where prod_id = '{prod_id}' ";

                    MySqlCommand command = new MySqlCommand(query, sqlServerConnection);
                    try
                    {
                        using (MySqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read()) // 데이터가 있는지 확인
                            {
                                barcode = reader["prod_barcode"].ToString();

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

                                    // 바코드 생성
                                    Bitmap barcodeBitmap_length = GenerateBarcode_length(barcode);

                                    // 생성된 바코드를 이미지 파일로 저장
                                    barcodeBitmap_length.Save(@"barcode_img\" + barcode + "_length.png");

                                    // 좌우 여백 제거
                                    Bitmap trimmedBarcodeBitmap_length = TrimBarcodeImage(barcodeBitmap_length);

                                    // 좌우 여백이 제거된 바코드를 이미지 파일로 저장
                                    trimmedBarcodeBitmap_length.Save(@"barcode_img\" + barcode + "_length.png");

                                }


                                string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

                                if (prod_inum != "")
                                {

                                    if (!File.Exists(filePath2))
                                    {
                                        // 이력번호 코드 생성
                                        Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                                        prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                        Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                                        trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                                    }
                                }
                                string label_type = "1";

                                if (comboBox1.SelectedItem.ToString() == "무항")
                                {
                                    label_type = "2";
                                }

                                await PrintLabelsAsync(barcode, label_type, prod_area, "reissue"); //재발행
                                checkBox1.Checked = false;

                                if (os_type != "2")
                                {
                                    //new_scale_conn();
                                }

                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Windows.Forms.MessageBox.Show($"제품을 찾을 수 없습니다.{ex}", "알림", MessageBoxButtons.OK, MessageBoxIcon.Information);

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

            try
            {
                using (MySqlConnection conn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("erp")))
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
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_weight"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_name"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_dnum"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_inum"].ToString());

                        lvi.SubItems.Add("ERP");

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
                        listView1.Columns[3].TextAlign = HorizontalAlignment.Left;

                    }

                    conn2.Close();

                    ImageList imgList = new ImageList();
                    imgList.ImageSize = new Size(1, 40);
                    listView1.Font = new Font("굴림", 10, FontStyle.Regular);
                    listView1.SmallImageList = imgList;
                    listView1.GridLines = true;


                }
            }
            catch (Exception ex)
            {
                // 로그를 작성할 내용
                string logMessage = $"[{DateTime.Now}] list_view_set2오류 : {ex} ";

                // 로그를 파일에 쓰기
                WriteLog(logFilePath, logMessage);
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
        /*
        private void ListView1_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            // 현재 정렬 순서를 얻습니다.
            System.Windows.Forms.SortOrder sortOrder = listView1.Sorting;

            // 동일한 열을 클릭하면 정렬 순서를 토글합니다.
            if (listView1.Sorting == System.Windows.Forms.SortOrder.Ascending)
            {
                sortOrder = System.Windows.Forms.SortOrder.Descending;
            }
            else
            {
                sortOrder = System.Windows.Forms.SortOrder.Ascending;
            }

            // ListViewItemSorter를 설정하여 항목을 정렬합니다.
            listView1.ListViewItemSorter = new ListViewItemComparer(e.Column, sortOrder);
            listView1.Sorting = sortOrder;

            // ListView를 다시 그립니다.
            listView1.Sort();
        }*/

        private void Label_Click(object sender, EventArgs e, int columnIndex)
        {
            // 현재 정렬 순서를 얻습니다.
            System.Windows.Forms.SortOrder sortOrder = listView1.Sorting;

            // 동일한 열을 클릭하면 정렬 순서를 토글합니다.
            if (sortOrder == System.Windows.Forms.SortOrder.Ascending)
            {
                sortOrder = System.Windows.Forms.SortOrder.Descending;
            }
            else
            {
                sortOrder = System.Windows.Forms.SortOrder.Ascending;
            }

            // ListViewItemSorter를 설정하여 항목을 정렬합니다.
            listView1.ListViewItemSorter = new ListViewItemComparer(columnIndex, sortOrder);
            listView1.Sorting = sortOrder;

            // ListView를 다시 그립니다.
            listView1.Sort();
        }

        private class ListViewItemComparer : IComparer
        {
            private int col;
            private System.Windows.Forms.SortOrder order;

            public ListViewItemComparer(int column, System.Windows.Forms.SortOrder order)
            {
                col = column;
                this.order = order;
            }

            public int Compare(object x, object y)
            {
                ListViewItem item1 = (ListViewItem)x;
                ListViewItem item2 = (ListViewItem)y;

                // 열(columnIndex)에 해당하는 텍스트를 double로 변환
                if (double.TryParse(item1.SubItems[col].Text, out double val1) &&
                    double.TryParse(item2.SubItems[col].Text, out double val2))
                {
                    int result = val1.CompareTo(val2);

                    // 정렬 순서에 따라 결과를 반전시킴
                    if (order == System.Windows.Forms.SortOrder.Descending)
                    {
                        result = -result;
                    }

                    return result;
                }
                else
                {
                    int result = string.Compare(item1.SubItems[col].Text, item2.SubItems[col].Text);

                    // 정렬 순서에 따라 결과를 반전시킴
                    if (order == System.Windows.Forms.SortOrder.Descending)
                    {
                        result = -result;
                    }

                    return result;
                }
            }
        }

        private void Label_DoubleClick(object sender, EventArgs e, int columnIndex)
        {

            string prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");
            string selectedText = textBox17.Text;

            // Form5 인스턴스를 생성하고 설정합니다.
            Form5 form5 = new Form5(selectedText, prod_date);
            form5.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
            form5.Size = new Size(1220, 800); // 너비: 1220, 높이: 800
            form5.Show();
        }
       

    }

}
