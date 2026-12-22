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

        string dbcon = ConnectionHelper.GetConnectionString("local"); // new_erp 단일 소스

        using (MySqlConnection mysqlConnection = new MySqlConnection(dbcon))
               {

            mysqlConnection.Open();

            // new_erp: 인쇄 필드 — production_stock 스냅샷 + product_type(라벨정보) + production_order_detail(도축장/무항생) + production_report_number(제조원) 조인.
            //   레거시 컬럼명으로 alias 해 아래 인쇄 본문(reader.GetString) 무수정. 숫자컬럼은 GetString 대비 CAST CHAR.
            //   제품명=primary_label_product_name, 도체번호=carcass_no, 품목보고번호=product_report_code_snapshot(스냅샷).
            string _co = ErpApiClient.ResolveCompanyId(GlobalVariables.com_type);
            string selectQuery = $" SELECT COALESCE(pt.primary_label_product_name,'') AS pro_labelname01, COALESCE(p.grade_label,'') AS pc_name, ";
            // expires_at/produced_date 가 NULL 이면 DATE_FORMAT 도 NULL → reader.GetString 이 SqlNullValueException.
            //   COALESCE(...,'') 로 빈문자 보장(미변환/미동기화 항목에서 인쇄 크래시 방지).
            selectQuery += $" COALESCE(DATE_FORMAT(p.produced_date,'%Y%m%d'),'') AS prod_date, COALESCE(DATE_FORMAT(p.expires_at,'%Y%m%d'),'') AS prod_period, ";
            // 보관방법 — 신 ERP 제품마스터(pt.storage_method)는 전 품목 비어 있어 라벨이 빈칸이 됐다.
            //   보관방법은 storage_type(냉장/냉동/실온)으로 정해지는 고정 문구(레거시 mc_custody 01/02/03)이므로
            //   storage_type 기준으로 직접 찍는다. pt.storage_method 가 채워져 있으면(향후 제품별 지정) 그 값을 우선.
            selectQuery += $" CASE WHEN p.storage_type='frozen' THEN '02' WHEN p.storage_type='ambient' THEN '03' ELSE '01' END AS cu_code, ";
            selectQuery += $" COALESCE(NULLIF(pt.storage_method,''), CASE WHEN p.storage_type='frozen' THEN '-18℃이하 냉동보관' WHEN p.storage_type='ambient' THEN '실온보관' ELSE '-2℃~10℃이하 냉장보관' END) AS cu_name, ";
            selectQuery += $" CAST(p.weight AS CHAR) AS prod_weight, COALESCE(CAST(rn.mm_no AS CHAR),'') AS mm_no, COALESCE(p.trace_number,'') AS prod_inum, ";
            selectQuery += $" COALESCE(p.carcass_no,'') AS prod_dnum, CAST(COALESCE(p.age_months,0) AS CHAR) AS prod_age, ";
            selectQuery += $" COALESCE(p.product_report_code_snapshot,'') AS pro_label_code, COALESCE(p.part_name,'') AS md_name, COALESCE(NULLIF(p.gender,''), d.gender, '') AS os_gender, "; // 성별: 동기화분은 재고 gender 우선, 없으면 원천 detail
            selectQuery += $" '' AS pa_code, CASE WHEN p.storage_type='frozen' THEN '냉동' ELSE '냉장' END AS pa_name, ";
            // 입고사육업체(농가) — 농가명=farmer_name(동기화됨, 과거 코드 오사용 교정). 주소=로컬 ba_company.co_addr 를
            //   거래처코드(counterparty_legacy_code=co_code)로 조인(acc 불필요). ba_company 없으면 서버 동기화분(farmer_address) 폴백.
            selectQuery += $" COALESCE(NULLIF(d.farmer_name,''), NULLIF(bc_local.co_name,''), p.counterparty_legacy_code, '') AS co_name, COALESCE(p.counterparty_legacy_code,'') AS co_code, COALESCE(NULLIF(bc_local.co_addr,''), d.farmer_address, '') AS co_addr, ";
            selectQuery += $" p.barcode AS prod_id, COALESCE(DATE_FORMAT(p.produced_date,'%Y%m%d'),'') AS prod_expiration_date, ";
            selectQuery += $" COALESCE(p.meat_color_grade,'') AS os_meatcolor, COALESCE(p.yield_grade,'') AS prod_cc_name, COALESCE(p.texture_grade,'') AS os_texture, "; // prod_cc_name=육량등급(A/B/C)
            selectQuery += $" COALESCE(CAST(p.branch_id AS CHAR),'') AS prod_area, COALESCE(d.slaughter_house,'') AS bu_name, ";
            selectQuery += $" CAST(COALESCE(d.is_eco_friendly,0) AS CHAR) AS is_eco, ";
            // 공동라벨(무항생/친환경 인증) — 농가(counterparty_legacy_code)+지점(branch_id)으로 조견표 조인(아래 common_label_resolved).
            //   레거시 ba_company.lb_code1~4 + mc_label 대체. category 1=인증번호/2=품목/3=생산자/4=주소.
            selectQuery += $" COALESCE(cl.cert_number,'') AS cl_cert_number, COALESCE(cl.cert_item,'') AS cl_cert_item, COALESCE(cl.producer_name,'') AS cl_producer, COALESCE(cl.address,'') AS cl_address ";
            selectQuery += $" FROM production_stock p ";
            selectQuery += $" LEFT JOIN product_type pt ON pt.company_id=p.company_id AND pt.product_type_code=p.product_code ";
            selectQuery += $" LEFT JOIN production_order_detail d ON d.id = p.raw_meat_record_id ";
            selectQuery += $" LEFT JOIN production_report_number rn ON rn.company_id=p.company_id AND rn.product_code=p.product_code AND (rn.plant_id=p.plant_id OR rn.plant_id IS NULL) ";
            // 농가 실주소 — 레거시 ba_company(로컬 보유)를 거래처코드로 조인(acc 불필요).
            selectQuery += $" LEFT JOIN ba_company bc_local ON bc_local.co_code = p.counterparty_legacy_code ";
            // 공동라벨 조견표(SyncCommonLabelsAsync 가 적재) — 농가×지점으로 그 개체의 무항생 인증 4값을 가져온다.
            //   조인키=발행시점 스냅샷 농가코드(counterparty_legacy_code). 레거시도 발행시점 ba_company.lb_code 를 찍었고,
            //   라벨은 "생산 당시의 농가"를 반영해야 하므로 스냅샷을 정본으로 둔다. 전체 99.2%가 현재 농가코드와 동일.
            //   ~0.8%는 발행 후 detail 농가코드가 재매핑돼 스냅샷과 달라진 건(그 경우 공란 또는 스냅샷 농가 기준으로 출력).
            //   정본을 현재코드(counterparty_company_id)로 바꾸려면 그 값을 로컬에 실어와 조인해야 함(동기화분은 detail 없음 → 스냅샷 폴백 불가피).
            selectQuery += $" LEFT JOIN common_label_resolved cl ON cl.company_id=p.company_id AND cl.partner_company_id=p.counterparty_legacy_code AND cl.branch_id=p.branch_id ";
            selectQuery += $" WHERE p.company_id='{_co}' AND p.barcode = '{prod_barcode}' ";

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

                    // new_erp: 친환경=무항. 무항 라벨(label_type=="2") 이면 공동라벨 조견표(농가×지점)에서
                    //   무항생 인증 4값을 찍는다. 레거시 ba_company.lb_code1~4 + mc_label 대체.
                    //   (기존 production_eco_certification/도축장 매칭·is_eco 게이트 폐기: 인증은 농가×지점별로 등록되고,
                    //    production_eco_certification 은 비어 있어 전부 공란이었다. 농가코드+지점은 위 SELECT 조인으로 해결.)
                    if (label_type == "2")
                    {
                        set_text[12] = reader.GetString("cl_cert_number"); //무항생 인증번호(category 1)
                        set_text[13] = reader.GetString("cl_cert_item");   //무항생 인증품목(category 2)
                        set_text[15] = reader.GetString("cl_producer");    //무항생 생산자(category 3)
                        set_text[16] = reader.GetString("cl_address");     //무항생 주소(category 4)
                    }

                    set_text[17] = reader.GetString("prod_dnum"); //도체번호
                    set_text[18] = reader.GetString("prod_id").Remove(0, reader.GetString("prod_id").Length - 4);//가공번호 그냥 숫자
                    set_text[19] = reader.GetString("pro_label_code"); //품목보고번호
                    set_text[20] = reader.GetString("pa_name");//냉장 냉동 구분
                    // 성별 — 작업지시 detail.gender(거세/암/거/수)를 라벨 표기(거세/암소/수소)로. 과거 md_name(부위명) 오사용 교정.
                    string _gender = reader.GetString("os_gender").Trim();
                    set_text[21] = _gender.StartsWith("거") ? "거세" : (_gender.StartsWith("암") ? "암소" : (_gender.StartsWith("수") ? "수소" : _gender));
                    set_text[22] = "";
                    set_text[23] = "";
                    set_text[24] = "";
                    set_text[25] = "";
                    set_text[26] = "";

                    // 판매원 = 회사(com_type) HQ 주소 — 생산지점(prod_area)과 무관하게 항상 표기.
                    //   과거 prod_area=="3" 게이트는 신ERP 지점번호(영천=1/청주=2)와 안 맞아 판매원이 빈칸으로 빠졌다.
                    if (GlobalVariables.com_type == "2")
                    {
                        set_text[27] = "판매원:주식회사 품 경상북도 영천시 동강포길 29-5";
                    }
                    else
                    {
                        set_text[27] = "판매원:농업회사법인 품 주식회사 대구 동구 동촌로 289 대왕빌딩 4층";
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

                            // 이미지를 읽어옴 — 바코드 이미지 없으면 건너뜀(크래시 방지).
                            if (System.IO.File.Exists(imagePath))
                            {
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
                            
                        }
                        else if (reader["label_no"].ToString() == "37")
                        {

                            // 이미지를 읽어옴 — 바코드 이미지 없으면 건너뜀(크래시 방지).
                            if (System.IO.File.Exists(imagePath))
                            {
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

                            // 이미지를 읽어옴 — 개체번호가 비었거나 이미지 미생성이면 건너뜀(FileNotFound 크래시 방지).
                            if (System.IO.File.Exists(imagePath2))
                            {
                                Image image = Image.FromFile(imagePath2);

                                int desiredWidth = 120; // 원하는 너비
                                int desiredHeight = 20; // 원하는 높이
                                Point location2 = new Point(label.Left, label.Top);
                                e.Graphics.DrawImage(image, new Rectangle(location2.X, location2.Y, desiredWidth, desiredHeight));
                            }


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