using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using ZXing;
using MySql.Data.MySqlClient;
using System.IO;
using System.Data.SqlClient;
using System.Windows.Forms.VisualStyles;
using System.Xml;
using Label_program;
using System.Threading;
using System.Net.NetworkInformation;

namespace label_program
{
    internal static class Program
    {
        // 정적 변수 추가
        private static string _localServer;
        private static string _localName;
        private static string _localUser;
        private static string _localPassword;
        private static string _serverAdd;
        private static string _serverName;
        public static string om_search_type;


        /// <summary>
        /// 해당 애플리케이션의 주 진입점입니다.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 로딩 화면을 생성하고 표시
            LoadingForm loadingForm = new LoadingForm();
            loadingForm.StartPosition = FormStartPosition.CenterScreen;
            loadingForm.Show();

            // 설정 정보 초기화
            DatabaseConfig.InitializeConfig("local");


            // 파일 읽기 작업을 별도의 스레드에서 실행
            Thread fileThread = new Thread(() =>
            {
                string connectionString = ConnectionHelper.GetConnectionString("local");

                string fileName = "create_table.txt";
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);

                try
                {
                    if (File.Exists(filePath))
                    {
                        // 파일이 존재하면 읽기
                        string sqlQuery = File.ReadAllText(filePath);

                        using (MySqlConnection connection = new MySqlConnection(connectionString))
                        {
                            connection.Open();

                            using (MySqlCommand command = new MySqlCommand(sqlQuery, connection))
                            {
                                command.ExecuteNonQuery();
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("File not found.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
            });

            fileThread.Start(); // 파일 읽기 스레드 시작

            // 로딩 화면이 표시되는 동안 파일 읽기 작업이 진행됩니다.

            // 파일 읽기 작업이 완료되면 로딩 화면을 닫고 메인 폼을 표시
            fileThread.Join(); // 파일 읽기 작업이 완료될 때까지 대기


            try
            {
                GlobalVariables.com_type = DatabaseConfig.GetCompanyTypeFromLocal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("회사 설정을 불러오지 못했습니다.\r\n" + ex.Message, "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 새 ERP API 설정 주입(database_set.xml /HanwooProduction/ErpApi @BaseUrl @ApiKey). 노드 없으면 기본값 유지.
            try
            {
                var _cfgDoc = new XmlDocument();
                var _cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "database_set.xml");
                if (File.Exists(_cfgPath))
                {
                    _cfgDoc.Load(_cfgPath);
                    var _urlNode = _cfgDoc.SelectSingleNode("/HanwooProduction/ErpApi/@BaseUrl");
                    var _keyNode = _cfgDoc.SelectSingleNode("/HanwooProduction/ErpApi/@ApiKey");
                    ErpApiClient.SetConfig(_urlNode?.Value, _keyNode?.Value);
                }
            }
            catch { /* ErpApi 노드 없으면 기본값 사용 */ }

            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = ping.Send("8.8.8.8");

                    if (reply.Status == IPStatus.Success)
                    {
                        // 새 ERP 동기화(레거시 database.CopyData 대체) — 마스터/제품/작업지시 → new_erp(로컬).
                        NewErpRepository.RunFullSync(
                            ConnectionHelper.GetConnectionString("local"),
                            GlobalVariables.com_type,
                            DateTime.Now.ToString("yyyy-MM-dd"));
                    }

                }
            }
            catch (PingException)
            {

            }

            loadingForm.Invoke((MethodInvoker)(() => loadingForm.Close()));


            Application.Run(new Form1());

        }

    }


    // Form3에서 Form1으로 ListView 항목 정보를 전달하기 위한 이벤트 아규먼트 클래스
    public class ListViewItemEventArgs : EventArgs
    {
        public ListViewItem SelectedItem { get; }

        public ListViewItemEventArgs(ListViewItem selectedItem)
        {
            SelectedItem = selectedItem;
        }
    }

    public class ProductData
    {
        public string CustomProperty1 { get; set; }
        public string CustomProperty2 { get; set; }
        public string CustomProperty3 { get; set; } // 작업지시(도체)의 지점 branch_id — 기본생산/예약 회색 판정용
        // 필요한 다른 속성 추가
    }

    public class DatabaseConfig
    {
        private static string _localServer;
        private static string _localName;
        private static string _localUser;
        private static string _localPassword;
        private static string _serverAdd;
        private static string _serverName;

        public static string Server { get { return _server; } }
        public static string Database { get { return _database; } }
        public static string Username { get { return _username; } }
        public static string Password { get { return _password; } }
        public static string Charset { get { return _charset; } }

        private static string _server;
        private static string _database;
        private static string _username;
        private static string _password;
        private static string _charset;

        public DatabaseConfig(string Type)
        {
            InitializeConfig(Type);
        }

        public static void InitializeConfig(string Type)
        {
            string server = null;
            string database = null;
            string username = null;
            string password = null;
            string charset = null;

            // XML 파일에서 접속 정보를 읽어옴
            XmlDocument doc = new XmlDocument();
            string xmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "database_set.xml");
            if (!File.Exists(xmlPath))
            {
                throw new Exception($"설정 파일을 찾을 수 없습니다: {xmlPath}");
            }
            doc.Load(xmlPath);

            // 서버 주소 가져오기
            XmlNode serverNode = doc.SelectSingleNode("/HanwooProduction/RemoteDatabase/@Server");
            string serverAdd = serverNode.Value;

            // 데이터베이스 이름 가져오기
            XmlNode dbNameNode = doc.SelectSingleNode("/HanwooProduction/RemoteDatabase/@DBName");
            string serverName = dbNameNode.Value;

            // 사용자 ID 가져오기
            XmlNode userIdNode = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@UserID");
            string localUser = userIdNode.Value;

            // 비밀번호 가져오기
            XmlNode passwordNode = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@Password");
            string localPassword = passwordNode.Value;

            // 사용자 ID 가져오기
            XmlNode dbNameNode2 = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@DBName");
            string localName = dbNameNode2.Value;

            // 비밀번호 가져오기
            XmlNode serverNode2 = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@Server");
            string localServer = serverNode2.Value;

            if (Type == "local")
            {
                server = localServer;
                database = localName;
                username = localUser;
                password = localPassword;
                charset = "utf8";
            }
            else if (Type == "erp")
            {
                if (GlobalVariables.com_type == "1") // A회사
                {
                    server = "49.247.13.92";
                    database = "ilpoom_erp";
                    username = "root";
                    password = "#zo240s!";
                    charset = "utf8";
                }
                else if (GlobalVariables.com_type == "2") // B회사
                {
                    server = "121.254.163.110";
                    database = "ilpoom_erp";
                    username = "root";
                    password = "#dgYKhj3^iFkRXE9";
                    charset = "utf8";
                }
                else
                {
                    throw new Exception("com_type 값이 올바르지 않습니다. (1 또는 2 필요)");
                }
            }
            else if (Type == "erp2")
            {
                if (GlobalVariables.com_type == "1") // A회사면 반대는 B회사
                {
                    server = "121.254.163.110";
                    database = "ilpoom_erp";
                    username = "root";
                    password = "#dgYKhj3^iFkRXE9";
                    charset = "utf8";
                }
                else if (GlobalVariables.com_type == "2") // B회사면 반대는 A회사
                {
                    server = "49.247.13.92";
                    database = "ilpoom_erp";
                    username = "root";
                    password = "#zo240s!";
                    charset = "utf8";
                }
                else
                {
                    throw new Exception("com_type 값이 올바르지 않습니다. (1 또는 2 필요)");
                }
            }

            // 할당된 값을 정적 멤버에 복사
            _server = server;
            _database = database;
            _username = username;
            _password = password;
            _charset = charset;
        }

        public static string GetCompanyTypeFromLocal()
        {
            try
            {
                // XML 파일에서 local DB 접속정보 읽기
                XmlDocument doc = new XmlDocument();
                string xmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "database_set.xml");
                if (!File.Exists(xmlPath))
                {
                    throw new Exception($"설정 파일을 찾을 수 없습니다: {xmlPath}");
                }
                doc.Load(xmlPath);

                XmlNode localServerNode = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@Server");
                XmlNode localDbNameNode = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@DBName");
                XmlNode localUserNode = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@UserID");
                XmlNode localPasswordNode = doc.SelectSingleNode("/HanwooProduction/LocalDatabase/@Password");

                string localServer = localServerNode.Value;
                string localName = localDbNameNode.Value;
                string localUser = localUserNode.Value;
                string localPassword = localPasswordNode.Value;

                string localConnStr =
                    $"Server={localServer};Database={localName};Uid={localUser};Pwd={localPassword};Charset=utf8;";

                using (MySqlConnection conn = new MySqlConnection(localConnStr))
                {
                    conn.Open();

                    string query = "SELECT com_type FROM main_setting LIMIT 1";

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        object result = cmd.ExecuteScalar();

                        if (result == null || result == DBNull.Value)
                        {
                            throw new Exception("main_setting 테이블에 part 값이 없습니다.");
                        }

                        string com_type = result.ToString().Trim();

                        return com_type;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("회사구분(com_type) 조회 실패: " + ex.Message);
            }
        }
    }

    public class ConnectionHelper
    {
        public static string GetConnectionString(string Type)
        {
            // 설정 정보를 가져옴
            DatabaseConfig config = new DatabaseConfig(Type);

            // 연결 문자열 생성
            string connectionString = $"Server={DatabaseConfig.Server};Database={DatabaseConfig.Database};Uid={DatabaseConfig.Username};Pwd={DatabaseConfig.Password};Charset={DatabaseConfig.Charset};";
            return connectionString;
        }
    }

    public class GlobalVariables
    {
        public static string user_name;
        public static string com_type;
        // Form1 이 현재 선택한 생산일(yyyyMMdd). Form3 '자료수신' 등 다른 화면이 클릭 시점의 최신 날짜를 참조한다.
        public static string prod_date;
    }

}
