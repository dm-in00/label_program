using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Label_program
{
    public partial class LoadingForm : Form
    {
        public LoadingForm()
        {
            InitializeComponent();
        }

        private void LoadingForm_Load(object sender, EventArgs e)
        {
            // ProgressBar를 2분(120초) 동안 증가시키기
            int totalTimeInSeconds = 120;
            int progressBarMaximum = totalTimeInSeconds * 1000; // 1000 milliseconds = 1 second
            progressBar1.Maximum = progressBarMaximum;
            progressBar1.Style = ProgressBarStyle.Continuous; // ProgressBar 스타일 설정
            progressBar1.ForeColor = Color.Green; // ProgressBar의 전경색을 녹색으로 설정

            // ProgressBar를 업데이트하는 스레드 시작
            Thread progressBarThread = new Thread(() =>
            {
                int elapsedTime = 0;
                while (elapsedTime < progressBarMaximum)
                {
                    elapsedTime += 1000; // 1초씩 증가
                    progressBar1.Invoke((MethodInvoker)delegate {
                        if (progressBar1.Value < progressBarMaximum)
                        {
                            progressBar1.Value += 1000;
                        }
                    });
                    Thread.Sleep(1000); // 1초 대기
                }

                // 작업이 완료되면 폼 닫기
                this.Invoke((MethodInvoker)delegate { this.Close(); });
            });
            progressBarThread.Start();
        }
    }
}