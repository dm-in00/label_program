using label_program;
using Label_program;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using ZXing;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

public class PrintExample2 : Form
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

    string conversion_type = "";
    string[] set_text = new string[50];

    // 수정: List<Label>을 받는 생성자 추가
    public PrintExample2(string barcode, string label_type_set, string part, string os_type, string[] additionalInfo)
    {

        if (label_type_set == "1")
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 104, 103);
        }
        else if (label_type_set == "2")
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 98, 115);
        }
        else if (label_type_set == "3")
        {
            printDocument.DefaultPageSettings.PaperSize = new PaperSize("Custom", 100, 100);
        }

        set_text = additionalInfo;

        conversion_type = os_type;
        label_type = label_type_set;
        prod_barcode = barcode;

        if (prod_barcode == "")
        {
            MessageBox.Show("바코드 오류");
            return;

        }

        Console.WriteLine(prod_barcode);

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

        string cu_code = "";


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
                        if (set_text[i - 1] != "" && set_text[i - 1] != null)
                        {
                            labelText = set_text[i - 1];
                        }
                        else
                        {
                            labelText = reader["label_item"].ToString();

                        }

                        Console.WriteLine(i+"번째 값: "+ set_text[i - 1] + " 들어간값 : " + labelText);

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

                        // 이미지 파일 경로
                        if (prod_barcode == "1234567800000-00000123456789123456")
                        {
                            imagePath = @"barcode_img\1234567800000-00000123456789123456.png";

                        }
                        else
                        {
                            imagePath = @"barcode_img\" + prod_barcode + ".png";

                        }

                        if (reader["label_no"].ToString() == "36")
                        {
                            // 이미지를 읽어옴
                            Image image = Image.FromFile(imagePath);

                            // 이미지를 90도 회전
                            image.RotateFlip(RotateFlipType.Rotate270FlipNone);

                            // 이미지를 출력할 위치를 지정합니다.
                            Point location2 = new Point(label.Left, label.Top);

                            // 이미지를 출력합니다.
                            e.Graphics.DrawImage(image, location2);

                            PointF textLocation = new PointF(label.Left + 28, label.Top + image.Height);
                            Font boldFont = new Font("굴림", 9, FontStyle.Bold);
                            GraphicsState state = e.Graphics.Save();
                            e.Graphics.TranslateTransform(textLocation.X, textLocation.Y);
                            e.Graphics.RotateTransform(270);
                            e.Graphics.DrawString(prod_barcode, boldFont, Brushes.Black, 0, 0);
                            e.Graphics.Restore(state);
                            image.RotateFlip(RotateFlipType.Rotate90FlipNone);

                            boldFont.Dispose();

                        }
                        else if (reader["label_no"].ToString() == "37")
                        {

                            // 이미지를 읽어옴
                            Image image = Image.FromFile(imagePath);

                            // 이미지를 출력할 위치를 지정합니다.
                            Point location2 = new Point(label.Left, label.Top);

                            // 이미지를 출력합니다.
                            e.Graphics.DrawImage(image, location2);

                            PointF textLocation = new PointF(label.Left + 10, label.Top + image.Height + 1);
                            Font boldFont = new Font("굴림", 9, FontStyle.Bold);
                            e.Graphics.DrawString(prod_barcode, boldFont, Brushes.Black, textLocation);
                            boldFont.Dispose();


                        }
                        else if (reader["label_no"].ToString() == "35")
                        {

                            // 이미지를 읽어옴
                            if (prod_barcode == "1234567800000-00000123456789123456")
                            {
                                imagePath2 = @"barcode_img\001234567890.png";
                            }
                            else
                            {
                                imagePath2 = @"barcode_img\" + labelText + ".png";

                            }

                            Console.WriteLine("이미지 위치 : " + imagePath2);

                            // 이미지를 읽어옴
                            Image image = Image.FromFile(imagePath2);

                            // 이미지를 출력할 위치를 지정합니다.
                            Point location2 = new Point(label.Left, label.Top);

                            // 이미지를 출력합니다.
                            e.Graphics.DrawImage(image, location2);
                        }
                        else if (reader["label_no"].ToString() == "34" || reader["label_no"].ToString() == "46" || reader["label_no"].ToString() == "47") //냉동일경우
                        {
                            Console.WriteLine("냉동 유무 : "+set_text[20]);
                            if (reader["label_no"].ToString() == "34" && set_text[20] == "냉동") //냉동일 경우에만 출력
                            {
                                location = label.PointToScreen(Point.Empty);
                                location = this.PointToClient(location);
                                Font labelFont = label.Font;
                                Brush brush = new SolidBrush(label.ForeColor);
                                e.Graphics.DrawString(labelText, labelFont, brush, label.Left, label.Top);

                            }
                            else if (reader["label_no"].ToString() == "46" && set_text[20] == "냉동" && conversion_type == "2") //냉동변환일 경우에만 출력
                            {
                                location = label.PointToScreen(Point.Empty);
                                location = this.PointToClient(location);
                                Font labelFont = label.Font;
                                Brush brush = new SolidBrush(label.ForeColor);
                                e.Graphics.DrawString(labelText, labelFont, brush, label.Left, label.Top);

                            }
                            else if (reader["label_no"].ToString() == "47" && set_text[20] == "냉동") //냉동변환일 경우에만 출력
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