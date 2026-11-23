using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace label_program
{
    internal class database
    {
        private static int mess_check = 0;

        public static void CopyData(string local_conn, string erp_conn)
        {
            string prod_area = "";

            List<string> tablesToCopy = new List<string> {"mc_place", "mc_butchery", "mc_custody", "mc_factory", "mc_manufacturer", "mc_label",
            "mc_meatdivision", "mc_packing", "mc_period", "mc_productclass", "mc_productmaterial", "mc_productserialnumbersub", "mc_productpart", "ba_dailyend"};

            try
            {
                using (MySqlConnection sqlServerConnection = new MySqlConnection(local_conn))
                {
                    sqlServerConnection.Open();

                    string query = "SELECT pc_no, part FROM main_setting";
                    MySqlCommand command = new MySqlCommand(query, sqlServerConnection);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            prod_area = Convert.ToString(reader["part"]);
                        }
                    }
                }

                using (MySqlConnection mysqlConnection = new MySqlConnection(erp_conn))
                using (MySqlConnection sqlServerConnection = new MySqlConnection(local_conn))
                {
                    mysqlConnection.Open();
                    sqlServerConnection.Open();

                    foreach (string tableName in tablesToCopy)
                    {
                        try
                        {
                            string deleteQuery = $"TRUNCATE {tableName}";
                            using (MySqlCommand deleteCommand = new MySqlCommand(deleteQuery, sqlServerConnection))
                            {
                                deleteCommand.ExecuteNonQuery();
                            }

                            string query = $"SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'hanwoo' AND TABLE_NAME = '{tableName}'";
                            string columnNames = "";

                            using (MySqlCommand command = new MySqlCommand(query, sqlServerConnection))
                            {
                                using (MySqlDataReader reader = command.ExecuteReader())
                                {
                                    while (reader.Read())
                                    {
                                        columnNames += reader.GetString(0) + ", ";
                                    }
                                }
                            }

                            columnNames = columnNames.TrimEnd(',', ' ');

                            string selectQuery = $"SELECT {columnNames} FROM {tableName}";

                            using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                            {
                                using (MySqlDataReader reader = selectCommand.ExecuteReader())
                                {
                                    
                                    while (reader.Read())
                                    {
                                        StringBuilder values = new StringBuilder();
                                        StringBuilder columns = new StringBuilder();

                                        for (int i = 0; i < reader.FieldCount; i++)
                                        {
                                            if (!reader.IsDBNull(i))
                                            {
                                                columns.Append(reader.GetName(i)).Append(",");
                                                values.Append("'").Append(reader.GetValue(i).ToString().Replace("'", "''")).Append("',");
                                            }
                                        }

                                        columns.Length--; // 마지막 쉼표 제거
                                        values.Length--;  // 마지막 쉼표 제거

                                        string insertQuery = $"INSERT INTO {tableName} ({columns}) VALUES ({values})";

                                        try
                                        {
                                            using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                            {
                                                insertCommand.ExecuteNonQuery();
                                            }
                                        }
                                        catch (MySqlException ex)
                                        {
                                            if(mess_check == 0)
                                            {
                                                System.Windows.Forms.MessageBox.Show($"인터넷 연결이 불안정합니다. (ERP 기초 데이터1)" + tableName);
                                                mess_check = 1;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            if (mess_check == 0)
                            {
                                System.Windows.Forms.MessageBox.Show($"인터넷 연결이 불안정합니다. (ERP 기초 데이터2)" + tableName);
                                mess_check = 1;
                            }
                        }
                    }
                }

                CopyManagerData(local_conn, erp_conn, prod_area);
                CopyProductData(local_conn, erp_conn);
                CopyCompanyData(local_conn, erp_conn, prod_area);
                CopyOrderData(local_conn, erp_conn, prod_area);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"인터넷 연결이 불안정합니다. (ERP 기초 데이터)");
            }
        }

        private static void CopyManagerData(string local_conn, string erp_conn, string prod_area)
        {
            try
            {
                using (MySqlConnection sqlServerConnection = new MySqlConnection(local_conn))
                using (MySqlConnection mysqlConnection = new MySqlConnection(erp_conn))
                {
                    try
                    {
                        sqlServerConnection.Open();
                        mysqlConnection.Open();
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (로그인정보1) ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                            return;
                        }

                    }

                    try
                    {
                        string deleteQuery = "TRUNCATE manager";
                        using (MySqlCommand deleteCommand = new MySqlCommand(deleteQuery, sqlServerConnection))
                        {
                            deleteCommand.ExecuteNonQuery();
                        }
                    }
                    catch (MySqlException ex)
                    {

                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (로그인정보2) ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }

                    }
                    string today = DateTime.Now.ToString("yyyy-MM-dd");

                    string selectQuery = $"SELECT uid, id, jumin1 as pwd, name, position, status, firstpart, part, DATE_FORMAT(startdate, '%Y-%m-%d') as startdate, DATE_FORMAT(enddate, '%Y-%m-%d') as enddate FROM hanwoo_account_db.manager WHERE (enddate = '0000-00-00' or enddate >= '{today}')";

                    try
                    {
                        using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                StringBuilder values = new StringBuilder();
                                StringBuilder columns = new StringBuilder();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    if (!reader.IsDBNull(i))
                                    {
                                        columns.Append(reader.GetName(i)).Append(",");
                                        values.Append("'").Append(reader.GetValue(i).ToString().Replace("'", "''")).Append("',");
                                    }
                                }

                                columns.Length--; // 마지막 쉼표 제거
                                values.Length--;  // 마지막 쉼표 제거

                                string insertQuery = $"INSERT INTO manager ({columns}) VALUES ({values})";

                                try
                                {
                                    using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                    {
                                        insertCommand.ExecuteNonQuery();
                                    }
                                }
                                catch (MySqlException ex)
                                {

                                    if (mess_check == 0)
                                    {
                                        MessageBox.Show($"인터넷 연결이 불안정 합니다. (로그인정보3) ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        mess_check = 1;
                                    }
                                }
                            }
                        }
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (로그인정보4) ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (mess_check == 0)
                {
                    MessageBox.Show($"인터넷 연결이 불안정 합니다. (로그인정보5) ", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    mess_check = 1;
                }
            }
        }

        private static void CopyProductData(string local_conn, string erp_conn)
        {
            try
            {
                using (MySqlConnection sqlServerConnection = new MySqlConnection(local_conn))
                using (MySqlConnection mysqlConnection = new MySqlConnection(erp_conn))
                {
                    try
                    {
                        sqlServerConnection.Open();
                        mysqlConnection.Open();
                    }
                    catch (MySqlException ex)
                    {

                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (제품정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                            return;
                        }
                    }

                    try
                    {
                        string deleteQuery = "TRUNCATE mc_product";
                        using (MySqlCommand deleteCommand = new MySqlCommand(deleteQuery, sqlServerConnection))
                        {
                            deleteCommand.ExecuteNonQuery();
                        }
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (제품정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }

                    }

                    string selectQuery = "SELECT pro_code, md_code, pd_code, pld_code, pmd_code, pc_code, pro_name, pl_code, cu_code, pe_code, ad_code, pro_samount, pro_camount," +
                                         " pro_byproflag, pro_labelname01, pro_labelname02, pro_saletype, prop_code, pcl_code, pro_usetype, pm_code, pa_code, pro_rateflag, pu_code, pro_flag," +
                                         " pro_avgweight, pro_barcode1, pro_barcode2, pro_barcode3, pro_barcode4, pro_fat FROM mc_product WHERE pro_flag = '1'";

                    try
                    {
                        using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                StringBuilder values = new StringBuilder();
                                StringBuilder columns = new StringBuilder();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    if (!reader.IsDBNull(i))
                                    {
                                        columns.Append(reader.GetName(i)).Append(",");
                                        values.Append("'").Append(reader.GetValue(i).ToString().Replace("'", "''")).Append("',");
                                    }
                                }

                                columns.Length--; // 마지막 쉼표 제거
                                values.Length--;  // 마지막 쉼표 제거

                                string insertQuery = $"INSERT INTO mc_product ({columns}) VALUES ({values})";

                                try
                                {
                                    using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                    {
                                        insertCommand.ExecuteNonQuery();
                                    }
                                }
                                catch (MySqlException ex)
                                {
                                    if (mess_check == 0)
                                    {
                                        MessageBox.Show($"인터넷 연결이 불안정 합니다. (제품정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        mess_check = 1;
                                    }
                                }
                            }
                        }
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (제품정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (mess_check == 0)
                {
                    MessageBox.Show($"인터넷 연결이 불안정 합니다. (제품정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    mess_check = 1;
                }
            }
        }

        public static void CopyCompanyData(string local_conn, string erp_conn, string prod_area)
        {
            try
            {
                using (MySqlConnection sqlServerConnection = new MySqlConnection(local_conn))
                using (MySqlConnection mysqlConnection = new MySqlConnection(erp_conn))
                {
                    try
                    {
                        sqlServerConnection.Open();
                        mysqlConnection.Open();
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (거래처정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                            return;
                        }

                    }

                    try
                    {
                        string deleteQuery = "TRUNCATE ba_company";
                        using (MySqlCommand deleteCommand = new MySqlCommand(deleteQuery, sqlServerConnection))
                        {
                            deleteCommand.ExecuteNonQuery();
                        }
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (거래처정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }
                    }

                    string selectQuery = "SELECT co_no, co_code, co_licensenum, co_corporatenum, co_name, co_president, co_tel, co_fax, co_phone, co_sms, co_phone2, co_sms2, co_bucondi, co_buevent, " +
                                         "co_zip, co_addr, co_email, co_memo, co_bank, co_banknum, co_bankcust, co_sdate, co_rname, co_rname2, co_rname3, co_cate, co_rrn, co_flag, co_security, co_aflag, " +
                                         "co_rdate, com_cate, com_creditlimit, com_pcost, com_mccost, com_pccost, com_icost, com_srcost, com_id01, com_id02, com_memo, com_dmzip, com_dmaddr, com_dmflag, " +
                                         "com_rsdate, com_redate, com_phone, com_regpath, com_agree, sa_code, com_fcate01, com_fcate02, com_fcate03, com_fcate04, com_fcate05, com_rcnt01, com_rcnt02, " +
                                         "com_rcnt03, com_rcnt04, com_rcnt05, com_rcnt06, com_bflag, com_brate, com_dmcnt, com_memo2, com_kind, ba_no, " +
                                         (prod_area == "1" ? "lb_code1_cj as lb_code1, lb_code2_cj as lb_code2, lb_code3_cj as lb_code3, lb_code4_cj as lb_code4 " : "lb_code1, lb_code2, lb_code3, lb_code4 ") +
                                         "FROM ba_company WHERE co_no > '0' and com_cate != '02'";

                    try
                    {
                        using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                StringBuilder values = new StringBuilder();
                                StringBuilder columns = new StringBuilder();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    if (!reader.IsDBNull(i))
                                    {
                                        columns.Append(reader.GetName(i)).Append(",");
                                        values.Append("'").Append(reader.GetValue(i).ToString().Replace("'", "''")).Append("',");
                                    }
                                }

                                columns.Length--; // 마지막 쉼표 제거
                                values.Length--;  // 마지막 쉼표 제거

                                string insertQuery = $"INSERT INTO ba_company ({columns}) VALUES ({values})";

                                try
                                {
                                    using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                    {
                                        insertCommand.ExecuteNonQuery();
                                    }
                                }
                                catch (MySqlException ex)
                                {
                                    if (mess_check == 0)
                                    {
                                        MessageBox.Show($"인터넷 연결이 불안정 합니다. (거래처정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        mess_check = 1;
                                    }
                                }
                            }
                        }
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (거래처정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (mess_check == 0)
                {
                    MessageBox.Show($"인터넷 연결이 불안정 합니다. (거래처정보)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    mess_check = 1;
                }
            }
        }

        public static void CopyOrderData(string local_conn, string erp_conn, string prod_area)
        {
            try
            {
                using (MySqlConnection sqlServerConnection = new MySqlConnection(local_conn))
                using (MySqlConnection mysqlConnection = new MySqlConnection(erp_conn))
                {
                    try
                    {
                        sqlServerConnection.Open();
                        mysqlConnection.Open();
                    }
                    catch (MySqlException ex)
                    {

                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                            return;
                        }

                    }

                    string om_date = DateTime.Now.ToString("yyyyMMdd");

                    try
                    {
                        string deleteQuery = "TRUNCATE mc_ordermain";
                        using (MySqlCommand deleteCommand = new MySqlCommand(deleteQuery, sqlServerConnection))
                        {
                            deleteCommand.ExecuteNonQuery();
                        }
                    }
                    catch (MySqlException ex)
                    {

                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;
                        }
                    }

                    string selectQuery = $"SELECT om_no, om_code, om_odate, om_otime, co_code, co_scode, mm_no, om_memo, bu_code, fa_code, br_code, sp_code, om_method, co_name2 FROM mc_ordermain WHERE om_odate = '{om_date}' AND prod_area = '{prod_area}'";

                    try
                    {
                        using (MySqlCommand selectCommand = new MySqlCommand(selectQuery, mysqlConnection))
                        using (MySqlDataReader reader = selectCommand.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                StringBuilder values = new StringBuilder();
                                StringBuilder columns = new StringBuilder();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    if (!reader.IsDBNull(i))
                                    {
                                        columns.Append(reader.GetName(i)).Append(",");
                                        values.Append("'").Append(reader.GetValue(i).ToString().Replace("'", "''")).Append("',");
                                    }
                                }

                                columns.Length--; // 마지막 쉼표 제거
                                values.Length--;  // 마지막 쉼표 제거

                                string insertQuery = $"INSERT INTO mc_ordermain ({columns}) VALUES ({values})";
                                try
                                {
                                    using (MySqlCommand insertCommand = new MySqlCommand(insertQuery, sqlServerConnection))
                                    {
                                        insertCommand.ExecuteNonQuery();
                                    }
                                }
                                catch (MySqlException ex)
                                {
                                    if (mess_check == 0)
                                    {
                                        MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        mess_check = 1;
                                    }
                                }

                                // mc_ordersub 복사
                                string omCode = reader["om_code"].ToString();

                                try
                                {
                                    using (MySqlConnection sqlServerConnection2 = new MySqlConnection(local_conn))
                                    using (MySqlConnection mysqlConnection2 = new MySqlConnection(erp_conn))
                                    {
                                        try
                                        {
                                            sqlServerConnection2.Open();
                                            mysqlConnection2.Open();
                                        }
                                        catch (MySqlException ex)
                                        {
                                            if (mess_check == 0)
                                            {
                                                MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                                mess_check = 1;
                                                continue;
                                            }
                                            
                                        }

                                        CopyOrderSubData(sqlServerConnection2, mysqlConnection2, omCode);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    if (mess_check == 0)
                                    {
                                        MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        mess_check = 1;
                                        
                                    }
                                }
                            }
                        }
                    }
                    catch (MySqlException ex)
                    {
                        if (mess_check == 0)
                        {
                            MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            mess_check = 1;

                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (mess_check == 0)
                {
                    MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    mess_check = 1;

                }
            }
        }

        private static void CopyOrderSubData(MySqlConnection sqlServerConnection2, MySqlConnection mysqlConnection2, string omCode)
        {
            try
            {
                string deleteSubQuery = $"DELETE FROM mc_ordersub WHERE om_code = '{omCode}'";

                try
                {
                    using (MySqlCommand deleteSubCommand = new MySqlCommand(deleteSubQuery, sqlServerConnection2))
                    {
                        deleteSubCommand.ExecuteNonQuery();
                    }
                }
                catch (MySqlException ex)
                {
                    if (mess_check == 0)
                    {
                        MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서 상세)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        mess_check = 1;

                    }
                }

                string selectSubQuery = $"SELECT om_code, os_no, md_code, pc_code, cc_name, os_num, os_coldweight, os_tailweight, os_weight, os_inum, os_dnum, os_division,";
                selectSubQuery += $" os_age, mm_no, fa_code, os_expiration_date, os_conversion, os_eco_type, os_meatcolor, os_texture FROM mc_ordersub WHERE om_code = '{omCode}'";

                using (MySqlCommand selectSubCommand = new MySqlCommand(selectSubQuery, mysqlConnection2))
                using (MySqlDataReader reader2 = selectSubCommand.ExecuteReader())
                {
                    while (reader2.Read())
                    {
                        StringBuilder values2 = new StringBuilder();
                        StringBuilder columns2 = new StringBuilder();

                        for (int j = 0; j < reader2.FieldCount; j++)
                        {
                            if (!reader2.IsDBNull(j))
                            {
                                columns2.Append(reader2.GetName(j)).Append(",");
                                values2.Append("'").Append(reader2.GetValue(j).ToString().Replace("'", "''")).Append("',");
                            }
                        }

                        columns2.Length--; // 마지막 쉼표 제거
                        values2.Length--;  // 마지막 쉼표 제거

                        string insertSubQuery = $"INSERT INTO mc_ordersub ({columns2}) VALUES ({values2})";
                        try
                        {
                            using (MySqlCommand insertSubCommand = new MySqlCommand(insertSubQuery, sqlServerConnection2))
                            {
                                insertSubCommand.ExecuteNonQuery();
                            }
                        }
                        catch (MySqlException ex)
                        {
                            if (mess_check == 0)
                            {
                                MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서 상세)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                mess_check = 1;

                            }
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                if (mess_check == 0)
                {
                    MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서 상세)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    mess_check = 1;

                }
            }
            catch (Exception ex)
            {
                if (mess_check == 0)
                {
                    MessageBox.Show($"인터넷 연결이 불안정 합니다. (작업지시서 상세)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    mess_check = 1;

                }
            }
        }
    }
}