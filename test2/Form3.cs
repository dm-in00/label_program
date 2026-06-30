using MySql.Data.MySqlClient;
using MySqlX.XDevAPI.Common;
using Org.BouncyCastle.Asn1.X9;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;

namespace label_program
{
    public partial class Form3 : Form
    {
        string Connerp = ConnectionHelper.GetConnectionString("erp");
        string Conn = ConnectionHelper.GetConnectionString("local");
        private string om_date;
        public event EventHandler<ListViewItemEventArgs> ListViewItemClicked;

        public Form3()
        {
            this.ControlBox = false;
            InitializeComponent();
            listView1.FullRowSelect = true;

        }

        public void SetData(string data)
        {
            om_date = data;
        }


        private void Form3_Load(object sender, EventArgs e)
        {
            this.Text = "작업지시서";
            listView1.SelectedIndexChanged += listView1_ItemSelectionChanged;

            listView1.Size = new Size(1170, 680);

            // Form3가 로드될 때 실행될 코드를 여기에 작성

            if(Program.om_search_type == "all")
            {
                this.button1.BackColor = Color.YellowGreen;

            }else if (Program.om_search_type == "1")
            {
                this.button2.BackColor = Color.YellowGreen;

            }
            else if (Program.om_search_type == "2")
            {
                this.button3.BackColor = Color.YellowGreen;

            }
            else if (Program.om_search_type == "3")
            {
                this.button4.BackColor = Color.YellowGreen;

            }
            else if (Program.om_search_type == "4")
            {
                this.button5.BackColor = Color.YellowGreen;

            }
            else
            {
                Program.om_search_type = "all";
                this.button1.BackColor = Color.YellowGreen;
            }

            //작업지시서 개수 파악
            listView1.ColumnClick += new ColumnClickEventHandler(ListView1_ColumnClick);


            // 나머지 작업은 Form3_Load에서 수행
            LoadData(om_date, Program.om_search_type);
        }



        private void LoadData(string om_date, string om_type)
        {

            using (MySqlConnection conn = new MySqlConnection(Conn))
            {
                try
                {
                    conn.Open();

                    DataSet ds = new DataSet();

                    string sql = $"SELECT os.os_conversion, om.om_method, COUNT(CASE WHEN om.om_odate = '{om_date}' THEN 1 ELSE NULL END) AS cnt ";
                    sql += $"FROM mc_ordermain AS om ";
                    sql += $"INNER JOIN mc_ordersub AS os ON om.om_code = os.om_code ";
                    sql += $"WHERE os.os_conversion != '' ";  // WHERE 조건으로 변경
                    sql += $"GROUP BY om.om_method, os.os_conversion";

                    // SQL 연결 및 명령 설정
                    using (MySqlConnection connect = new MySqlConnection(Conn))
                    {
                        connect.Open();
                        using (MySqlCommand cmd = new MySqlCommand(sql, connect))
                        {
                            using (MySqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string cnt = reader["cnt"].ToString();

                                    if(reader["om_method"].ToString() == "2")
                                    {
                                        button5.Text = "임가공\n(" + cnt + ")";
                                    }
                                    else
                                    {
                                        switch (reader["os_conversion"].ToString())
                                        {
                                            case "1":
                                                button2.Text = "자체생산\n(" + cnt + ")";
                                                break;
                                            case "2":
                                                button3.Text = "냉동변환\n(" + cnt + ")";
                                                break;
                                            case "3":
                                                button4.Text = "제품변환\n(" + cnt + ")";
                                                break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }
            }

            using (MySqlConnection conn2 = new MySqlConnection(Conn))
            {
                try
                {
                    conn2.Open();

                    DataSet ds = new DataSet();
                    string sql = $"SELECT om.*, os.*, c.co_name, d.md_name, e.pc_name FROM mc_ordermain as om ";
                    sql += $" inner join mc_ordersub as os on om.om_code = os.om_code ";
                    sql += $" inner join ba_company c on om.co_code = c.co_code";
                    sql += $" inner join mc_meatdivision d on os.md_code= d.md_code";
                    sql += $" left join mc_productclass e on os.pc_code = e.pc_code";
                    sql += $" WHERE om_odate = '{om_date}' ";

                    if (om_type == "all")
                    {

                    }
                    else if (om_type == "4")
                    {
                        sql += "and om.om_method = '2'";
                    }
                    else
                    {
                        sql += "and os.os_conversion = '" + om_type + "'";
                    }

                    sql += " order by os.om_code asc, os.os_no asc";

                    MySqlDataAdapter adpt = new MySqlDataAdapter(sql, conn2);


                    adpt.Fill(ds, "test1");

                    for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                    {
                        ListViewItem lvi = new ListViewItem();
                        lvi.Text = (i + 1).ToString();
                        lvi.UseItemStyleForSubItems = false;

                        if (ds.Tables[0].Rows[i]["om_method"].ToString() == "1")
                        {
                            lvi.SubItems.Add("자체생산");
                        }
                        else if (ds.Tables[0].Rows[i]["om_method"].ToString() == "2")
                        {
                            lvi.SubItems.Add("임가공");
                        }
                        else if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "1")
                        {
                            lvi.SubItems.Add("자체생산");
                        }
                        else if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "2")
                        {
                            lvi.SubItems.Add("냉동변환");
                        }
                        else if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "3")
                        {
                            lvi.SubItems.Add("제품변환");
                        }
                        else if (ds.Tables[0].Rows[i]["om_method"].ToString() == "4")
                        {
                            lvi.SubItems.Add("임가공");
                        }
                        else
                        {
                            lvi.SubItems.Add("");
                        }

                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_expiration_date"].ToString());

                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_inum"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["om_code"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_no"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_code"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_name"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["md_name"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["pc_name"].ToString());
                        lvi.SubItems.Add("1");
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_coldweight"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_dnum"].ToString());

                        if (ds.Tables[0].Rows[i]["os_eco_type"].ToString() == "2")
                        {
                            lvi.SubItems.Add("무항");
                        }
                        else
                        {
                            lvi.SubItems.Add("일반");
                        }

                        lvi.Tag = new ProductData
                        {
                            CustomProperty1 = ds.Tables[0].Rows[i]["md_code"].ToString(),
                            CustomProperty2 = ds.Tables[0].Rows[i]["pc_code"].ToString(),
                        };


                        if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "2") //냉동변환
                        {
                            lvi.SubItems[0].BackColor = Color.LightBlue;
                            lvi.SubItems[1].BackColor = Color.LightBlue;
                            lvi.SubItems[2].BackColor = Color.LightBlue;
                            lvi.SubItems[3].BackColor = Color.LightBlue;
                            lvi.SubItems[4].BackColor = Color.LightBlue;
                            lvi.SubItems[5].BackColor = Color.LightBlue;
                            lvi.SubItems[6].BackColor = Color.LightBlue;
                            lvi.SubItems[7].BackColor = Color.LightBlue;
                            lvi.SubItems[8].BackColor = Color.LightBlue;
                            lvi.SubItems[9].BackColor = Color.LightBlue;
                            lvi.SubItems[10].BackColor = Color.LightBlue;
                            lvi.SubItems[11].BackColor = Color.LightBlue;
                            lvi.SubItems[12].BackColor = Color.LightBlue;
                            lvi.SubItems[13].BackColor = Color.LightBlue;

                        }
                        else if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "3") //제품변환
                        {
                            lvi.SubItems[0].BackColor = Color.LightYellow;
                            lvi.SubItems[1].BackColor = Color.LightYellow;
                            lvi.SubItems[2].BackColor = Color.LightYellow;
                            lvi.SubItems[3].BackColor = Color.LightYellow;
                            lvi.SubItems[4].BackColor = Color.LightYellow;
                            lvi.SubItems[5].BackColor = Color.LightYellow;
                            lvi.SubItems[6].BackColor = Color.LightYellow;
                            lvi.SubItems[7].BackColor = Color.LightYellow;
                            lvi.SubItems[8].BackColor = Color.LightYellow;
                            lvi.SubItems[9].BackColor = Color.LightYellow;
                            lvi.SubItems[10].BackColor = Color.LightYellow;
                            lvi.SubItems[11].BackColor = Color.LightYellow;
                            lvi.SubItems[12].BackColor = Color.LightYellow;
                            lvi.SubItems[13].BackColor = Color.LightYellow;
                        }

                        if (ds.Tables[0].Rows[i]["os_eco_type"].ToString() == "2")
                        {
                            lvi.SubItems[0].BackColor = Color.LightGreen;
                            lvi.SubItems[1].BackColor = Color.LightGreen;
                            lvi.SubItems[2].BackColor = Color.LightGreen;
                            lvi.SubItems[3].BackColor = Color.LightGreen;

                        }

                        listView1.Items.Add(lvi);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("오류 발생: " + ex.Message);
                }

                conn2.Close();

                ImageList imgList = new ImageList();
                imgList.ImageSize = new Size(1, 40);
                listView1.SmallImageList = imgList;
                listView1.GridLines = true;
            }

        }

        private void listView1_ItemSelectionChanged(object sender, EventArgs e)
        {

            // 선택한 항목이 있는지 확인
            if (listView1.SelectedItems.Count > 0)
            {

                // 선택한 항목의 인덱스 가져오기
                int selectedIndex = listView1.SelectedItems[0].Index;

                // 선택한 항목의 색상 변경
                for (int i = 0; i < listView1.Items.Count; i++)
                {
                    if (i == selectedIndex)
                    {
                        listView1.Items[i].BackColor = Color.Yellow; // 선택한 항목의 색상 변경
                        listView1.Items[i].ForeColor = Color.Black; // 선택한 항목의 텍스트 색상 변경
                    }
                    else
                    {
                        listView1.Items[i].BackColor = listView1.BackColor; // 선택하지 않은 항목의 색상을 초기화
                        listView1.Items[i].ForeColor = listView1.ForeColor; // 선택하지 않은 항목의 텍스트 색상을 초기화
                    }
                }


                this.Close();

                // 선택한 항목의 정보를 이벤트를 통해 전달
                ListViewItemClicked?.Invoke(this, new ListViewItemEventArgs(listView1.SelectedItems[0]));

            }

        }

        private void button7_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.button1.BackColor = Color.YellowGreen;
            this.button2.BackColor = Color.Gainsboro;
            this.button3.BackColor = Color.Gainsboro;
            this.button4.BackColor = Color.Gainsboro;
            this.button5.BackColor = Color.Gainsboro;

            Program.om_search_type = "all";

            listView1.Items.Clear();
            LoadData(om_date, Program.om_search_type);

        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.button1.BackColor = Color.Gainsboro;
            this.button2.BackColor = Color.YellowGreen;
            this.button3.BackColor = Color.Gainsboro;
            this.button4.BackColor = Color.Gainsboro;
            this.button5.BackColor = Color.Gainsboro;

            Program.om_search_type = "1";

            listView1.Items.Clear();
            LoadData(om_date, Program.om_search_type);

        }

        private void button3_Click(object sender, EventArgs e)
        {
            this.button1.BackColor = Color.Gainsboro;
            this.button2.BackColor = Color.Gainsboro;
            this.button3.BackColor = Color.YellowGreen;
            this.button4.BackColor = Color.Gainsboro;
            this.button5.BackColor = Color.Gainsboro;

            Program.om_search_type = "2";

            listView1.Items.Clear();
            LoadData(om_date, Program.om_search_type);

        }

        private void button4_Click(object sender, EventArgs e)
        {
            this.button1.BackColor = Color.Gainsboro;
            this.button2.BackColor = Color.Gainsboro;
            this.button3.BackColor = Color.Gainsboro;
            this.button4.BackColor = Color.YellowGreen;
            this.button5.BackColor = Color.Gainsboro;

            Program.om_search_type = "3";

            listView1.Items.Clear();
            LoadData(om_date, Program.om_search_type);

        }

        private void button8_Click(object sender, EventArgs e)
        {
            int scrollAmount = 10;

            // 현재 스크롤 위치에서 일정 수치만큼 내리기
            if (listView1.Items.Count > 0)
            {
                int newTopIndex = Math.Max(0, listView1.TopItem.Index - scrollAmount);
                listView1.TopItem = listView1.Items[newTopIndex];
            }
        }

        private void button9_Click(object sender, EventArgs e)
        {
            int scrollAmount = 10;

            // 현재 스크롤 위치에서 일정 수치만큼 내리기
            if (listView1.Items.Count > 0)
            {
                int newIndex = Math.Min(listView1.Items.Count - 1, listView1.TopItem != null ? listView1.TopItem.Index + scrollAmount : 0);
                listView1.TopItem = listView1.Items[newIndex];
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            this.button1.BackColor = Color.Gainsboro;
            this.button2.BackColor = Color.Gainsboro;
            this.button3.BackColor = Color.Gainsboro;
            this.button4.BackColor = Color.Gainsboro;
            this.button5.BackColor = Color.YellowGreen;

            listView1.Items.Clear();
            LoadData(om_date, "4");
        }

        private void button6_Click(object sender, EventArgs e)
        {
            string prod_area = "";
            try
            {
                using (MySqlConnection areaConnection = new MySqlConnection(Conn))
                {
                    try
                    {
                        areaConnection.Open();

                        string query = "SELECT pc_no, part from main_setting";

                        MySqlCommand areacommand = new MySqlCommand(query, areaConnection);

                        using (MySqlDataReader areareader = areacommand.ExecuteReader())
                        {
                            while (areareader.Read())
                            {
                                prod_area = Convert.ToString((int)areareader["part"]);
                            }
                        }

                        areaConnection.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error accessing main_setting: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }

                using (MySqlConnection mysqlConnection = new MySqlConnection(Connerp))
                using (MySqlConnection mysqlConnection1 = new MySqlConnection(Conn))
                {
                    try
                    {
                        mysqlConnection.Open();
                        mysqlConnection1.Open();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error opening database connections: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    string om_date = DateTime.Now.ToString("yyyyMMdd");
                    string selectQuery = $"SELECT om_no, om_code, om_odate, om_otime, co_code, co_scode, mm_no, om_memo, bu_code, fa_code, br_code, sp_code, om_method, co_name2 FROM mc_ordermain WHERE om_odate = '{om_date}' AND prod_area = '{prod_area}'";

                    MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection);

                    try
                    {
                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                while (reader.Read())
                                {
                                    string om_code = reader.GetString("om_code");

                                    try
                                    {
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
                                                try
                                                {
                                                    sqlServerConnection.Open();
                                                    mysqlConnection2.Open();

                                                    insertCommand.ExecuteNonQuery();

                                                    string selectQuery2 = $"SELECT om_code, os_no, md_code, pc_code, cc_name, os_num, os_coldweight, os_tailweight, os_weight, os_inum, os_dnum, os_division,";
                                                    selectQuery2 += $" os_age, mm_no, fa_code, os_expiration_date, os_conversion, os_eco_type, os_meatcolor, os_texture FROM mc_ordersub WHERE om_code = '{om_code}' ";

                                                    Console.WriteLine(selectQuery2);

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

                                                            try
                                                            {
                                                                using (MySqlCommand insertCommand2 = new MySqlCommand(insertQuery2, sqlServerConnection))
                                                                {
                                                                    insertCommand2.ExecuteNonQuery();
                                                                }
                                                            }
                                                            catch (Exception ex)
                                                            {
                                                                MessageBox.Show($"인터넷 연결이 불안정합니다1. ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                                            }
                                                        }
                                                    }
                                                }
                                                catch (Exception ex)
                                                {
                                                    MessageBox.Show($"인터넷 연결이 불안정합니다2. ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                                }
                                            }
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        MessageBox.Show($"인터넷 연결이 불안정합니다3. ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    }
                                }
                            }
                            reader.Close();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"인터넷 연결이 불안정합니다4. ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }


                    try
                    {
                        mysqlConnection.Close();
                        mysqlConnection1.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"인터넷 연결이 불안정합니다5. ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"인터넷 연결이 불안정합니다6. ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            database.CopyCompanyData(
                ConnectionHelper.GetConnectionString("local"),
                ConnectionHelper.GetConnectionString("erp"),
                prod_area
            );

            this.button1.BackColor = Color.YellowGreen;
            this.button2.BackColor = Color.Gainsboro;
            this.button3.BackColor = Color.Gainsboro;
            this.button4.BackColor = Color.Gainsboro;
            this.button5.BackColor = Color.Gainsboro;

            listView1.Items.Clear();
            LoadData(om_date, "all");
        }

        private void ListView1_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            // 현재 정렬 순서를 얻습니다.
            SortOrder sortOrder = listView1.Sorting;

            // 동일한 열을 클릭하면 정렬 순서를 토글합니다.
            if (listView1.Sorting == SortOrder.Ascending)
            {
                sortOrder = SortOrder.Descending;
            }
            else
            {
                sortOrder = SortOrder.Ascending;
            }

            // ListViewItemSorter를 설정하여 항목을 정렬합니다.
            listView1.ListViewItemSorter = new ListViewItemComparer(e.Column, sortOrder);
            listView1.Sorting = sortOrder;

            // ListView를 다시 그립니다.
            listView1.Sort();
        }

    }

}
