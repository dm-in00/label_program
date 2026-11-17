using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing.Printing;
using MySql.Data.MySqlClient;
using Org.BouncyCastle.Asn1.Ocsp;
using System.IO;
using ZXing;
using System.IO.Ports;

using ZXing.QrCode.Internal;
using System.Drawing.Printing;
using System.Globalization;
using static System.Drawing.Printing.PrinterSettings;

namespace label_program
{
    public partial class Form2 : Form
    {
        string Conn = ConnectionHelper.GetConnectionString("local");

        private bool isDragging = false;
        private Point startPoint;
        private List<Label> labels;
        private int selectedRowIndex = -1;

        private Button printButton = new Button();
        private string selectedValue;

        // Form1에서 Form2를 다시 열기 위한 이벤트 선언
        public event EventHandler ButtonClicked;
        public event EventHandler<string> ComboBoxValueChanged; // 선택된 값과 함께 이벤트 전달

        string label_type;
        string part;
        string com_type;

        public Form2(string value)
        {

            this.ControlBox = false;

            if (value == "일반")
            {
                label_type = "1";
            }
            else if (value == "친환경" || value == "무항")
            {
                label_type = "2";
            }
            else if (value == "함박")
            {
                label_type = "3";
            }
            InitializeComponent();
            labels = new List<Label> {label1, label2, label3, label4, label5, label6, label7, label8, label9, label10,
                label11, label12, label13, label14, label15, label16, label17, label18, label19, label20,
                label21, label22, label23, label24, label25, label26, label27, label28, label29, label30,
                label31, label32, label33, label34, label35, label36, label37, label38, label39, label40,
                label41, label42, label43, label44, label45, label46, label47, label48, label49, label50
            };
            InitializeLabelEvents();

            if (label_type == "1")
            {
                comboBox4.SelectedIndex = 0;

                /*Image img = Resources.label1; // yourImage는 설정하려는 이미지입니다.

                // 이미지 크기에 맞게 패널 크기 설정
                panel1.Size = img.Size;

                // 패널의 배경 이미지 설정
                //panel1.BackgroundImage = img;
                panel1.BackgroundImageLayout = ImageLayout.None; // 배경 이미지의 크기 조정을 비활성화합니다.
                */

            }
            else if (label_type == "2")
            {
                comboBox4.SelectedIndex = 1;
                /*
                Image img = Resources.label2; // yourImage는 설정하려는 이미지입니다.

                // 이미지 크기에 맞게 패널 크기 설정
                panel1.Size = img.Size;

                // 패널의 배경 이미지 설정
                //panel1.BackgroundImage = img;
                panel1.BackgroundImageLayout = ImageLayout.None; // 배경 이미지의 크기 조정을 비활성화합니다.
                */

            }
            else if (label_type == "3")
            {
                comboBox4.SelectedIndex = 2;

            }

            comboBox4.SelectedIndexChanged += comboBox4_SelectedIndexChanged;


            printButton.Text = "Print";
            printButton.Click += button5_Click;

        }

        private void Form2_Load(object sender, EventArgs e)
        {
            this.Text = "설정";
            InitializeEvents();
            dataGridView1.Size = new Size(540, 580);

            // ComboBox에 프린터 목록 채우기
            foreach (string printer in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
            {
                comboBox1.Items.Add(printer);
            }

            int print_no = 0;

            using (MySqlConnection conn = new MySqlConnection(Conn))
            {
                DataSet ms = new DataSet();

                string sql = "SELECT * from main_setting";

                MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn);


                adpt.Fill(ms, "main_setting");

                if (ms.Tables[0].Rows.Count > 0)
                {

                    object print_no_obj = ms.Tables[0].Rows[0]["print_no"];
                    part = ms.Tables[0].Rows[0]["part"].ToString();
                    com_type = ms.Tables[0].Rows[0]["com_type"].ToString();

                    if (print_no_obj != DBNull.Value)
                    {
                        print_no = Convert.ToInt32(print_no_obj);
                    }

                }
            }


            // 선택된 프린터가 목록의 범위 안에 있다면 선택
            if (print_no >= 0 && print_no < comboBox1.Items.Count)
            {
                comboBox1.SelectedIndex = print_no;
            }

            if (part == "3")
            {
                comboBox3.SelectedIndex = 0;

            }
            else if (part == "1")
            {
                comboBox3.SelectedIndex = 1;

            }

            if (com_type == "1")
            {
                comboBox5.SelectedIndex = 0;

            }
            else if (com_type == "2")
            {
                comboBox5.SelectedIndex = 1;

            }

        }

        private void InitializeLabelEvents()
        {

            int i = 1;
            int j = 0;
            foreach (var label in labels)
            {

                object[] rowData = new object[dataGridView1.Columns.Count];

                label.MouseDown += OnMouseDown;
                label.MouseMove += OnMouseMove;
                label.MouseUp += OnMouseUp;
                label.Tag = i;

                var label_no = "";
                int label_x = 0;
                int label_y = 0;
                var label_item = "";
                var label_fontsize = "";
                var label_font = "";

                var label_font_bold = "";
                var label_flag = "";

                using (MySqlConnection conn = new MySqlConnection(Conn))
                {
                    conn.Open();

                    DataSet ds = new DataSet();

                    string sql = "SELECT * from label_setting where label_no = @no AND label_type = @lt";

                    MySqlCommand labelCmd = new MySqlCommand(sql, conn);
                    labelCmd.Parameters.AddWithValue("@no", i);
                    labelCmd.Parameters.AddWithValue("@lt", label_type);
                    MySqlDataAdapter adpt = new MySqlDataAdapter(labelCmd);


                    adpt.Fill(ds, "label_setting");

                    if (ds.Tables[0].Rows.Count > 0)
                    {

                        label_no = ds.Tables[0].Rows[0]["label_no"].ToString();
                        label_item = ds.Tables[0].Rows[0]["label_item"].ToString();
                        label_fontsize = ds.Tables[0].Rows[0]["label_fontsize"].ToString();
                        label_font = ds.Tables[0].Rows[0]["label_font"].ToString();
                        label_font_bold = ds.Tables[0].Rows[0]["label_font_bold"].ToString();

                        label_flag = ds.Tables[0].Rows[0]["label_flag"].ToString();

                        int.TryParse(ds.Tables[0].Rows[0]["label_x"].ToString(), out label_x);
                        int.TryParse(ds.Tables[0].Rows[0]["label_y"].ToString(), out label_y);

                        label.Text = ds.Tables[0].Rows[0]["label_item"].ToString();
                        label.Left = label_x;
                        label.Top = label_y;

                        float fontSize;
                        if (float.TryParse(label_fontsize, out fontSize))
                        {
                            label.Font = new Font(label.Font.FontFamily, fontSize);
                        }
                    }

                }
                
                rowData[0] = label.Text;
                rowData[1] = label.Left;
                rowData[2] = label.Top;
                rowData[3] = label_fontsize;
                rowData[4] = label_font;

                dataGridView1.Rows.Add(rowData);

                if (label_font_bold == "0")
                {
                    label.Font = new Font(label.Font, label.Font.Style | FontStyle.Bold);
                    dataGridView1.Rows[j].Cells[5].Value = true;
                }
                else
                {
                    dataGridView1.Rows[j].Cells[5].Value = false;
                }

                if (label_flag == "1")
                {
                    label.Visible = false;
                    dataGridView1.Rows[j].Cells[6].Value = false;

                }
                else
                {
                    dataGridView1.Rows[j].Cells[6].Value = true;
                }

                //dataGridView1.Rows[1].Cells[5].Value = true;
               
                i++;
                j++;
            }

            Controls.Add(dataGridView1);

        }

        private void CheckBox_CheckedChanged(object sender, EventArgs e)
        {
            // CheckBox 상태 변경 이벤트 처리
            CheckBox checkBox = (CheckBox)sender;
            MessageBox.Show($"CheckBox '{checkBox.Text}'의 상태가 변경되었습니다. Checked: {checkBox.Checked}");
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            isDragging = true;
            startPoint = e.Location;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {

            if (isDragging)
            {
                Control control = (Control)sender;
                int deltaX = e.X - startPoint.X;
                int deltaY = e.Y - startPoint.Y;
                control.Left += deltaX;
                control.Top += deltaY;
            }

        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            isDragging = false;

            if (sender is Label draggedLabel)
            {
                Console.WriteLine($"{draggedLabel.Name}의 현재 위치: X={draggedLabel.Left}, Y={draggedLabel.Top}");

                // 라벨의 Tag에서 해당 행의 인덱스를 가져옴
                int rowIndex = (int)draggedLabel.Tag - 1;

                // DataGridView에서 해당 행을 찾아서 업데이트
                if (rowIndex >= 0 && rowIndex < dataGridView1.Rows.Count)
                {
                    dataGridView1.Rows[rowIndex].Cells[1].Value = draggedLabel.Left;
                    dataGridView1.Rows[rowIndex].Cells[2].Value = draggedLabel.Top;

                    // 데이터그리드 뷰의 포커스를 선택된 행으로 이동
                    dataGridView1.Rows[rowIndex].Selected = true;
                    dataGridView1.CurrentCell = dataGridView1.Rows[rowIndex].Cells[0];
                }

                // 현재 선택된 행의 인덱스 저장
                selectedRowIndex = rowIndex;
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button5_Click(object sender, EventArgs e)
        {

            string barcode = "1234567800000-00000123456789123456";
            string prod_inum = "001234567890";

            string filePath = @"barcode_img\" + barcode + ".png"; // 확인할 파일 경로

            if (!File.Exists(filePath)) // 파일이 없으면 생성
            {
                try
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
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }

            }
            string filePath2 = @"barcode_img\" + prod_inum + ".png"; // 확인할 파일 경로

            if (!File.Exists(filePath2))
            {
                try 
                { 
                    // 이력번호 코드 생성
                    Bitmap prod_inumBitmap = GenerateBarcode2(prod_inum);
                    prod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                    Bitmap trimmedprod_inumBitmap = TrimBarcodeImage(prod_inumBitmap);
                    trimmedprod_inumBitmap.Save(@"barcode_img\" + prod_inum + ".png");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }
            }

            // 인쇄하려는 Label 리스트와 Panel1 전달
            PrintExample printExample = new PrintExample(barcode, label_type, part, "1");

            // PrintDocument 인스턴스 생성
            PrintDocument printDocument = printExample.PrintDocument;

            // 프린터 순번 (0부터 시작)
            int printerIndex = 1; // 예시로 0번째 프린터 선택

            using (MySqlConnection conn2 = new MySqlConnection(Conn))
            {
                try
                { 
                    conn2.Open();

                    DataSet ds = new DataSet();
                    string sql = "select print_no from main_setting ";
                    MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);

                    adpt.Fill(ds, "main_setting");

                    int.TryParse(ds.Tables[0].Rows[0]["print_no"].ToString(), out printerIndex);

                    conn2.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }

            }

            // 사용 가능한 프린터 목록 가져오기
            PrinterSettings.StringCollection printers = PrinterSettings.InstalledPrinters;

            // 선택한 프린터 순번이 유효한지 확인
            if (printerIndex >= 0 && printerIndex < printers.Count)
            {
                try
                { 
                    // PrintDocument에 프린터 설정 적용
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
                    printDocument.PrintController = new StandardPrintController();
                    printExample.PrintDocument.Print();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }
            }
            else
            {
                MessageBox.Show("해당 프린터 순번을 찾을 수 없습니다.");
            }

        }

        private async void button7_Click(object sender, EventArgs e)
        {

            using (MySqlConnection conn = new MySqlConnection(Conn))
            {
                conn.Open();
                DataSet ds = new DataSet();

                string sql = "SELECT count(*) as cnt from label_setting where label_type = @lt";

                MySqlCommand labelCmd = new MySqlCommand(sql, conn);
                labelCmd.Parameters.AddWithValue("@lt", label_type);
                MySqlDataAdapter adpt = new MySqlDataAdapter(labelCmd);


                adpt.Fill(ds, "label_setting");

                int tot_cnt;
                int.TryParse(ds.Tables[0].Rows[0]["cnt"].ToString(), out tot_cnt);

                if (tot_cnt > 0)
                {

                    using (MySqlConnection connection = new MySqlConnection(Conn))
                    {
                        try
                        {
                            connection.Open();
                            int i = 1;
                            // 데이터그리드뷰의 각 행을 순회하면서 데이터베이스에 저장
                            foreach (DataGridViewRow row in dataGridView1.Rows)
                            {
                                string labelText = Convert.ToString(row.Cells[0].Value);
                                string left = Convert.ToString(row.Cells[1].Value);
                                string top = Convert.ToString(row.Cells[2].Value);
                                string label_fontsize = Convert.ToString(row.Cells[3].Value);
                                string label_font = Convert.ToString(row.Cells[4].Value);


                                string label_font_bold = "0";
                                object value5 = row.Cells[5].Value;
                                if (value5 != null && (bool)value5 == false)
                                {
                                    label_font_bold = "1";
                                }

                                string label_flag = "0";
                                object value6 = row.Cells[6].Value;
                                if (value6 != null && (bool)value6 == false)
                                {
                                    label_flag = "1";

                                }

                                // 매개변수화된 SQL 쿼리 사용
                                string query = "UPDATE label_setting SET label_item = @label_item, label_x = @label_x, label_y = @label_y, label_fontsize = @label_fontsize, " +
                                    "label_font = @label_font, label_font_bold = @label_font_bold, label_flag = @label_flag " +
                                    "WHERE label_no = @labelNo AND label_type = @label_type";

                                using (MySqlCommand command = new MySqlCommand(query, connection))
                                {

                                    // 매개변수 추가
                                    command.Parameters.AddWithValue("@label_item", labelText);
                                    command.Parameters.AddWithValue("@label_x", left);
                                    command.Parameters.AddWithValue("@label_y", top);
                                    command.Parameters.AddWithValue("@label_fontsize", label_fontsize);
                                    command.Parameters.AddWithValue("@label_font", label_font);
                                    command.Parameters.AddWithValue("@label_font_bold", label_font_bold);
                                    command.Parameters.AddWithValue("@label_flag", label_flag);
                                    command.Parameters.AddWithValue("@label_type", label_type);

                                    command.Parameters.AddWithValue("@labelNo", i);

                                    command.ExecuteNonQuery();

                                    i++;
                                }
                            }
                            connection.Close();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("오류 발생: " + ex.Message);
                        }

                    }
                    
                }
                else
                {
                    using (MySqlConnection connection = new MySqlConnection(Conn))
                    {
                        connection.Open();

                        int i = 1;
                        // 데이터그리드뷰의 각 행을 순회하면서 데이터베이스에 저장
                        foreach (DataGridViewRow row in dataGridView1.Rows)
                        {
                            string labelText = Convert.ToString(row.Cells[0].Value);
                            string left = Convert.ToString(row.Cells[1].Value);
                            string top = Convert.ToString(row.Cells[2].Value);
                            string label_fontsize = "";
                            string label_font = "";


                            string label_font_bold = "0";
                            object value5 = row.Cells[5].Value;
                            if (value5 != null && (bool)value5 == false)
                            {
                                label_font_bold = "1";
                            }

                            string label_flag = "0";
                            object value6 = row.Cells[6].Value;
                            if (value6 != null && (bool)value6 == false)
                            {
                                label_flag = "1";
                            }

                            // MySQL 쿼리를 사용하여 데이터베이스에 데이터 저장
                            string query = "INSERT INTO label_setting (pc_no, label_no, label_item, label_x, label_y, label_fontsize, label_font, label_font_bold, label_flag, label_type)" +
                                " VALUES (1, " + i + ", @labelText, @left, @top, @label_fontsize, @label_font, @label_font_bold, @label_flag, @label_type)";
                            using (MySqlCommand command = new MySqlCommand(query, connection))
                            {
                                //이렇게 값을 넣는걸 더 추천
                                command.Parameters.AddWithValue("@labelText", labelText);
                                command.Parameters.AddWithValue("@left", left);
                                command.Parameters.AddWithValue("@top", top);

                                command.Parameters.AddWithValue("@label_fontsize", label_fontsize);
                                command.Parameters.AddWithValue("@label_font", label_font);
                                command.Parameters.AddWithValue("@label_font_bold", label_font_bold);
                                command.Parameters.AddWithValue("@label_flag", label_flag);
                                command.Parameters.AddWithValue("@label_type", label_type);

                                command.ExecuteNonQuery();
                            }
                            i++;
                        }
                        connection.Close();
                    }
                }

                using (MySqlConnection connection = new MySqlConnection(Conn))
                {
                    try
                    {
                        connection.Open();

                        int selectedIndex = comboBox1.SelectedIndex;
                        string selectedValue2 = "";
                        string selectedValue3 = "";

                        if (selectedIndex != -1)
                        {
                            string selectedValue = comboBox1.Items[selectedIndex].ToString();
                            Console.WriteLine($"선택된 값1: {selectedValue}, 순서: {selectedIndex}");
                        }
                        else
                        {
                            MessageBox.Show("프린터를 선택해 주세요.");
                            return;
                        }

                        int selectedIndex2 = comboBox3.SelectedIndex;

                        if (selectedIndex2 != -1)
                        {
                            if (selectedIndex2 == 0)
                            {
                                selectedValue2 = "3";
                            }
                            else if (selectedIndex2 == 1)
                            {
                                selectedValue2 = "1";
                            }

                            Console.WriteLine($"선택된 값2: {selectedValue2}, 순서: {selectedIndex2}");
                        }
                        else
                        {
                            MessageBox.Show("지점을 선택해 주세요.");
                            return;
                        }

                        int selectedIndex3 = comboBox5.SelectedIndex;

                        if (selectedIndex3 == 0)
                        {
                            selectedValue3 = "1";
                        }
                        else if (selectedIndex3 == 1)
                        {
                            selectedValue3 = "2";
                        }
                        else
                        {
                            MessageBox.Show("업체 구분을 선택해 주세요.");
                            return;
                        }

                        string oldComType = null;

                        string query = "SELECT com_type FROM main_setting LIMIT 1";
                        using (MySqlCommand command = new MySqlCommand(query, connection))
                        {
                            object result = command.ExecuteScalar();

                            if (result != null && result != DBNull.Value)
                            {
                                oldComType = result.ToString();
                            }
                        }

                        if (oldComType != null)
                        {
                            string query3 = @"
                UPDATE main_setting
                SET part = @part,
                    print_no = @print_no,
                    com_type = @com_type;
            ";

                            using (MySqlCommand command3 = new MySqlCommand(query3, connection))
                            {
                                command3.Parameters.AddWithValue("@part", selectedValue2);
                                command3.Parameters.AddWithValue("@print_no", selectedIndex);
                                command3.Parameters.AddWithValue("@com_type", selectedValue3);

                                command3.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            string query2 = @"
                INSERT INTO main_setting
                    (pc_no, part, print_no, print_speed, com_type)
                VALUES
                    (1, @part, @print_no, 1, @com_type);
            ";

                            using (MySqlCommand command2 = new MySqlCommand(query2, connection))
                            {
                                command2.Parameters.AddWithValue("@part", selectedValue2);
                                command2.Parameters.AddWithValue("@print_no", selectedIndex);
                                command2.Parameters.AddWithValue("@com_type", selectedValue3);

                                command2.ExecuteNonQuery();
                            }
                        }

                        GlobalVariables.com_type = selectedValue3;

                        string prod_area = selectedValue2;

                        if (oldComType != selectedValue3)
                        {
                            // 새 ERP 동기화(레거시 CopyData/CopyOrderData 대체).
                            //   ★ 반드시 Task.Run(백그라운드) — UI 스레드에서 직접 .GetResult() 하면 데드락(영구 멈춤).
                            await Task.Run(() => NewErpRepository.RunFullSync(
                                ConnectionHelper.GetConnectionString("local"),
                                GlobalVariables.com_type,
                                DateTime.Now.ToString("yyyy-MM-dd")));
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("오류 발생: " + ex.Message);
                        MessageBox.Show("오류 발생: " + ex.Message);
                    }
                }

                MessageBox.Show("데이터가 저장되었습니다.");

            }

        }
        private void InitializeEvents()
        {
            dataGridView1.CellValueChanged += dataGridView1_CellValueChanged;
        }

        private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            //데이터가 변경되었을 때
            /*
            if (e.RowIndex >= 0)
            {
                int labelIndex = e.RowIndex;

                // DataGridView의 변경된 값 가져오기
                object newValue1 = dataGridView1.Rows[labelIndex].Cells[0].Value;
                int labelX;
                int.TryParse(dataGridView1.Rows[labelIndex].Cells[1].Value?.ToString(), out labelX);
                int labelY;
                int.TryParse(dataGridView1.Rows[labelIndex].Cells[2].Value?.ToString(), out labelY);

                // 해당하는 Label의 Text 속성 변경
                if (labelIndex >= 0 && labelIndex < labels.Count)
                {
                    labels[labelIndex].Text = newValue1?.ToString();
                    labels[labelIndex].Left = labelX;
                    labels[labelIndex].Top = labelY;

                    Console.WriteLine($"Row {labelIndex + 1}: {newValue1} {labelX} {labelY}");
                }
            }
            */
        }

        public List<Label> GetVisibleLabels()
        {
            List<Label> visibleLabels = new List<Label>();
            foreach (Label label in this.Controls.OfType<Label>())
            {
                if (label.Visible)
                {
                    visibleLabels.Add(label);
                }
            }
            return visibleLabels;
        }

        public Panel GetPanel1()
        {
            return this.panel1;
        }

        // Form1에서 Form2를 다시 열기 위한 이벤트 선언
        public event EventHandler<string> ComboBox4SelectedIndexChanged;
        private void button6_Click(object sender, EventArgs e)
        {

        }

        private void comboBox4_SelectedIndexChanged(object sender, EventArgs e)
        {

            Console.WriteLine("닫기2");

            selectedValue = comboBox4.SelectedItem.ToString();

            // ComboBox의 선택이 변경되면 ButtonClicked 이벤트를 발생시킴
            ComboBox4SelectedIndexChanged?.Invoke(this, selectedValue);
            // Form2를 닫음
            this.Close();
        }


        static Bitmap GenerateBarcode(string barcode)
        {
            BarcodeWriter barcodeWriter = new BarcodeWriter();
            barcodeWriter.Format = BarcodeFormat.CODE_128; // 바코드 형식 선택

            barcodeWriter.Options.Width = 280; // 약 7.5cm

            barcodeWriter.Options.Height = 45; // 약 1.1cm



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

        private void button4_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                // DataGridView에서 선택된 행의 인덱스를 가져옵니다.
                int selectedIndex = dataGridView1.SelectedRows[0].Index;

                // 선택된 행의 인덱스에 따라 Label을 이동시킵니다.
                MoveLabel(selectedIndex + 1, "right"); // DataGridView의 인덱스는 0부터 시작하므로 +1을 해줍니다.
            }
        }
        private void button2_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                // DataGridView에서 선택된 행의 인덱스를 가져옵니다.
                int selectedIndex = dataGridView1.SelectedRows[0].Index;

                // 선택된 행의 인덱스에 따라 Label을 이동시킵니다.
                MoveLabel(selectedIndex + 1, "left"); // DataGridView의 인덱스는 0부터 시작하므로 +1을 해줍니다.
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                // DataGridView에서 선택된 행의 인덱스를 가져옵니다.
                int selectedIndex = dataGridView1.SelectedRows[0].Index;

                // 선택된 행의 인덱스에 따라 Label을 이동시킵니다.
                MoveLabel(selectedIndex + 1, "top"); // DataGridView의 인덱스는 0부터 시작하므로 +1을 해줍니다.
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                // DataGridView에서 선택된 행의 인덱스를 가져옵니다.
                int selectedIndex = dataGridView1.SelectedRows[0].Index;

                // 선택된 행의 인덱스에 따라 Label을 이동시킵니다.
                MoveLabel(selectedIndex + 1, "bottom"); // DataGridView의 인덱스는 0부터 시작하므로 +1을 해줍니다.
            }
        }

        private void MoveLabel(int index, string type)
        {
            for (int i = 1; i <= 50; i++)
            {
                try
                { 
                    // Label의 이름에 해당하는 변수명을 동적으로 생성합니다.
                    string labelName = "label" + i;

                    // 동적으로 생성된 변수명으로 Label 컨트롤을 찾습니다.
                    Label label = this.Controls.Find(labelName, true).FirstOrDefault() as Label;

                    // Label을 찾았을 경우에만 이동시킵니다.
                    if (label != null)
                    {
                        // 선택된 행의 인덱스에 따라 Label을 이동시킵니다.
                        if (index == i)
                        {
                            if(type == "right")
                            {
                                label.Left += 1;
                            }else if (type == "left")
                            {
                                label.Left -= 1;
                            }
                            else if (type == "top")
                            {
                                label.Top -= 1;
                            }
                            else if (type == "bottom")
                            {
                                label.Top += 1;
                            }

                            dataGridView1.Rows[index - 1].Cells[1].Value = label.Left; // 두 번째 열에 X 좌표 값을 넣음
                            dataGridView1.Rows[index - 1].Cells[2].Value = label.Top; // 세 번째 열에 Y 좌표 값을 넣음
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }
            }
        }
    }
}
