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

        /// <summary>
        /// Form1 달력 날짜가 바뀌면 호출된다 — 작업지시 목록을 새 날짜(yyyyMMdd)로 다시 조회한다.
        /// 현재 구분 탭(Program.om_search_type)은 유지. Form1 과 같은 UI 스레드에서 호출되므로 직접 LoadData.
        /// </summary>
        public void RefreshForDate(string prodDateYyyyMMdd)
        {
            if (string.IsNullOrEmpty(prodDateYyyyMMdd)) return;
            if (!IsHandleCreated || IsDisposed) return;
            om_date = prodDateYyyyMMdd;
            // LoadData 는 append-only(Items.Add)라 다른 호출부처럼 먼저 비워야 날짜 변경 시 이전 행이 쌓이지 않는다.
            listView1.Items.Clear();
            LoadData(om_date, Program.om_search_type);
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

                    // new_erp: 작업지시 개수(work_method 별). 레거시 om_method/os_conversion 을 work_method 로 합성해 버튼 로직 재사용.
                    string _co = ErpApiClient.ResolveCompanyId(GlobalVariables.com_type);
                    // company_id 는 production_order 가 아니라 production_order_detail 에 있으므로 조인해서 필터.
                    string sql = $"SELECT CASE o.work_method WHEN '임가공' THEN '2' ELSE '1' END AS om_method, ";
                    sql += $"CASE o.work_method WHEN '자체생산' THEN '1' WHEN '냉동변환' THEN '2' WHEN '제품변환' THEN '3' ELSE '' END AS os_conversion, ";
                    sql += $"COUNT(*) AS cnt ";
                    sql += $"FROM production_order o JOIN production_order_detail d ON d.id = o.id ";
                    sql += "WHERE d.company_id = @co AND o.production_date = @pd ";
                    sql += "GROUP BY o.work_method";

                    // SQL 연결 및 명령 설정
                    using (MySqlConnection connect = new MySqlConnection(Conn))
                    {
                        connect.Open();
                        using (MySqlCommand cmd = new MySqlCommand(sql, connect))
                        {
                            cmd.Parameters.AddWithValue("@co", _co);
                            cmd.Parameters.AddWithValue("@pd", NewErpRepository.ToIsoDate(om_date));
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
                    // new_erp: 작업지시 목록 — production_order(o) ⨝ production_order_detail(d). 레거시 컬럼명으로 alias 해 아래 채움 loop 재사용.
                    //   co_code=buyer_code(바코드 원천, 4자리/98000- 형식 그대로), os_dnum=carcass_number, os_inum=trace_number, 구분=work_method.
                    string _coId = ErpApiClient.ResolveCompanyId(GlobalVariables.com_type);
                    string sql = $"SELECT ";
                    sql += $" CASE o.work_method WHEN '임가공' THEN '2' ELSE '1' END AS om_method, ";
                    sql += $" CASE o.work_method WHEN '자체생산' THEN '1' WHEN '냉동변환' THEN '2' WHEN '제품변환' THEN '3' ELSE '1' END AS os_conversion, ";
                    sql += $" DATE_FORMAT(o.production_date,'%Y%m%d') AS os_expiration_date, ";  // 변환일 표시(=생산일)
                    sql += $" d.trace_number AS os_inum, d.id AS om_code, '1' AS os_no, ";
                    // 농가코드 = buyer_code 우선, 없으면 counterparty_company_id(농가 거래처코드 97000-xxx). buyer_code 가 빈 건이 많아 폴백 필수.
                    //   농가명 = farmer_name(거래처명 비정규화, 대부분 채워짐).
                    sql += $" COALESCE(NULLIF(o.buyer_code,''), d.counterparty_company_id) AS co_code, d.farmer_name AS co_name, ";
                    sql += $" d.product_name AS md_name, d.gender AS gender, d.grade AS pc_name, d.marbling AS marbling, ";
                    sql += $" d.cold_weight AS os_coldweight, d.carcass_number AS os_dnum, ";
                    // 무항/일반 판정 정본 = 재고 label_type_snapshot(레거시 mc_production.prod_labelname 이관). 개체(trace)의 재고 중
                    //   label_type_snapshot='무항' 이 하나라도 있으면 무항(2). d.is_eco_friendly 는 대부분 비어 신뢰불가라 폴백으로만 둔다.
                    sql += $" CASE WHEN EXISTS (SELECT 1 FROM production_stock ps WHERE ps.company_id=d.company_id AND ps.trace_number=d.trace_number AND ps.label_type_snapshot='무항' AND ps.delete_flag=0) OR d.is_eco_friendly=1 THEN '2' ELSE '1' END AS os_eco_type, ";
                    sql += $" '' AS md_code, d.grade AS pc_code, "; // pc_code=등급 → 제품버튼 필터(부위는 화면 버튼으로 선택)
                    sql += $" o.branch_id AS branch_id "; // 도체 지점 → 기본생산/예약 회색 판정용
                    sql += $" FROM production_order o JOIN production_order_detail d ON d.id = o.id ";
                    sql += " WHERE d.company_id = @co AND o.production_date = @pd ";

                    if (om_type == "all")
                    {

                    }
                    else if (om_type == "4")
                    {
                        sql += " and o.work_method = '임가공'";
                    }
                    else if (om_type == "1")
                    {
                        sql += " and o.work_method = '자체생산'";
                    }
                    else if (om_type == "2")
                    {
                        sql += " and o.work_method = '냉동변환'";
                    }
                    else if (om_type == "3")
                    {
                        sql += " and o.work_method = '제품변환'";
                    }

                    sql += " order by d.id asc";

                    MySqlCommand listCmd = new MySqlCommand(sql, conn2);
                    listCmd.Parameters.AddWithValue("@co", _coId);
                    listCmd.Parameters.AddWithValue("@pd", NewErpRepository.ToIsoDate(om_date));
                    MySqlDataAdapter adpt = new MySqlDataAdapter(listCmd);


                    adpt.Fill(ds, "test1");

                    for (int i = 0; i < ds.Tables[0].Rows.Count; i++)
                    {
                        ListViewItem lvi = new ListViewItem();
                        lvi.Text = (i + 1).ToString();
                        lvi.UseItemStyleForSubItems = false;

                        // 생산구분 라벨 — 임가공(om_method=2)을 먼저 가르고, 나머지는 os_conversion(2 냉동변환/3 제품변환/그 외 자체생산)으로.
                        //   ⚠️ 기존 버그: om_method=='1'(=임가공 아닌 전부)을 맨 앞에서 '자체생산'으로 잡아, 냉동변환/제품변환이
                        //      전부 '자체생산'으로 찍혔다 → 클릭 시 os_type=1 로 오판정되어 냉동변환 하단목록이 빔.
                        //      상단 개수 버튼 로직(om_method==2 먼저, 그다음 os_conversion)과 순서를 일치시킨다.
                        if (ds.Tables[0].Rows[i]["om_method"].ToString() == "2")
                        {
                            lvi.SubItems.Add("임가공");
                        }
                        else if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "2")
                        {
                            lvi.SubItems.Add("냉동변환");
                        }
                        else if (ds.Tables[0].Rows[i]["os_conversion"].ToString() == "3")
                        {
                            lvi.SubItems.Add("제품변환");
                        }
                        else
                        {
                            lvi.SubItems.Add("자체생산");
                        }

                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_expiration_date"].ToString());

                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_inum"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["om_code"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["os_no"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_code"].ToString());
                        lvi.SubItems.Add(ds.Tables[0].Rows[i]["co_name"].ToString());
                        // 축종명 = 성별 라벨(거세/암소/비거세)만 표시 — 지금은 한우뿐이라 종 접두어 불필요.
                        //   gender 값(거/암/비거세 등)을 라벨로. 순서 주의: "비거세"가 "거"를 포함하므로 암→비거→거 순.
                        string _gd = ds.Tables[0].Rows[i]["gender"].ToString().Trim();
                        string _genderLabel = _gd.Contains("암") ? "암소"
                            : (_gd.Contains("비거") ? "비거세"
                            : (_gd.Contains("거") ? "거세" : _gd));
                        lvi.SubItems.Add(_genderLabel);
                        // 등급은 육질등급만 표시 — 서버 grade 는 "1++B"(육질+육량). 끝 육량등급(A/B/C)을 떼고,
                        //   1++ 는 마블링(marbling 7/8/9)을 붙여 "1++(9)" 형태로(제품 등급표기와 동일). 그 외는 육질 그대로.
                        string _pcName = ds.Tables[0].Rows[i]["pc_name"].ToString().Trim();
                        if (_pcName.Length > 1)
                        {
                            char _l = char.ToUpper(_pcName[_pcName.Length - 1]);
                            if (_l == 'A' || _l == 'B' || _l == 'C') _pcName = _pcName.Substring(0, _pcName.Length - 1);
                        }
                        if (_pcName == "1++")
                        {
                            string _mb = ds.Tables[0].Rows[i]["marbling"].ToString().Trim();
                            if (_mb == "7" || _mb == "8" || _mb == "9") _pcName = "1++(" + _mb + ")";
                        }
                        lvi.SubItems.Add(_pcName);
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
                            // 제품필터 등급키 = 표시와 동일한 형식화 등급(_pcName: 1++는 "1++(9)", 그 외 육질). 마블링별 정확일치용.
                            CustomProperty2 = _pcName,
                            CustomProperty3 = ds.Tables[0].Rows[i]["branch_id"].ToString(), // 도체 지점(branch_id)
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

            // 현재 스크롤 위치에서 일정 수치만큼 내리기 (TopItem 은 항목이 있어도 null 일 수 있어 null 체크)
            if (listView1.Items.Count > 0 && listView1.TopItem != null)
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

        private async void button6_Click(object sender, EventArgs e)
        {
            // 자료수신 = Form1 이 현재 선택한 날짜(GlobalVariables.prod_date)로 수신한다.
            //   Form3 오픈 시 넘겨받은 om_date 는 그 뒤 Form1 에서 날짜를 바꿨으면 stale 이므로, 클릭 시점 최신값으로 갱신.
            if (!string.IsNullOrEmpty(GlobalVariables.prod_date))
                om_date = GlobalVariables.prod_date;

            // new_erp: 작업지시 가져오기 = 전체 동기화(작업지시/제품/마스터/보고번호). 레거시 erp→local mc_* 복사 대체.
            //   ★ 반드시 Task.Run(백그라운드)에서 — UI 스레드에서 직접 .GetResult() 하면 async continuation 이
            //     멈춘 UI 스레드로 못 돌아와 데드락(영구 멈춤)이 난다(Program.cs 부팅 동기화와 동일 이유).
            var _btn = sender as Control;
            if (_btn != null) _btn.Enabled = false;   // 동기화 중 중복 클릭 방지
            try
            {
                await Task.Run(() => NewErpRepository.RunFullSync(ConnectionHelper.GetConnectionString("local"), GlobalVariables.com_type, NewErpRepository.ToIsoDate(om_date)));
            }
            catch (Exception _syncEx)
            {
                MessageBox.Show($"작업지시 동기화 오류: {_syncEx.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (_btn != null) _btn.Enabled = true;
            }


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
