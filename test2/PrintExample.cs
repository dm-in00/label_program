using BarcodeLib;
using label_program;
using Label_program;
using MySql.Data.MySqlClient;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Windows.Forms;
using ZXing;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

public class PrintExample : Form
{
    private PrintDocument printDocument = new PrintDocument();

    private System.Windows.Forms.Button printButton = new System.Windows.Forms.Button();

    public PrintDocument PrintDocument { get; private set; } = new PrintDocument();
    List<Label> labels = new List<Label>();
    private Panel panel1; // Panel1을 저장할 멤버 변수 추가
    string Conn = ConnectionHelper.GetConnectionString("local");
    string Connerp = ConnectionHelper.GetConnectionString("erp");

    string prod_barcode;
    string label_type;
    string prod_part;
    string prod_inum;
    string conversion_type = "";

    // 수정: List<Label>을 받는 생성자 추가
    public PrintExample(string barcode, string label_type_set, string part, string os_type)
    {
        // PrinterSettings 객체 가져오기
        PrinterSettings printerSettings = new PrinterSettings();
        printerSettings.PrinterName = "YourPrinterName"; // 프린터 이름 설정

        // 인쇄 해상도 설정 (예: 300 DPI)
        printerSettings.DefaultPageSettings.PrinterResolution = new PrinterResolution();
        printerSettings.DefaultPageSettings.PrinterResolution.X = 300;
        printerSettings.DefaultPageSettings.PrinterResolution.Y = 300;

        // PrintDocument에 PrinterSettings 할당
        printDocument.PrinterSettings = printerSettings;

        if (label_type_set == "1")
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 104, 103);
        }
        else if(label_type_set == "2")
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 98, 115);
        }
        else if(label_type_set == "3")
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 100, 100);
        }
        else
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 104, 103);
            label_type_set = "1";
        }

        conversion_type = os_type;
        label_type = label_type_set;
        prod_barcode = barcode;

        if (string.IsNullOrWhiteSpace(prod_barcode))
        {
            MessageBox.Show("바코드 오류");
            throw new ArgumentException("barcode is null or empty", nameof(barcode));
        }

        prod_part = part;
        printButton.Text = "Print";
        //printButton.Click += button5_Click;
        PrintDocument.PrintPage += PrintDocument_PrintPage;
        Controls.Add(printButton);
    }


    private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
    {
        // 패널을 출력
        //Bitmap bitmap = new Bitmap(panel1.Width, panel1.Height);
        //panel1.DrawToBitmap(bitmap, new Rectangle(0, 0, panel1.Width, panel1.Height));
        //e.Graphics.DrawImage(bitmap, new Point(0, 0));

        // 프린터 선택
        PrintDialog printDialog = new PrintDialog();

        PrintDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

        printDialog.Document = printDocument; // 기존의 printDocument 인스턴스를 사용

        string[] set_text = new string[50];
        string cu_code = "";

        string dbcon = "";

        if (conversion_type == "2")
        {
            dbcon = Connerp;
        }
        else
        {
            dbcon = Conn;
        }
        using (MySqlConnection mysqlConnection = new MySqlConnection(dbcon))
               {

            mysqlConnection.Open();


            string selectQuery = $" SELECT pro.pro_labelname01, pc.pc_name, p.prod_date, p.prod_period, c.cu_code, c.cu_name, p.prod_weight, p.mm_no, p.prod_inum, p.prod_dnum, prod_age, ";
            selectQuery += $" p.pro_label_code, md.md_name, pa.pa_code, pa.pa_name, com.co_name, com.co_code, com.co_addr, p.prod_id, p.prod_expiration_date, os.os_meatcolor, p.prod_cc_name ";
            selectQuery += $" , os.os_texture, p.prod_area, bc.bu_name FROM mc_production AS p  ";
            selectQuery += $" INNER JOIN ba_company AS com ON p.co_code = com.co_code ";
            selectQuery += $" INNER JOIN mc_product AS pro ON p.pro_code = pro.pro_code ";
            selectQuery += $" INNER JOIN mc_productclass AS pc ON pro.pc_code = pc.pc_code ";
            selectQuery += $" INNER JOIN mc_custody AS c ON pro.cu_code = c.cu_code ";
            selectQuery += $" INNER JOIN mc_meatdivision AS md ON md.md_code = pro.md_code ";
            selectQuery += $" INNER JOIN mc_packing AS pa on pa.pa_code = pro.pa_code ";
            selectQuery += $" INNER JOIN mc_ordersub AS os ON p.prod_inum = os.os_inum ";
            selectQuery += $" INNER JOIN mc_ordermain AS om ON om.om_code = os.om_code ";
            selectQuery += $" LEFT JOIN mc_butchery AS bc ON bc.bu_code = om.bu_code ";
            selectQuery += $" WHERE p.prod_barcode = '{prod_barcode}' ";

            MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

            using (MySqlDataReader reader = selectCommand.ExecuteReader())
            {
                while (reader.Read())
                {
                    cu_code = reader.GetString("cu_code");
                    set_text[0] = reader.GetString("pro_labelname01"); //제품명

                    int ordinal = reader.GetOrdinal("os_texture");

                    if (reader.IsDBNull(ordinal) ||
                        string.IsNullOrWhiteSpace(Convert.ToString(reader.GetValue(ordinal))))
                    {
                        set_text[1] = "-";
                    }
                    else
                    {
                        set_text[1] = Convert.ToString(reader.GetValue(ordinal)).Trim();
                    }

                    set_text[2] = "국내산"; //원산지
                    set_text[3] = reader.GetString("pc_name"); //등급

                    if (DateTime.TryParseExact(reader.GetString("prod_expiration_date"), "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime date))
                    {
                        // 원하는 형식으로 날짜를 문자열로 변환
                        string formattedDate = date.ToString("yyyy.MM.dd");

                        set_text[4] = formattedDate; //생산일
                    }
                    else{
                        set_text[4] = reader.GetString("prod_expiration_date"); //생산일
                    }

                    set_text[5] = "";


                    if (DateTime.TryParseExact(reader.GetString("prod_period"), "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime date2))
                    {
                        // 원하는 형식으로 날짜를 문자열로 변환
                        string formattedDate2 = date2.ToString("yyyy.MM.dd");

                        set_text[6] = formattedDate2; //유통기한
                    }
                    else { 
                        set_text[6] = reader.GetString("prod_period"); //유통기한
                    }

                    set_text[7] = reader.GetString("cu_name"); //유통기한
                    set_text[8] = reader.GetString("prod_weight"); //중량
                    set_text[9] = "주식회사 품";


                    int buNameOrdinal = reader.GetOrdinal("bu_name");

                    if (!reader.IsDBNull(buNameOrdinal) && reader.GetString(buNameOrdinal).Trim() != "")
                    {
                        set_text[10] = reader.GetString(buNameOrdinal).Trim();
                    }
                    else
                    {
                        if (prod_part == "3")
                        {
                            set_text[10] = "㈜삼세";
                        }
                        else if (prod_part == "1")
                        {
                            set_text[10] = "㈜팜스토리 한냉";
                        }
                        else
                        {
                            set_text[10] = "";
                        }
                    }

                    set_text[11] = reader.GetString("prod_inum"); //개체식별번호
                    prod_inum = reader.GetString("prod_inum");

                    if (label_type == "2")
                    {

                        using (MySqlConnection sqlServerConnection = new MySqlConnection(Conn))
                        {
                            sqlServerConnection.Open();

                            string query = "SELECT com.co_code, l.lb_cate, l.lb_name FROM ba_company AS com ";
                            query += " LEFT JOIN mc_label AS l ON (com.lb_code1 = l.lb_code AND l.lb_cate = '0') ";
                            query += " OR (com.lb_code2 = l.lb_code AND l.lb_cate = '1') ";
                            query += " OR (com.lb_code3 = l.lb_code AND l.lb_cate = '2') ";
                            query += " OR (com.lb_code4 = l.lb_code AND l.lb_cate = '3') ";
                            query += " WHERE com.co_code = '"+ reader.GetString("co_code") + "' AND l.lb_flag = '1' ORDER BY lb_cate ASC ";

                            MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                            using (MySqlDataReader reader2 = command.ExecuteReader())
                            {
                                while (reader2.Read())
                                {
                                    switch (reader2["lb_cate"].ToString())
                                    {
                                        case "0":
                                            set_text[12] = reader2["lb_name"].ToString(); //무항생 인증번호
                                            break;

                                        case "1":
                                            set_text[13] = reader2["lb_name"].ToString(); //무항생 인증품목
                                            break;

                                        case "2":
                                            set_text[15] = reader2["lb_name"].ToString(); //무항생 생산자
                                            break;

                                        case "3":
                                            set_text[16] = reader2["lb_name"].ToString(); //무항생 주소
                                            break;
                                    }
                                }
                            }

                            sqlServerConnection.Close();

                        }

                    }

                    set_text[17] = reader.GetString("prod_dnum"); //도체번호
                    set_text[18] = reader.GetString("prod_id").Remove(0, reader.GetString("prod_id").Length - 4);//가공번호 그냥 숫자
                    set_text[19] = reader.GetString("pro_label_code"); //품목보고번호
                    set_text[20] = reader.GetString("pa_name");//냉장 냉동 구분
                    set_text[21] = reader.GetString("md_name").Replace("한우", ""); //성별 한우라는 글씨 제거
                    set_text[22] = "";
                    set_text[23] = "";
                    set_text[24] = "";
                    set_text[25] = "";
                    set_text[26] = "";

                    if (reader.GetString("prod_area") == "3")
                    {
                        if (GlobalVariables.com_type == "2")
                        {
                            set_text[27] = "판매원:주식회사 품 대구 동구 동촌로 289 대왕빌딩 2층";
                        }
                        else
                        {
                            set_text[27] = "판매원:농업회사법인 품 주식회사 대구 동구 동촌로 289 대왕빌딩 4층";
                        }
                    }
                    set_text[28] = "";
                    set_text[29] = "";
                    set_text[30] = "";
                    set_text[31] = "";
                    set_text[32] = "";
                    set_text[33] = "";
                    set_text[34] = reader.GetString("prod_inum"); //개체식별번호바코드
                    set_text[35] = "";
                    set_text[36] = "";

                    if (reader.IsDBNull(reader.GetOrdinal("os_meatcolor")))
                    {
                        set_text[37] = "-";
                    }
                    else
                    {
                        set_text[37] = reader.GetString(reader.GetOrdinal("os_meatcolor"));
                    }

                    set_text[38] = "";
                    set_text[39] = "";
                    set_text[40] = "";

                    if (reader.GetString("prod_age") == "0")
                    {
                        set_text[41] = "-";
                    }
                    else
                    {
                        set_text[41] = reader.GetString("prod_age"); //개월령
                    }

                    if (reader.IsDBNull(reader.GetOrdinal("prod_cc_name")) ||
                        string.IsNullOrWhiteSpace(reader.GetString(reader.GetOrdinal("prod_cc_name"))))
                    {
                        set_text[42] = "-";
                    }
                    else
                    {
                        set_text[42] = reader.GetString(reader.GetOrdinal("prod_cc_name"));
                    }

                    string[] co_addr = reader.GetString("co_addr").Split('|');
                    set_text[43] = reader.GetString("co_name"); //입고업체
                    set_text[44] = co_addr[0].Trim(); //입고업체주소
                    set_text[45] = "";
                     
                    if(reader.GetString("pa_code") == "002")
                    {

                        if (DateTime.TryParseExact(reader.GetString("prod_date"), "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime date3))
                        {
                            // 원하는 형식으로 날짜를 문자열로 변환
                            string formattedDate3 = date3.ToString("yyyy.MM.dd");

                            set_text[46] = formattedDate3; //생산일
                        }
                        else
                        {
                            set_text[46] = reader.GetString("prod_date"); //생산일
                        }

                    }
                    else
                    {
                        set_text[46] = " "; //냉동변환일
                    }
                    set_text[47] = "";
                    set_text[48] = "";
                    set_text[49] = "";


                }
            }
            mysqlConnection.Clone();

        }

        // 라벨을 출력
        for (int i = 1; i <= 50; i++)
        {

            Label label = new Label();
            label.Name = "label" + i.ToString();

            using (MySqlConnection conn = new MySqlConnection(Conn))
            {
                conn.Open();

                string sql = $"SELECT * FROM label_setting WHERE label_no = @labelNo AND label_type = @label_type ";

                MySqlCommand command = new MySqlCommand(sql, conn);
                command.Parameters.AddWithValue("@labelNo", GetLabelNoFromLabel(label));
                command.Parameters.AddWithValue("@label_type", label_type);

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {

                        if (reader["label_flag"].ToString() == "1")
                        {
                            continue;
                        }

                        // 라벨 설정을 가져와서 출력
                        string labelText = "";
                        if (set_text[i-1] != "" && set_text[i-1] != null)
                        {
                            labelText = set_text[i - 1];
                        }
                        else
                        {
                            labelText = reader["label_item"].ToString();

                        }

                        float fontSize;
                        if (float.TryParse(reader["label_fontsize"].ToString(), out fontSize))
                        {
                            label.Font = new Font(label.Font.FontFamily, fontSize, FontStyle.Bold);
                        }
                        label.Text = labelText;
                        // 라벨의 위치 설정
                        int labelX, labelY;
                        if (int.TryParse(reader["label_x"].ToString(), out labelX) && int.TryParse(reader["label_y"].ToString(), out labelY))
                        {
                            // 여백을 고려하여 좌표 조정
                            label.Left = labelX;
                            label.Top = labelY;
                        }

                        Point location = new Point(label.Left, label.Top);

                        string imagePath;
                        string imagePath2;
                        string imagePath_length;

                        // 이미지 파일 경로
                        if (prod_barcode == "1234567800000-00000123456789123456")
                        {
                            imagePath = @"barcode_img\1234567800000-00000123456789123456.png";
                            imagePath_length = @"barcode_img\1234567800000-00000123456789123456_length.png";

                        }
                        else
                        {
                            imagePath = @"barcode_img\" + prod_barcode + ".png";
                            imagePath_length = @"barcode_img\" + prod_barcode + "_length.png";

                        }

                        if (reader["label_no"].ToString() == "36")
                        {

                            label.BorderStyle = BorderStyle.None;
                            label.BackColor = Color.Transparent;

                            // 이미지를 읽어옴
                            Image image = Image.FromFile(imagePath);

                            image.RotateFlip(RotateFlipType.Rotate270FlipNone);


                            // 출력할 이미지의 크기 설정
                            int desiredWidth = 34; // 원하는 너비
                            int desiredHeight = 265; // 원하는 높이

                            // 이미지를 출력할 위치를 지정합니다.
                            Point location2 = new Point(label.Left, label.Top + 10);

                            // 이미지를 출력합니다. 이미지의 크기를 desiredWidth x desiredHeight로 조정합니다.
                            e.Graphics.DrawImage(image, new Rectangle(location2.X, location2.Y, desiredWidth, desiredHeight));

                            // 바코드 텍스트를 출력할 위치 설정
                            PointF textLocation = new PointF(label.Left + 35, label.Top + image.Height);
                            
                            using (Font boldFont = new Font("굴림", 9, FontStyle.Bold))
                            {
                                GraphicsState state = e.Graphics.Save();
                                e.Graphics.TranslateTransform(textLocation.X, textLocation.Y);
                                e.Graphics.RotateTransform(270);
                                e.Graphics.DrawString(prod_barcode, boldFont, Brushes.Black, 0, 0);
                                e.Graphics.Restore(state);
                            }
                            
                        }
                        else if (reader["label_no"].ToString() == "37")
                        {

                            // 이미지를 읽어옴
                            Image image = Image.FromFile(imagePath);

                            // 출력할 이미지의 크기 설정
                            int desiredWidth = 265; // 원하는 너비
                            int desiredHeight = 34; // 원하는 높이

                            // 이미지를 출력할 위치를 지정합니다.
                            Point location2 = new Point(label.Left, label.Top);

                            // 이미지를 출력합니다.
                            e.Graphics.DrawImage(image, new Rectangle(location2.X, location2.Y, desiredWidth, desiredHeight));

                            PointF textLocation = new PointF(label.Left + 5, label.Top + image.Height + 1);
                            Font boldFont = new Font("굴림", 9, FontStyle.Bold);
                            e.Graphics.DrawString(prod_barcode, boldFont, Brushes.Black, textLocation);
                            boldFont.Dispose();


                        }
                        else if (reader["label_no"].ToString() == "35")
                        {


                            label.BorderStyle = BorderStyle.None;
                            label.BackColor = Color.Transparent;

                            if (prod_barcode == "1234567800000-00000123456789123456")
                            {
                                imagePath2 = @"barcode_img\001234567890.png";
                            }
                            else
                            {
                                imagePath2 = @"barcode_img\" + prod_inum + ".png";

                            }

                            // 이미지를 읽어옴
                            Image image = Image.FromFile(imagePath2);

                            // 출력할 이미지의 크기 설정
                            int desiredWidth = 120; // 원하는 너비
                            int desiredHeight = 20; // 원하는 높이

                            // 이미지를 출력할 위치를 지정합니다.
                            Point location2 = new Point(label.Left, label.Top);

                            // 이미지를 출력합니다. 이미지의 크기를 desiredWidth x desiredHeight로 조정합니다.
                            e.Graphics.DrawImage(image, new Rectangle(location2.X, location2.Y, desiredWidth, desiredHeight));


                        }
                        else if (reader["label_no"].ToString() == "34" || reader["label_no"].ToString() == "46") //냉동일경우
                        {

                            if (reader["label_no"].ToString() == "34" && cu_code == "02") //냉동일 경우에만 출력
                            {
                                location = label.PointToScreen(Point.Empty);
                                location = this.PointToClient(location);
                                Font labelFont = label.Font;
                                Brush brush = new SolidBrush(label.ForeColor);
                                e.Graphics.DrawString(labelText, labelFont, brush, label.Left, label.Top);

                            }
                            else if (reader["label_no"].ToString() == "46" && conversion_type == "2" && cu_code == "02") //냉동변환일 경우에만 출력
                            {
                                location = label.PointToScreen(Point.Empty);
                                location = this.PointToClient(location);
                                Font labelFont = label.Font;
                                Brush brush = new SolidBrush(label.ForeColor);
                                e.Graphics.DrawString(labelText, labelFont, brush, label.Left, label.Top);

                            }
                        }

                        else
                        {
                            // 라벨 출력
                            location = label.PointToScreen(Point.Empty);
                            location = this.PointToClient(location);
                            Font labelFont = label.Font;
                            Brush brush = new SolidBrush(label.ForeColor);
                            e.Graphics.DrawString(labelText, labelFont, brush, label.Left, label.Top);
                        }
                    }
                }
            }
        }

    }

    // 라벨에서 라벨 번호를 추출하는 도우미 메서드
    private int GetLabelNoFromLabel(Label label)
    {
        // 라벨의 이름에서 숫자 부분을 추출하여 라벨 번호로 반환
        string labelText = label.Name;
        string labelNoString = new string(labelText.Where(char.IsDigit).ToArray());
        int labelNo;
        if (int.TryParse(labelNoString, out labelNo))
        {
            return labelNo;
        }
        else
        {
            // 숫자를 추출할 수 없는 경우 기본값인 -1 반환
            return -1;
        }
    }

}