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
        string selected_branch_id = ""; // 선택한 작업지시(도체)의 지점 branch_id — 기본생산/예약 회색 판정용
        string pc_no = "";
        string bottle_count = "";
        string om_code = "";
        string os_no = "";
        double old_weight = 0.00;

        private System.Windows.Forms.Timer idleTimer;
        private System.Windows.Forms.Timer idleTimer2;
        string prod_id_set = "";

        string os_type = "";
        // 냉동변환 변환대상 ACC 동기화를 마친 날짜(yyyy-MM-dd). 같은 날짜 재클릭 시 재동기화를 건너뛰어(로컬 조회만) 속도 확보.
        private string _lastConvSyncDate = "";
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
        // 종료 중 플래그 — 백그라운드 시리얼 수신 스레드가 폼 Invoke 하기 전에 바로 빠져나가게 해
        //   '삭제된 개체(Form1) 접근'(ObjectDisposedException)과 Close()-Invoke 데드락(멈춤)을 막는다. volatile=스레드 간 가시성.
        private volatile bool _appClosing = false;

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
            // 창 [X]/닫기 로 종료해도 타이머·시리얼을 먼저 정리해 멈춤/ObjectDisposedException 방지(종료 버튼과 동일 정리).
            this.FormClosing += Form1_FormClosing;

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
            GlobalVariables.prod_date = dateTimePicker1.Value.ToString("yyyyMMdd"); // Form3 자료수신용 초기 공유값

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
            // 종료 중이거나 폼이 이미 사라졌으면 즉시 반환 — 뒤의 form.Invoke 가 disposed Form1 을 건드리거나
            //   종료 중 Close() 와 데드락(멈춤) 나는 것을 원천 차단한다.
            if (_appClosing || IsDisposed || Disposing || !IsHandleCreated) return;
            try
            {
                DataReceivedHandler(this, sender, e);
            }
            catch (Exception ex)
            {
                if (_appClosing || IsDisposed || Disposing || !IsHandleCreated) return;
                try
                {
                    Invoke((MethodInvoker)delegate
                    {
                        textBox13.Text = "0.00";
                        textBox14.Text = "0.00";
                    });
                }
                catch { /* 종료 레이스: 폼이 그 사이 닫힘 — 무시 */ }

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

            string DB_con = ConnectionHelper.GetConnectionString("local"); // new_erp

            using (MySqlConnection conn2 = new MySqlConnection(DB_con))
            {
                conn2.Open();

                DataSet ds = new DataSet();
                // new_erp production_stock 기준(레거시 mc_production 대체). 개체번호(trace)+생산일 필터.
                // 가공번호 = PC번호 + 생산일(YYYYMMDD) + 그 날짜 발급순번(4자리, 0001부터). 레거시 채번식 재현.
                //   순번 = 같은 회사·생산일의 (삭제 안 된) 재고 중 이 행(id)까지의 누계. id 순으로 안정적.
                string sql = "select s.id, " +
                             // 가공번호: 저장된 production_no 우선, 없으면(구행) PC번호+생산일+그날 순번으로 계산.
                             "COALESCE(NULLIF(s.production_no,''), CONCAT(@pcno, DATE_FORMAT(s.produced_date,'%Y%m%d'), " +
                             " LPAD((select count(*) from production_stock x where x.company_id=s.company_id and x.produced_date=s.produced_date and x.delete_flag=0 and x.id<=s.id),4,'0'))) as proc_no, " +
                             "s.barcode, s.product_code, s.product_name, s.weight, s.trace_number, " +
                             "s.production_group, s.b_grade_flag, s.storage_type, " +
                             // 품목명: production_stock.product_name 은 비어있으므로 제품마스터(product_type.name)에서 조회해 목록 [3]에 노출.
                             "(select pt.name from product_type pt where pt.company_id=s.company_id and pt.product_type_code=s.product_code limit 1) as pt_name, " +
                             // 농가명: production_stock 자체엔 없으므로 개체번호(trace)로 작업지시 상세에서 조회해 목록 [5]에 노출.
                             "(select d.farmer_name from production_order_detail d where d.trace_number=s.trace_number limit 1) as farmer_name " +
                             "from production_stock s " +
                             "where s.company_id=@co and s.delete_flag=0 and s.trace_number=@prod_inum ";

                if (os_type == "2")
                {
                    // 냉동변환: 변환대상 표식 storage_conversion_type='냉동변환'으로 조회한다. 변환 전 대상은
                    //   production_group='자체생산'(원본)이라 production_group 로 거르면 대상이 안 뜬다. 변환 완료 여부
                    //   (production_group='냉동변환')는 아래 '완료' 표시로 구분. 날짜축=변환일(없으면 produced_date 폴백).
                    sql += "and s.storage_conversion_type='냉동변환' and (s.conversion_requested_date=@om_date or (s.conversion_requested_date is null and s.produced_date=@om_date)) ";
                }
                else if (os_type == "3")
                {
                    // 제품변환: 하단에 제품변환 생성분을 보여준다(과거 '냉동변환'으로 잘못 필터해 제품변환 산출물·부산물이
                    //   안 뜨던 버그 수정). 발행 시 production_group='제품변환'(os_type=3)으로 저장되는 것과 일치.
                    sql += "and s.production_group='제품변환' and s.produced_date=@om_date ";
                }
                else
                {
                    // 자체생산 하단 목록은 자체생산분만. 냉동변환·제품변환 산출물은 같은 trace 를 공유하므로 둘 다 제외해야
                    //   자체생산 지시서에 제품변환 갈비가 섞여 뜨지 않는다(과거엔 냉동변환만 제외해 제품변환이 샜다).
                    sql += "and (s.production_group is null or s.production_group not in ('냉동변환','제품변환')) and s.produced_date=@om_date ";
                }
                sql += "order by s.id desc";

                MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);
                adpt.SelectCommand.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(GlobalVariables.com_type));
                adpt.SelectCommand.Parameters.AddWithValue("@prod_inum", prod_inum);
                adpt.SelectCommand.Parameters.AddWithValue("@om_date", NewErpRepository.ToIsoDate(om_date));
                adpt.SelectCommand.Parameters.AddWithValue("@pcno", pc_no); // 가공번호 PC번호 접두

                adpt.Fill(ds, "test1");

                // [임시진단] 냉동변환 하단 목록 디버그 — 런타임 파라미터와 조회 건수 기록. 원인 확정 후 제거.
                try
                {
                    string _dbgPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "list_view_debug.log");
                    System.IO.File.AppendAllText(_dbgPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] os_type={os_type} co={ErpApiClient.ResolveCompanyId(GlobalVariables.com_type)} prod_inum=[{prod_inum}] om_date={NewErpRepository.ToIsoDate(om_date)} rows={ds.Tables[0].Rows.Count}\r\n");
                }
                catch { }

                for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    string bc = ds.Tables[0].Rows[i]["barcode"].ToString();

                    ListViewItem lvi = new ListViewItem((i + 1).ToString());
                    lvi.Name = bc;                                                           // 바코드는 삭제/전환/선택 키로 보관(화면 미표시). SubItems[1]은 가공번호 표시용.
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["proc_no"].ToString());            // [1] 가공번호 = ERP 재고 id(erp_stock_item_id, 레거시 PK). 미전송이면 로컬 id 폴백
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["product_code"].ToString());       // [2] 제품코드
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["pt_name"].ToString());            // [3] 품목명(제품마스터 name)
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["weight"].ToString());             // [4] 중량
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["farmer_name"].ToString());         // [5] 농가명(작업지시 상세에서 조회)

                    string result = bc.Length >= 5 ? bc.Substring(bc.Length - 5, 4) : bc;

                    lvi.SubItems.Add(result);                                                 // [6]
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["trace_number"].ToString());       // [7] 개체번호

                    // "완료"는 실제 냉동 변환된 것(storage_type='frozen')만 — production_group='냉동변환'은 요청(대상)에도
                    //   붙어 목록 전체가 완료로 뜨던 버그. 냉동으로 바뀐 재고만 완료로 표시.
                    if (os_type == "2" && ds.Tables[0].Rows[i]["storage_type"].ToString() == "frozen")
                    {
                        lvi.SubItems.Add("완료");
                    }

                    lvi.Tag = ds.Tables[0].Rows[i]["b_grade_flag"].ToString();

                    if (ds.Tables[0].Rows[i]["b_grade_flag"].ToString() == "1")
                    {
                        lvi.BackColor = Color.Tomato;
                    }
                    else
                    {
                        lvi.BackColor = Color.White;
                    }

                    if (bc == prod_id)
                    {
                        lvi.EnsureVisible();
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
                selected_branch_id = selectedData.CustomProperty3; // 도체 지점 → 회색 판정용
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

            // [임시진단] 클릭 경로 추적 — 어디까지 도달하는지 click_debug.log 에 기록. 원인 확정 후 제거.
            Action<string> _clk = _m => { try { System.IO.File.AppendAllText(
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "click_debug.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {_m}\r\n"); } catch { } };
            _clk($"CLICK value1=[{value1}] value3=[{value3}] os_type={os_type}");

            if (os_type == "2")
            {
                // 냉동변환 대상 제품을 ACC에서 받아 로컬에 upsert — 다른 라벨기에서 찍은 제품도 뜨게(그 PC 로컬엔 없으므로).
                //   변환일(=화면 날짜)로 조회. 실패해도 발행을 막지 않도록 격리(로컬에 있던 분만 뜸).
                //   ⚠️제품변환(os_type=3)은 여기서 동기화하지 않는다 — conversion-products('제품변환')는 변환 "대상(짝갈비 등 원료)"을
                //     반환하는데 그걸 production_group='제품변환'으로 넣으면 하단 목록에 원료(짝갈비)가 뜨고 냉동 원료 땐 탭이 냉동으로 바뀐다.
                try
                {
                    string _convDate = NewErpRepository.ToIsoDate(dateTimePicker1.Value.ToString("yyyyMMdd"));
                    // 같은 날짜는 이미 로컬에 받아놨으므로 재동기화 생략(매 클릭 전체 재다운로드/재upsert 가 느림의 원인).
                    //   → 그 날짜 첫 클릭만 1회 동기화, 이후 클릭은 로컬 조회만 = 즉시.
                    if (_convDate != _lastConvSyncDate)
                    {
                        _clk("before-sync");
                        var _convRepo = new NewErpRepository(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type);
                        // UI 스레드에서 async 를 .GetResult() 로 직접 블로킹하면 내부 await(UI 컨텍스트 복귀)가 교착될 수 있어
                        //   스레드풀로 오프로드(냉동전환 ConvertFrozenAsync 의 Task.Run 패턴과 동일). 교착 방지.
                        System.Threading.Tasks.Task.Run(() => _convRepo.SyncConversionProductsAsync("냉동변환", _convDate)).GetAwaiter().GetResult();
                        _lastConvSyncDate = _convDate;
                        _clk("after-sync-ok");
                    }
                    else { _clk("sync-skip(cached)"); }
                }
                catch (Exception _ex) { _clk("sync-threw: " + _ex.Message); Console.WriteLine("냉동변환 제품 동기화 실패: " + _ex); }

                _clk("before-button6");
                EventArgs args = new EventArgs();
                button6_Click(sender, args);
                _clk("after-button6");

                weight_type = "2";
                textBox13.ReadOnly = false;
                textBox13.BackColor = Color.White;
                this.button10.BackColor = Color.YellowGreen;
                this.button9.BackColor = Color.Gainsboro;
                textBox13.Focus();
                _clk("end-os2-block");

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

                using (MySqlConnection conn = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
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
                        // new_erp: 제품 선택 버튼 — product_type 조회(레거시 mc_product/mc_productpart 대체).
                        //   부위(md)는 작업지시에 없고 화면 버튼 클릭으로 선택 → 부위 필터 없음.
                        //   등급(작업지시 = textBox2.Tag)+냉장/냉동(버튼 종류)으로만 필터. 등급은 grade_label/grade_code 관용 매칭.
                        string _co = ErpApiClient.ResolveCompanyId(GlobalVariables.com_type);
                        string _grade = textBox2.Tag == null ? "" : textBox2.Tag.ToString();
                        // 등급 정규화 — 작업지시 등급 "1++B"(육질+육량 A/B/C)에서 끝 육량등급을 떼어 "1++"로. 제품 grade_label 과 매칭.
                        string _gradeNorm = _grade.Trim();
                        if (_gradeNorm.Length > 1)
                        {
                            char _last = char.ToUpper(_gradeNorm[_gradeNorm.Length - 1]);
                            if (_last == 'A' || _last == 'B' || _last == 'C')
                                _gradeNorm = _gradeNorm.Substring(0, _gradeNorm.Length - 1);
                        }
                        // 축종 — 작업지시 제품명(textBox1: "한우거세"/"한우암소")에서 성별 도출 → product_type.livestock_type(castrated/female).
                        // 축종(성별). textBox1 = "거세"/"암소"/"비거세". "비거세"가 "거"를 포함하므로 암→비거→거 순.
                        //   ★ 서버에 거세·비거세 제품이 둘 다 livestock_type='castrated' 로 등록돼 있어 livestock_type 만으론 못 가린다.
                        //     → 거세는 이름에서 '비거세' 제외, 비거세는 '비거세'만 매칭(아래 WHERE).
                        string _prodName = textBox1.Text ?? "";
                        string _sex = _prodName.Contains("암") ? "female"
                            : (_prodName.Contains("비거") ? "bull"
                            : (_prodName.Contains("거") ? "castrated" : ""));

                        sql = "SELECT product_type_code AS pro_code, name AS pro_name, part_code AS part_code, " +
                            " COALESCE(NULLIF(primary_label_product_name,''), name) AS pro_labelname01, " +
                            " CASE WHEN storage_type='frozen' THEN '02' ELSE '01' END AS cu_code, sort_order " +
                            " FROM product_type WHERE company_id=@co AND is_active=1 ";

                        bool gradeUsed = false;
                        if (textBox2.Text == "재공품" || textBox2.Text == "가공품")
                        {
                            // 재공품/가공품 — 등급/축종 무관, 전 부위 표시(작업자가 버튼 클릭으로 부위 선택)
                        }
                        else
                        {
                            // 축종(성별) — 전 버튼 공통. 거세/비거세가 둘 다 castrated 라 이름으로 구분. 미분류(NULL)는 통과(과잉제외 방지).
                            if (_sex == "female") sql += " AND (livestock_type='female' OR livestock_type IS NULL) ";
                            else if (_sex == "castrated") sql += " AND (livestock_type='castrated' OR livestock_type IS NULL) AND name NOT LIKE '%비거세%' ";
                            else if (_sex == "bull") sql += " AND name LIKE '%비거세%' ";
                            if (type == "1" || type == "2")
                            {
                                // 냉장(1)/냉동(2) = 정육. 등급 정확일치 + 보관구분 + 부산물 제외.
                                //   등급키(_grade)는 Form3에서 이미 형식화됨(1++는 "1++(9)", 그 외 육질) → 정확일치해야
                                //   1++(9) 도체는 1++(9) 제품만 뜬다(옛 체계 plain "1++"·다른 마블링 1++(7/8) 제외).
                                if (_gradeNorm != "") { sql += " AND grade_label=@grade "; gradeUsed = true; }
                                sql += (type == "1") ? " AND storage_type='chilled' " : " AND storage_type='frozen' ";
                                sql += " AND (part_type IS NULL OR part_type <> 'byproduct') ";
                            }
                            else if (type == "3")
                            {
                                // 부산물 — part_type='byproduct' + 육질등급 정확일치(부산물도 도체 육질등급을 따름).
                                //   부산물 제품마스터에도 1++(9)/(8)/(7) 변형이 있어(ACC 확인) 정육과 동일하게 전체 등급("1++(9)")으로
                                //   정확일치한다. (옛 주석의 'plain 1++ 매칭'은 사실과 달라 마블링이 라벨에서 깎이던 버그였음.)
                                sql += " AND part_type = 'byproduct' ";
                                if (_gradeNorm != "") { sql += " AND grade_label=@grade "; gradeUsed = true; }
                            }
                            // type "4"(함박) 등: 추가 필터 없음(기존 동작 유지)
                        }
                        sql += " ORDER BY sort_order ASC, product_type_code ASC ";

                        MySqlCommand prodCmd = new MySqlCommand(sql, conn);
                        prodCmd.Parameters.AddWithValue("@co", _co);
                        if (gradeUsed) prodCmd.Parameters.AddWithValue("@grade", _gradeNorm);
                        MySqlDataAdapter adpt = new MySqlDataAdapter(prodCmd);
                        adpt.Fill(ds, "product_type");

                        // 기본생산 스펙 로드 — 이 지점(prod_area)×등급에 '생산할 부위'+보관형태. 스펙에 없거나
                        //   보관형태가 다른 부위 버튼은 아래 루프에서 회색 처리한다. 재공품/가공품·등급없음은 미적용.
                        //   스펙이 한 건도 없으면(미설정) 회색 처리 안 함(기존 동작 유지).
                        // 일반색 대상 집합 = 기본생산 스펙 ∪ 그날 생산예약(요청제품). "부위코드|보관형태(chilled/frozen)".
                        //   여기에 없는(스펙에도 없고 예약에도 없는) 부위·보관형태 버튼을 회색 처리한다.
                        HashSet<string> normalKeys = new HashSet<string>();
                        bool applyGray = _grade != "" && textBox2.Text != "재공품" && textBox2.Text != "가공품";
                        if (applyGray)
                        {
                            // 기본생산 스펙 — 지점 지정 + 회사공통(branch_id NULL) 둘 다 포함(부위별 폴백).
                            //   지점은 선택한 작업지시(도체)의 branch_id(웹 ERP와 동일). 없으면 회사공통만.
                            string specSql = "SELECT part_code, storage_type FROM product_basic_list " +
                                "WHERE company_id=@co AND grade=@gr AND (branch_id=@br OR branch_id IS NULL)";
                            using (MySqlCommand specCmd = new MySqlCommand(specSql, conn))
                            {
                                specCmd.Parameters.AddWithValue("@co", _co);
                                specCmd.Parameters.AddWithValue("@gr", _grade);
                                specCmd.Parameters.AddWithValue("@br", string.IsNullOrEmpty(selected_branch_id) ? (object)DBNull.Value : selected_branch_id);
                                using (MySqlDataReader specR = specCmd.ExecuteReader())
                                {
                                    while (specR.Read())
                                    {
                                        string pc = specR["part_code"]?.ToString() ?? "";
                                        string stt = specR["storage_type"]?.ToString() ?? "";
                                        if (pc != "") normalKeys.Add(pc + "|" + stt);
                                    }
                                }
                            }
                            // 기본 스펙이 하나도 없으면(미설정) 회색 판정 자체를 끈다(전부 회색 되는 사고 방지).
                            if (normalKeys.Count == 0) applyGray = false;
                        }
                        if (applyGray)
                        {
                            // 생산예약(요청제품) — 예약된 (부위,보관형태)도 일반색 대상에 합류(기본 ∪ 예약). 생산일=달력 날짜.
                            //   지점은 선택한 작업지시(도체)의 branch_id(웹 ERP와 동일).
                            string prodDate = dateTimePicker1.Value.ToString("yyyy-MM-dd");
                            string resSql = "SELECT part_code, storage_type FROM production_reservation " +
                                "WHERE company_id=@co AND production_date=@pd AND grade=@gr AND (branch_id=@br OR branch_id IS NULL)";
                            using (MySqlCommand resCmd = new MySqlCommand(resSql, conn))
                            {
                                resCmd.Parameters.AddWithValue("@co", _co);
                                resCmd.Parameters.AddWithValue("@pd", prodDate);
                                resCmd.Parameters.AddWithValue("@gr", _grade);
                                resCmd.Parameters.AddWithValue("@br", string.IsNullOrEmpty(selected_branch_id) ? (object)DBNull.Value : selected_branch_id);
                                using (MySqlDataReader resR = resCmd.ExecuteReader())
                                {
                                    while (resR.Read())
                                    {
                                        string pc = resR["part_code"]?.ToString() ?? "";
                                        string stt = resR["storage_type"]?.ToString() ?? "";
                                        if (pc != "") normalKeys.Add(pc + "|" + stt);
                                    }
                                }
                            }
                        }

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

                                // 기본 색: 냉동(02)=파랑, 냉장(01)=검정.
                                bool isFrozen = ds.Tables[0].Rows[i]["cu_code"].ToString() == "02";
                                foundButton.ForeColor = isFrozen ? Color.Blue : Color.Black;

                                // 일반색 대상(기본생산 스펙 ∪ 예약)에 없으면 회색 — 스펙에도 없고 예약도 안 된 부위/보관형태.
                                //   part_code 가 비면(특수/재공 등) 판정 불가로 회색 처리하지 않는다.
                                if (applyGray)
                                {
                                    string partCodeRow = ds.Tables[0].Rows[i]["part_code"]?.ToString() ?? "";
                                    string storageRow = isFrozen ? "frozen" : "chilled";
                                    if (partCodeRow != "" && !normalKeys.Contains(partCodeRow + "|" + storageRow))
                                    {
                                        foundButton.ForeColor = Color.Silver; // 살짝 회색(비대상 부위)
                                    }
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
                ShutdownSafely();
                // 백그라운드 동기화 Task.Run / 시리얼 스레드가 남아 메시지 루프 종료를 막아도 프로세스를 확실히 내린다.
                //   Application.Exit() 는 멈춘 스레드를 기다리다 '안 꺼지고 멈춤' 날 수 있어 Environment.Exit 로 강제 종료.
                Environment.Exit(0);
            }
        }

        /// <summary>종료 전 공용 정리 — 타이머 정지·시리얼 수신 이벤트 해제·포트 닫기. 순서가 중요:
        /// (1) 플래그로 수신 스레드 선차단 (2) 타이머 정지로 재연결 차단 (3) 이벤트 해제 후 포트 닫기.
        /// 이벤트를 먼저 떼지 않고 Close() 하면 in-flight Invoke 와 데드락(멈춤)·disposed 접근이 난다.</summary>
        private void ShutdownSafely()
        {
            _appClosing = true;
            try { scaleWatchTimer?.Stop(); } catch { }
            try { idleTimer?.Stop(); } catch { }
            try { idleTimer2?.Stop(); } catch { }
            try
            {
                if (_serialPort != null)
                {
                    _serialPort.DataReceived -= SerialPort_DataReceived;
                    _serialPort.ErrorReceived -= serialPort_ErrorReceived;
                    if (_serialPort.IsOpen) _serialPort.Close();
                    _serialPort.Dispose();
                    _serialPort = null;
                }
            }
            catch (Exception ex) { WriteLog(logFilePath, $"[{DateTime.Now}] 종료 정리 오류(무시) : {ex.Message}"); }
        }

        /// <summary>창 [X]/닫기 종료 경로 — 종료 버튼과 동일하게 백그라운드 자원을 먼저 정리한 뒤 닫히게 한다.</summary>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            ShutdownSafely();
        }

        private void button9_Click(object sender, EventArgs e)
        {
            weight_type = "1";
            textBox13.ReadOnly = true;
            textBox13.BackColor = Color.White;
            this.button9.BackColor = Color.YellowGreen;
            this.button10.BackColor = Color.Gainsboro;
            // 계량 전환 시 정중량에서 입력한 값이 textBox14(인쇄 캡처원)에 남아 그대로 계속 찍히는 문제 방지 —
            //   즉시 0 으로 비운다(watch 타이머의 초기화와 동일). 저울값은 수신 시 textBox13→textBox14 로 다시 채워진다.
            textBox13.Text = "0.00";
            textBox14.Text = "0.00";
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

            // 빈 목록이면 TopItem 이 null → NRE. 항목이 있을 때만 스크롤.
            if (listView1.Items.Count > 0 && listView1.TopItem != null)
            {
                // 현재 스크롤 위치에서 일정 수치만큼 내리기
                int newTopIndex = Math.Max(0, listView1.TopItem.Index - scrollAmount);
                listView1.TopItem = listView1.Items[newTopIndex];
            }
        }

        private void button34_Click(object sender, EventArgs e)
        {

            int scrollAmount = 5;

            // 빈 목록이면 TopItem 이 null → NRE. 항목이 있을 때만 스크롤.
            if (listView1.Items.Count > 0 && listView1.TopItem != null)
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
            // 날짜만 하루 감소 — 마감체크/동기화/화면갱신은 dateTimePicker1_ValueChanged 가 처리한다(중복 실행 방지).
            dateTimePicker1.Value = dateTimePicker1.Value.AddDays(-1);
        }

        private void button36_Click(object sender, EventArgs e)
        {
            // 날짜만 하루 증가 — 실제 처리는 ValueChanged 가 담당(중복 실행 방지).
            dateTimePicker1.Value = dateTimePicker1.Value.AddDays(1);
        }

        // 날짜 동기화 재진입 가드 — 동기화 중 날짜가 또 바뀌면 pending 표시만 하고, 끝난 뒤 최신 날짜로 한 번 더 돈다(coalesce).
        private bool _dateSyncing = false;
        private bool _dateSyncPending = false;

        private async void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            string da_date = dateTimePicker1.Value.ToString("yyyy-MM-dd");

            // 마감(04 원료육구입) 체크 — 켤 때 받아 적재한 로컬 production_closing 대조(ACC closing_run posted 기반).
            //   레거시 ba_dailyend 는 더 이상 채워지지 않아(CopyData 폐기) production_closing 으로 교체. 빠른 로컬 쿼리라 UI 스레드에서 수행.
            //   ★ try/catch 로 감싼다 — 테이블 미생성(스키마 미배포)·조회 오류가 이 핸들러를 터뜨리면 뒤의 set_order(자동 자료수신)가
            //     아예 안 돌아 날짜를 옮겨도 아무것도 안 뜬다. 마감 체크 실패는 fail-open(미마감 취급)으로 두고 수신은 계속 진행한다.
            try
            {
                using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                {
                    sqlServerConnection.Open();

                    string query = "SELECT closing_date from production_closing where closing_date = @da and category = '04' ";

                    MySqlCommand command = new MySqlCommand(query, sqlServerConnection);
                    command.Parameters.AddWithValue("@da", da_date);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        end_check = reader.HasRows ? "end" : "";
                    }

                    sqlServerConnection.Close();
                }
            }
            catch (Exception _endEx)
            {
                end_check = ""; // 마감정보 조회 실패 → 미마감 취급(수신/생산 차단 안 함)
                WriteLog(logFilePath, $"[{DateTime.Now}] 마감체크(production_closing) 오류(무시) : {_endEx.Message}");
            }

            // Form3 '자료수신' 등이 클릭 시점의 최신 날짜를 쓸 수 있도록 공유값 갱신.
            GlobalVariables.prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");

            // 이미 동기화가 진행 중이면 pending 만 세우고 반환(진행 중 sync 완료 후 최신 날짜로 재동기화).
            if (_dateSyncing) { _dateSyncPending = true; return; }
            _dateSyncing = true;
            try
            {
                do
                {
                    _dateSyncPending = false;
                    // 날짜는 UI 스레드에서 캡처해 넘긴다(백그라운드에서 컨트롤 접근 금지).
                    string prodDateIso = dateTimePicker1.Value.ToString("yyyy-MM-dd");
                    // 네트워크 동기화는 UI 스레드 밖에서 — 화면 멈춤 방지.
                    await Task.Run(() => set_order(prodDateIso));
                    // 과거: 여기서 list_view_set("","") 로 발급목록을 비우고 textBox15~18(업체/농가/개체/도체)도 비웠는데,
                    //   ValueChanged 는 프로그램 시작 직후에도(초기 동기화) 발생한다. 그 비동기 동기화가 늦게 끝나면
                    //   사용자가 방금 클릭한 작업지시의 필드/발급목록을 몇 초 뒤에 지워버리는 버그가 있었다
                    //   (지시서 선택 → 제품 1개 떴다가 사라짐). 선택 맥락은 지시서 클릭(line 977)·발급(line 2127 등)에서
                    //   list_view_set 으로 다시 채워지므로 여기서 강제로 비우지 않는다.
                } while (_dateSyncPending);
                // 달력 날짜가 바뀌면 열려있는 작업지시 창(Form3)도 갱신 — 단 루프의 모든 (대기)동기화가 끝난 뒤
                //   '최종' 날짜로 한 번만. 루프 안에서 매 반복 갱신하면, 진행 중이던 옛 날짜 iteration 이 옛 날짜로
                //   갱신해 목록이 (예: 10/1→10/20) 깜빡인다. 최종 dateTimePicker1 값으로만 반영한다.
                if (form3 != null && !form3.IsDisposed)
                    form3.RefreshForDate(dateTimePicker1.Value.ToString("yyyyMMdd"));
            }
            finally
            {
                _dateSyncing = false;
            }
        }

        // 선택 생산일(prodDateIso="yyyy-MM-dd") 기준 서버→로컬 동기화. 백그라운드 스레드에서 호출되므로
        //   컨트롤(dateTimePicker) 을 참조하지 않고 넘겨받은 날짜만 쓴다.
        private void set_order(string prodDateIso)
        {
            // 날짜 변경 시 백그라운드 동기화 — 시작/완료를 로그로 남겨 '아직 도는 중'인지 진단할 수 있게 한다
            //   (작업지시서를 너무 빨리 열면 이 동기화 전이라 목록이 빈다 → 완료 로그 시각으로 구분).
            WriteLog(logFilePath, $"[{DateTime.Now}] set_order 시작 : {prodDateIso}");
            // new_erp: 작업지시 동기화(레거시 erp→local mc_ordermain/ordersub 복사 대체).
            try
            {
                NewErpRepository.RunFullSync(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type, NewErpRepository.ToIsoDate(prodDateIso));
            }
            catch (Exception _soEx)
            {
                WriteLog(logFilePath, $"[{DateTime.Now}] set_order 오류 : {_soEx.Message}");
            }

            // new_erp: 중량수정 동기화 — 선택 생산일(달력)의 중량 보정건을 로컬 재고 중량에 반영.
            //   (production_stock_processing 은 수정 발생일이라, 서버가 production_stock 과 조인해 생산일로 판정한다.)
            try
            {
                NewErpRepository.RunWeightEditSync(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type, prodDateIso);
            }
            catch (Exception _weEx)
            {
                WriteLog(logFilePath, $"[{DateTime.Now}] 중량수정 동기화 오류 : {_weEx.Message}");
            }

            // new_erp: 제품정정 동기화 — 선택 생산일의 '제품오발급 정정 대기'건을 가공번호로 찾아 제품코드/바코드를
            //   재생성하고 새 바코드를 서버로 되돌린다(중량수정과 동일 시점). 물리 라벨은 작업자가 수동 재출력.
            try
            {
                NewErpRepository.RunProductEditSync(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type, prodDateIso);
            }
            catch (Exception _peEx)
            {
                WriteLog(logFilePath, $"[{DateTime.Now}] 제품정정 동기화 오류 : {_peEx.Message}");
            }

            // new_erp: 생산예약(요청제품) 동기화 — 선택 생산일의 요청 부위+보관을 로컬에 반영(부위 버튼 일반색 대상).
            try
            {
                NewErpRepository.RunReservationSync(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type, prodDateIso);
            }
            catch (Exception _rvEx)
            {
                WriteLog(logFilePath, $"[{DateTime.Now}] 생산예약 동기화 오류 : {_rvEx.Message}");
            }
            WriteLog(logFilePath, $"[{DateTime.Now}] set_order 완료 : {prodDateIso}");
            return;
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
                string prod_id = e.Item.Name; // 바코드 키(SubItems[1]은 이제 가공번호 표시용)

                prod_id_set = prod_id;

                using (MySqlConnection conn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
                {
                    conn2.Open();

                    DataSet ds = new DataSet();
                    // new_erp: prod_id = 바코드. 발급 시 저장한 co_code(counterparty_legacy_code)/도체번호(carcass_no) 스냅샷 조회.
                    string sql = "select counterparty_legacy_code as co_code, carcass_no as prod_dnum from production_stock where barcode = '" + prod_id + "' and delete_flag=0 limit 1";
                    MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);


                    adpt.Fill(ds, "production_stock");

                    if (ds.Tables[0].Rows.Count > 0)
                    {

                        if (weight_type == "2") {
                            textBox13.Text = e.Item.SubItems[4].Text;
                            textBox14.Text = e.Item.SubItems[4].Text;
                        }

                        // 업체코드/도체번호 — 변환대상 ACC 동기화분은 counterparty_legacy_code/carcass_no 가 비어있을 수 있다
                        //   (conversion-products 엔드포인트가 그 두 필드를 안 내려줌). 빈값이면 작업지시 선택 때 채워둔
                        //   textBox15/18 값을 덮어쓰지 않는다 → 하단 제품 클릭 후 "잘못된 업체코드" 오류 방지.
                        string _coCode = ds.Tables[0].Rows[0]["co_code"].ToString();
                        string _prodDnum = ds.Tables[0].Rows[0]["prod_dnum"].ToString();
                        if (!string.IsNullOrWhiteSpace(_coCode)) textBox15.Text = _coCode;
                        textBox16.Text = e.Item.SubItems[5].Text;
                        textBox17.Text = e.Item.SubItems[7].Text;
                        if (!string.IsNullOrWhiteSpace(_prodDnum)) textBox18.Text = _prodDnum;

                        textBox9.Text = e.Item.SubItems[2].Text;
                        textBox10.Text = e.Item.SubItems[3].Text;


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

        private async void button22_Click(object sender, EventArgs e) //삭제 버튼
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
            string proc_no_display = ""; // 가공번호(확인창 표시용 — 실제 삭제 키는 바코드 prod_id)

            if (listView1.SelectedItems.Count > 0)
            {
                ListViewItem selected = listView1.SelectedItems[0];
                prod_id = selected.Name; // 바코드 키(SubItems[1]은 이제 가공번호 표시용)
                proc_no_display = selected.SubItems[1].Text; // 가공번호
            }
            else
            {
                prod_id = prod_id_set;
            }

            string write_name = GlobalVariables.user_name;

            using (CustomMessageBoxForm customMessageBox = new CustomMessageBoxForm((proc_no_display != "" ? proc_no_display : prod_id) + "를 삭제하시겠습니까?"))
            {
                customMessageBox.StartPosition = FormStartPosition.CenterScreen;
                DialogResult result = customMessageBox.ShowDialog();

                if (result != DialogResult.OK)
                    return;
            }

            // ── new_erp 삭제(레거시 erp/erp2/local 대체) — prod_id 는 바코드(subitem[1]) ──
            try
            {
                var _repo = new NewErpRepository(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type);
                // ★ Task.Run(백그라운드) — UI 스레드에서 직접 .GetResult() 하면 데드락(영구 멈춤).
                await Task.Run(() => _repo.DeleteLabelAsync(prod_id, null, write_name));
            }
            catch (Exception _ex)
            {
                Console.WriteLine("new_erp 삭제 실패: " + _ex);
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
                // new_erp: 제품 기초정보(단가/생산제한/이미생산수/소비기한일수) — 레거시 mc_product/productpart/period 조인 대체.
                //   pe_day(소비기한 일수)는 유통기한 기간 마스터(product_type.shelf_life_period_code→production_shelf_life_period.days)에서 동기화됨.
                var _basicRepo = new NewErpRepository(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type);
                if (!_basicRepo.LoadProductBasics(pro_code, om_date2, prod_inum,
                        out string _unitCost, out int _prodQtyLimit, out int _producedCount, out int _shelfLifeDays))
                {
                    alert_box alert_box = new alert_box("제품이 조회되지 않습니다.");
                    alert_box.StartPosition = FormStartPosition.CenterScreen; // 화면 중앙에 폼을 위치시킵니다.
                    alert_box.ShowDialog();
                    return;
                }
                prod_punitcost = _unitCost;
                prod_scost = "0"; // 레거시 pro_camount — new_erp 미보유(#if false 경로에서만 사용)
                prop_qty = _prodQtyLimit.ToString();
                prod_qty = _producedCount.ToString();
                pe_day = _shelfLifeDays;
            }
            catch (Exception ex)
            {
                // 로그를 작성할 내용
                string logMessage = $"[{DateTime.Now}] 제품 기초정보 오류 : {ex} ";

                // 로그를 파일에 쓰기
                WriteLog(logFilePath, logMessage);

                // 기초정보(단가/소비기한)를 못 읽으면 이후 원가계산(Convert.ToDouble)·만료일 계산이 깨진다.
                //   잘못된 값으로 발급/인쇄하지 말고 사용자에게 알리고 중단한다.
                alert_box alert_box = new alert_box("제품 기초정보 조회 중 오류가 발생했습니다. 다시 시도해 주세요.");
                alert_box.StartPosition = FormStartPosition.CenterScreen;
                alert_box.ShowDialog();
                return;
            }

            DateTime newperiod = period.AddDays(pe_day-1);
            string prod_period = newperiod.ToString("yyyyMMdd");

            if (listView1.SelectedItems.Count > 0 && os_type == "2")
            { //선택된 제품이 있을경우 (냉동변환)

                ListViewItem selected = listView1.SelectedItems[0];
                // 첫 번째 서브 아이템 (인덱스 0부터 시작)
                string prod_id = selected.Name; // 바코드 키(SubItems[1]은 이제 가공번호 표시용)

                try
                {
                    using (MySqlConnection sqlServerConnection = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
                    {
                        sqlServerConnection.Open();

                        // new_erp: prod_id(subitem[1]) 는 바코드. 존재확인 겸 barcode 획득.
                        string query = "SELECT barcode from production_stock where barcode = @bc and delete_flag=0 limit 1 ";

                        MySqlCommand command = new MySqlCommand(query, sqlServerConnection);
                        command.Parameters.AddWithValue("@bc", prod_id);

                        using (MySqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.Read()) // 데이터가 있는지 확인
                            {
                                barcode = reader["barcode"].ToString();

                                // ── new_erp 냉동전환(레거시 erp/erp2 이중쓰기 대체) ──
                                try
                                {
                                    var _repo = new NewErpRepository(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type);
                                    // 누른 제품버튼의 냉동 제품코드(같은 제품의 냉동 변형) — 바코드는 그대로, product_code 만 이걸로 교체.
                                    //   textBox9 은 UI 컨트롤이라 Task.Run 람다 안에서 읽으면 크로스스레드 오류 → UI 스레드에서 미리 읽어 넘긴다.
                                    string _newProdCode = textBox9.Text;
                                    // ★ Task.Run(백그라운드) — UI 스레드에서 직접 .GetResult() 하면 데드락(영구 멈춤).
                                    await Task.Run(() => _repo.ConvertFrozenAsync(barcode, _newProdCode));
                                }
                                catch (Exception _ex) { Console.WriteLine("new_erp 냉동전환 실패: " + _ex); }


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
                // 소비기한(유통기한) 일수가 없으면 만료일이 '생산일-1일'로 잘못 계산되어 식품 라벨에 틀린 소비기한이 찍힌다.
                //   기초설정에서 유통기한을 등록하도록 발급을 차단한다(냉동변환은 서버가 재계산하므로 이 분기 밖).
                if (pe_day <= 0)
                {
                    alert_box peAlert = new alert_box("이 제품은 소비기한(유통기한) 일수가 설정되지 않았습니다.\n기초설정에서 유통기한을 등록한 뒤 발행해 주세요.");
                    peAlert.StartPosition = FormStartPosition.CenterScreen;
                    peAlert.ShowDialog();
                    return;
                }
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
                        // 수량(prod_qty/prop_qty)이 비어 파싱 안 되는 경우(부산물 등 계획수량 미추적) — 초과검사만
                        //   건너뛰고 발행은 진행한다. (기존: 여기서 조용히 return → 부산물이 알림도 없이 발행 안 되던 버그)
                        string logMessage = $"[{DateTime.Now}] info : 수량 미추적(부산물 등) — 생산수량 초과검사 건너뜀";
                        WriteLog(logFilePath, logMessage);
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

                    // new_erp: 로컬 식별자 = 바코드(subitem[1]). 레거시 mc_production prod_id 채번 제거 → 아래에서 prod_id_set = barcode.
                    string prod_id = "";

                    // 바코드 순번(prod_num): 같은 생산일자·제품코드로 발급된 라벨 수 + 1 (new_erp production_stock 기준).
                    //   ※ delete_flag 는 세지 않는다(삭제된 행도 카운트) — uq_stock_barcode 유니크키가 (company_id, barcode) 로
                    //     소프트삭제를 무시하므로, 삭제된 번호를 재사용하면 삭제행의 바코드와 충돌(Duplicate entry)한다.
                    //     삭제분까지 세어 번호를 재사용하지 않으면 바코드가 항상 유일해진다.
                    string prod_num = "";

                    using (MySqlConnection sqlServerConnection = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
                    {
                        sqlServerConnection.Open();

                        string query = "SELECT count(*) as cnt from production_stock where produced_date = @pd AND product_code = @pc";

                        MySqlCommand command = new MySqlCommand(query, sqlServerConnection);
                        command.Parameters.AddWithValue("@pd", NewErpRepository.ToIsoDate(om_date2));
                        command.Parameters.AddWithValue("@pc", pro_code);

                        object pro_cnt = command.ExecuteScalar();
                        long incrementedNum = long.Parse(pro_cnt.ToString()) + 1;

                        // 4자리 숫자로 고정
                        prod_num = incrementedNum.ToString("D4");

                    }

                    // 가공번호(production_no) 채번 = PC번호 + 생산일(YYYYMMDD) + 그 날짜 발급순번(4자리, 0001부터).
                    //   순번 = 같은 회사·생산일의 (삭제 안 된) 재고 수 + 1. DB production_no 컬럼에 저장.
                    string production_no = "";
                    using (MySqlConnection pnConn = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
                    {
                        pnConn.Open();
                        // delete_flag 미포함(삭제분도 카운트) — 바코드 순번과 동일 정책으로 번호 재사용/충돌 방지.
                        MySqlCommand pnCmd = new MySqlCommand(
                            "SELECT count(*) as cnt from production_stock where company_id=@co AND produced_date=@pd", pnConn);
                        pnCmd.Parameters.AddWithValue("@co", ErpApiClient.ResolveCompanyId(GlobalVariables.com_type));
                        pnCmd.Parameters.AddWithValue("@pd", NewErpRepository.ToIsoDate(om_date2));
                        long pnSeq = long.Parse(pnCmd.ExecuteScalar().ToString()) + 1;
                        production_no = pc_no + om_date2 + pnSeq.ToString("D4");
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
                    // 제품마스터 단가가 비어있을(DBNull→"") 수 있어 Convert.ToDouble 는 FormatException 을 던진다 → TryParse 로 안전화(없으면 0).
                    double.TryParse(prod_punitcost, out double prod_punitcost_num);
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

                    prod_id_set = barcode; // new_erp: 로컬 식별자 = 바코드(삭제/조회 키)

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

                        // ── new_erp 발급(레거시 erp/erp2 이중쓰기 + 로컬 mc_production 대체) ──
                        try
                        {
                            var _repo = new NewErpRepository(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type);
                            // 가공구분(os_type→work_method) — 작업지시 해석·가공구분 양쪽에 쓴다. 같은 trace 에 자체생산·제품변환 지시서가
                            //   함께 있을 때(제품변환은 짝갈비 trace 공유) os_type 에 맞는 지시서를 골라야 산출물이 올바른 지시서에 붙는다.
                            //   안 그러면 raw_meat_record_id 가 자체생산 지시서를 가리켜 산출물이 자체생산으로 분류된다(POS·지시서 목록).
                            string _wm = (os_type == "3" ? "제품변환" : (os_type == "2" ? "냉동변환" : (os_type == "4" ? "임가공" : "자체생산")));
                            int _rid, _pid, _agem; _repo.ResolveWorkOrderByTrace(prod_inum, _wm, out _rid, out _pid, out _agem);
                            // ★ Task.Run(백그라운드) — UI 스레드에서 직접 .GetResult() 하면 데드락(영구 멈춤).
                            //   컨트롤(checkBox1) 값은 백그라운드에서 접근 불가(cross-thread) → UI 스레드에서 미리 캡처.
                            bool _bGradeFlag = checkBox1.Checked;
                            await Task.Run(() => _repo.IssueLabelAsync(new IssueRequest
                            {
                                ComType = GlobalVariables.com_type,
                                Barcode = barcode,
                                RawMeatRecordId = _rid,
                                ProductCode = pro_code,
                                WeightKg = Convert.ToString(prod_weight),
                                ProducedDate = NewErpRepository.ToIsoDate(om_date2),
                                PlantId = _pid,
                                ProductReportCode = _repo.ResolveReportNumber(pro_code, _pid), // 품목보고번호(제품×가공장)
                                IssuedBy = GlobalVariables.user_name,
                                ShelfLifeDays = pe_day > 0 ? pe_day : (int?)null, // 소비기한 일수(레거시 pe_day)
                                ExpirationDate = NewErpRepository.ToIsoDate(prod_period), // 소비기한 만료일(제조일 + pe_day)
                                CounterpartyCode = co_code, // 농가 거래처코드(바코드 co_code 원천) → counterparty_legacy_code
                                CarcassNo = prod_dnum,      // 도체번호 → carcass_no
                                ProductionNo = production_no, // 가공번호(PC번호+생산일+순번) → production_no
                                // 가공구분 — 위에서 os_type 으로 정한 work_method(_wm) 재사용(작업지시 해석과 동일 기준).
                                ProductionGroup = _wm,
                                // 무항/일반 — 작업자가 고른 comboBox1 값을 서버 label_type_snapshot 에 저장(웹앱·변환투입 무항판정 정합).
                                LabelType = comboBox1.SelectedItem != null ? comboBox1.SelectedItem.ToString() : null,
                                BGradeFlag = _bGradeFlag, // 하자(B급) → b_grade_flag (레거시 prod_hajaflag)
                                ProvisionalUnitCost = decimal.TryParse(prod_punitcost, out var _c) ? _c : (decimal?)null,
                                AgeMonths = _agem > 0 ? _agem : (int?)null
                            }));
                        }
                        catch (Exception _ex)
                        {
                            // ERP 전송 실패는 NewErpRepository 안에서 pending 으로 처리(재전송)되므로 여기까지 오지 않는다.
                            //   여기로 오는 건 로컬 저장 실패 등 하드오류 — 어디에도 기록이 없는데 라벨을 인쇄하면 실물·기록이
                            //   어긋난다. 인쇄하지 말고 알린 뒤 중단한다.
                            WriteLog(logFilePath, $"[{DateTime.Now}] new_erp 발급 하드 실패(인쇄 중단): {_ex}");
                            alert_box issueAlert = new alert_box("발급 저장에 실패했습니다. 라벨을 인쇄하지 않았습니다.\n다시 시도해 주세요.");
                            issueAlert.StartPosition = FormStartPosition.CenterScreen;
                            issueAlert.ShowDialog();
                            return;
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

        private async void IdleTimer_Tick(object sender, EventArgs e)
        {
            // async void 로 await 하는 동안 타이머가 재진입(overlap)해 PushPending 이 겹치지 않도록
            //   틱 시작에 멈추고, 끝의 idleTimer.Start() 로 다시 무장한다(한 번에 한 틱).
            idleTimer.Stop();
            try
            {
                // 연결 지표(ON/OFF)는 인터넷 ping 으로만 판정한다. 과거엔 레거시 erp MySQL(폐기 예정)에 접속해 확인했는데,
                //   곧 사라질 서버라 매 틱 UI 스레드를 접속 타임아웃만큼 멈추게 했다 → 제거. ping 도 UI 스레드에서 돌리면
                //   네트워크가 끊길 때 멈추므로 Task.Run(백그라운드)에서 돌리고, 결과만 UI(label4)에 반영한다.
                bool online = await Task.Run(() =>
                {
                    try { using (var ping = new Ping()) return ping.Send("8.8.8.8", 3000)?.Status == IPStatus.Success; }
                    catch { return false; }
                });
                label4.Text = online ? "ON" : "OFF";
                label4.BackColor = online ? Color.LightGreen : Color.Red;
            }
            catch
            {
                label4.Text = "OFF";
                label4.BackColor = Color.Red;
            }

            string prod_date = dateTimePicker1.Value.ToString("yyyyMMdd");

            // new_erp: 누락(pending) 재전송 — 발급/삭제 pending 을 새 ERP 로 재전송(바코드 멱등). 레거시 server_transfer_fg 스캔 대체.
            try
            {
                var _pushRepo = new NewErpRepository(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type);
                // ★ Task.Run(백그라운드) — UI 스레드(타이머)에서 직접 .GetResult() 하면 데드락(영구 멈춤).
                await Task.Run(() => _pushRepo.PushPendingAsync());
            }
            catch (Exception _pushEx)
            {
                WriteLog(logFilePath, $"[{DateTime.Now}] new_erp 재전송 오류 : {_pushEx.Message}");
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
            // 종료 중이거나 포트가 이미 정리됐으면(ShutdownSafely 가 _serialPort=null) 재연결 시도 금지 — NRE/멈춤 방지.
            if (_appClosing || _serialPort == null) return;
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
            // 시리얼 수신은 백그라운드 스레드. 폼이 닫히는 중이거나 핸들이 아직/이미 없으면 form.Invoke 가
            //   ObjectDisposedException/InvalidOperationException 을 던진다 → 처리 전에 안전하게 건너뛴다.
            if (form == null || form._appClosing || form.IsDisposed || !form.IsHandleCreated) return;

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
                        
                        // 시리얼 DataReceived 는 백그라운드 스레드 — textBox12(컨트롤) 직접 읽기는 cross-thread 예외.
                        //   UI 스레드(Invoke)에서 값을 먼저 읽어온 뒤 사용한다.
                        string _tareText = "";
                        form.Invoke((MethodInvoker)delegate { _tareText = form.textBox12.Text; });
                        if (double.TryParse(_tareText, out double number12))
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
                // 종료 레이스: 폼이 닫히는 중/닫힌 뒤 in-flight 수신이 form.Invoke 하다 ObjectDisposedException 이 난다.
                //   이때 '삭제된 개체(Form1) 접근' 팝업을 백그라운드 스레드에서 띄우면 유령 대화상자/멈춤처럼 보인다 → 종료 중엔 로그만.
                if (form == null || form._appClosing || form.IsDisposed || !form.IsHandleCreated)
                {
                    WriteLog("log.txt", $"[{DateTime.Now}] 종료 중 수신 예외(무시) : {ex.Message}");
                    return;
                }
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
                    prod_id = selected.Name; // 바코드 키(SubItems[1]은 이제 가공번호 표시용)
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

                using (MySqlConnection sqlServerConnection = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
                {
                    sqlServerConnection.Open();

                    // new_erp: prod_id = 바코드. production_stock 에서 바코드 확인(재출력 대상).
                    string query = "SELECT barcode as prod_barcode from production_stock where barcode = @bc and delete_flag=0 limit 1 ";

                    MySqlCommand command = new MySqlCommand(query, sqlServerConnection);
                    command.Parameters.AddWithValue("@bc", prod_id);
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
                using (MySqlConnection conn2 = new MySqlConnection(ConnectionHelper.GetConnectionString("local")))
                {
                    conn2.Open();

                    DataSet ds = new DataSet();
                    // new_erp: 생산이력 — production_stock 스냅샷(레거시 컬럼명으로 alias 해 아래 채움 loop 재사용).
                    //   co_name(거래처명)은 미보유라 counterparty_legacy_code(농가 거래처코드)로 표시.
                    string _co = ErpApiClient.ResolveCompanyId(GlobalVariables.com_type);
                    // serch_barcode 는 사용자 자유입력(검색창) — 문자열 보간 시 따옴표로 쿼리가 깨지거나 주입된다. 파라미터화.
                    string sql = "select barcode as prod_id, product_code as pro_code, product_name as pro_name, " +
                        " counterparty_legacy_code as co_name, weight as prod_weight, trace_number as prod_inum, " +
                        " carcass_no as prod_dnum, b_grade_flag as prod_hajaflag from production_stock " +
                        " WHERE company_id = @co and delete_flag = 0 and produced_date = @pd and barcode like @bc ";

                    MySqlCommand cmd2 = new MySqlCommand(sql, conn2);
                    cmd2.Parameters.AddWithValue("@co", _co);
                    cmd2.Parameters.AddWithValue("@pd", NewErpRepository.ToIsoDate(serch_date));
                    cmd2.Parameters.AddWithValue("@bc", "%" + serch_barcode + "%");
                    MySqlDataAdapter adpt = new MySqlDataAdapter(cmd2);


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
