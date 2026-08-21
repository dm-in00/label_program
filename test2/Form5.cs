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

namespace Label_program
{
    public partial class Form5 : Form
    {
        string Conn = ConnectionHelper.GetConnectionString("local");

        string prod_inum = "";
        string om_date = "";

        public Form5(string inum, string prod_date)
        {
            InitializeComponent();
            prod_inum = inum;
            om_date = prod_date;

            listView1.ColumnClick += new ColumnClickEventHandler(ListView1_ColumnClick);

        }

        private void Form5_Load(object sender, EventArgs e)
        {
            this.Text = "생산내역 조회";
            listView1.Size = new Size(1170, 650);

            using (MySqlConnection conn2 = new MySqlConnection(Conn))
            {
                conn2.Open();

                DataSet ds = new DataSet();
                // new_erp: 생산내역 — production_stock 스냅샷(레거시 컬럼명으로 alias). co_name은 counterparty_legacy_code(농가 거래처코드)로 표시.
                string _co = ErpApiClient.ResolveCompanyId(GlobalVariables.com_type);
                string sql = $"select barcode as prod_id, product_code as pro_code, product_name as pro_name, ";
                sql += $" counterparty_legacy_code as co_name, weight as prod_weight, trace_number as prod_inum, ";
                sql += $" barcode as prod_barcode, b_grade_flag as prod_hajaflag, '01' as cu_code from production_stock ";
                sql += $" WHERE company_id = '{_co}' and delete_flag = 0 and trace_number = '{prod_inum}' ";
                sql += $" and produced_date = '{NewErpRepository.ToIsoDate(om_date)}'";
                sql += $" order by id desc";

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

                    string prod_barcode = ds.Tables[0].Rows[i]["prod_barcode"].ToString();

                    string result = prod_barcode.Substring(prod_barcode.Length - 5, 4);


                    lvi.SubItems.Add(result);
                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["prod_inum"].ToString());

                    // cu_code가 2일 때 배경색을 변경
                    if (ds.Tables[0].Rows[i]["cu_code"].ToString() == "02")
                    {
                        lvi.BackColor = Color.LightSkyBlue; // 원하는 색상으로 변경
                    }

                    // prod_hajaflag가 1일 때 배경색을 변경
                    if (ds.Tables[0].Rows[i]["prod_hajaflag"].ToString() == "1")
                    {
                        lvi.BackColor = Color.Tomato; // 원하는 색상으로 변경
                    }

                    lvi.Selected = false;

                    listView1.Items.Add(lvi);
                    listView1.Font = new Font("굴림", 12, FontStyle.Bold);
                    listView1.Columns[3].TextAlign = HorizontalAlignment.Left;

                }

                conn2.Close();

                ImageList imgList = new ImageList();
                imgList.ImageSize = new Size(1, 40);
                listView1.SmallImageList = imgList;
                listView1.GridLines = true;
                listView1.FullRowSelect = true;


            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            int scrollAmount = 10;

            // 현재 스크롤 위치에서 일정 수치만큼 내리기
            if (listView1.Items.Count > 0)
            {
                int newTopIndex = Math.Max(0, listView1.TopItem.Index - scrollAmount);
                listView1.TopItem = listView1.Items[newTopIndex];
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            int scrollAmount = 10;

            // 현재 스크롤 위치에서 일정 수치만큼 내리기
            if (listView1.Items.Count > 0)
            {
                int newIndex = Math.Min(listView1.Items.Count - 1, listView1.TopItem != null ? listView1.TopItem.Index + scrollAmount : 0);
                listView1.TopItem = listView1.Items[newIndex];
            }
        }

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

        }
    }
}
