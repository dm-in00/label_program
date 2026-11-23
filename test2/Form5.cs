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
                // trace_number(prod_inum)은 외부 입력이라 파라미터화(따옴표로 쿼리 깨짐/주입 방지).
                string sql = "select s.barcode as prod_id, s.product_code as pro_code, s.product_name as pro_name, " +
                    // 농가명: production_stock 엔 없으므로 개체번호(trace)로 작업지시 상세에서 조회(과거 co_name=농가코드 버그 수정).
                    " (select d.farmer_name from production_order_detail d where d.trace_number=s.trace_number limit 1) as co_name, " +
                    " s.weight as prod_weight, s.trace_number as prod_inum, " +
                    " s.barcode as prod_barcode, s.b_grade_flag as prod_hajaflag, '01' as cu_code, " +
                    // 가공번호: 저장된 production_no 우선, 없으면 PC번호+생산일+그날 순번 계산(바코드 아님).
                    " coalesce(nullif(s.production_no,''), concat((select pc_no from main_setting limit 1), date_format(s.produced_date,'%Y%m%d'), lpad((select count(*) from production_stock x where x.company_id=s.company_id and x.produced_date=s.produced_date and x.delete_flag=0 and x.id<=s.id),4,'0'))) as proc_no " +
                    " from production_stock s " +
                    " WHERE s.company_id = @co and s.delete_flag = 0 and s.trace_number = @tn " +
                    " and s.produced_date = @pd" +
                    " order by s.id desc";

                MySqlCommand cmd2 = new MySqlCommand(sql, conn2);
                cmd2.Parameters.AddWithValue("@co", _co);
                cmd2.Parameters.AddWithValue("@tn", prod_inum);
                cmd2.Parameters.AddWithValue("@pd", NewErpRepository.ToIsoDate(om_date));
                MySqlDataAdapter adpt = new MySqlDataAdapter(cmd2);


                adpt.Fill(ds, "test1");

                for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                {
                    ListViewItem lvi = new ListViewItem();

                    lvi.Text = (i + 1).ToString();

                    lvi.SubItems.Add(ds.Tables[0].Rows[i]["proc_no"].ToString()); // 가공번호(바코드 아님)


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

            // 현재 스크롤 위치에서 일정 수치만큼 내리기 (TopItem 은 항목이 있어도 null 일 수 있어 null 체크)
            if (listView1.Items.Count > 0 && listView1.TopItem != null)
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
